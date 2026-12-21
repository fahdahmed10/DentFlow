namespace App.Services;

// Medical files live in App/PrivateFiles, outside wwwroot, so no URL reaches them directly.
// DocumentsController checks who is asking before it sends one.
public class DocumentStorage
{
    public const long MaxBytes = 10 * 1024 * 1024; // 10 MB

    // extension -> (content type, first bytes of a real file of that type)
    private static readonly Dictionary<string, (string ContentType, byte[] Magic)> Types =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = ("application/pdf", "%PDF-"u8.ToArray()),
            [".jpg"] = ("image/jpeg", [0xFF, 0xD8, 0xFF]),
            [".jpeg"] = ("image/jpeg", [0xFF, 0xD8, 0xFF]),
            [".png"] = ("image/png", [0x89, 0x50, 0x4E, 0x47])
        };

    private readonly string _folder;

    public DocumentStorage(IWebHostEnvironment env) =>
        _folder = Path.Combine(env.ContentRootPath, "PrivateFiles");

    public static string ContentTypeOf(string fileName) =>
        Types.TryGetValue(Path.GetExtension(fileName), out var type) ? type.ContentType : "application/octet-stream";

    public async Task<string?> ValidateAsync(IFormFile? file)
    {
        if (file is null || file.Length == 0) return "Choose a file to upload.";
        if (file.Length > MaxBytes) return "The file must be 10 MB or smaller.";
        if (!Types.TryGetValue(Path.GetExtension(file.FileName), out var type))
            return "The file must be a PDF, JPG or PNG.";
        if (!string.Equals(file.ContentType, type.ContentType, StringComparison.OrdinalIgnoreCase))
            return "The file type does not match its extension.";

        var header = new byte[type.Magic.Length];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false);
        return read == header.Length && header.SequenceEqual(type.Magic)
            ? null
            : "The file's contents do not match its type.";
    }

    // Returns the stored name (random, so uploads never overwrite each other).
    public async Task<string> SaveAsync(IFormFile file)
    {
        var name = Guid.NewGuid().ToString("N") + Path.GetExtension(file.FileName).ToLowerInvariant();
        Directory.CreateDirectory(_folder);
        await using var stream = new FileStream(Path.Combine(_folder, name), FileMode.CreateNew);
        await file.CopyToAsync(stream);
        return name;
    }

    // GetFileName drops any folder parts, so a stored value can never point outside the folder.
    public string PathOf(string name) => Path.Combine(_folder, Path.GetFileName(name));

    public void Delete(string name)
    {
        if (File.Exists(PathOf(name))) File.Delete(PathOf(name));
    }
}
