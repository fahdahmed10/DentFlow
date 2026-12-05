using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace App.Services;

/// <summary>
/// Everything about patient photo files in one place: check an upload, save it, delete it.
/// The database stores only the returned web path (for example "/uploads/patients/abc123.jpg");
/// the image itself lives on disk under wwwroot/uploads/patients.
/// </summary>
public interface IPhotoStorage
{
    /// <summary>Returns an error message if the file is not acceptable, or null if it is fine (or absent).</summary>
    Task<string?> ValidateAsync(IFormFile? file);

    /// <summary>Saves the file under a new unique name and returns its web path.</summary>
    Task<string> SaveAsync(IFormFile file);

    /// <summary>Deletes the file behind a stored web path. Does nothing if the path is empty or the file is gone.</summary>
    void Delete(string? photoPath);
}

public class PhotoStorage : IPhotoStorage
{
    public const long MaxBytes = 2 * 1024 * 1024; // 2 MB

    private const string WebFolder = "/uploads/patients/";

    // Allowed extension -> the content type the browser must report for it.
    private static readonly Dictionary<string, string[]> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = new[] { "image/jpeg" },
        [".jpeg"] = new[] { "image/jpeg" },
        [".png"] = new[] { "image/png" },
        [".webp"] = new[] { "image/webp" }
    };

    private readonly IWebHostEnvironment _env;

    public PhotoStorage(IWebHostEnvironment env)
    {
        _env = env;
    }

    public async Task<string?> ValidateAsync(IFormFile? file)
    {
        // The photo is optional: no file chosen means "no photo", not an error.
        if (file is null || file.Length == 0)
        {
            return null;
        }

        if (file.Length > MaxBytes)
        {
            return $"The photo must be {MaxBytes / (1024 * 1024)} MB or smaller.";
        }

        var extension = Path.GetExtension(file.FileName);
        if (!AllowedTypes.TryGetValue(extension, out var contentTypes))
        {
            return "The photo must be a JPG, PNG or WebP image.";
        }

        if (!contentTypes.Contains(file.ContentType, StringComparer.OrdinalIgnoreCase))
        {
            return "The photo's file type does not match its extension.";
        }

        // The extension and content type are chosen by the browser, so anyone can fake them.
        // The first bytes of a real image file are fixed, so check those too.
        if (!await LooksLikeImageAsync(file))
        {
            return "The file is not a valid image.";
        }

        return null;
    }

    public async Task<string> SaveAsync(IFormFile file)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        // A random name: two patients can upload "photo.jpg" without overwriting each other,
        // and nobody can guess another patient's photo URL.
        var fileName = Guid.NewGuid().ToString("N") + extension;

        var folder = GetPhysicalFolder();
        Directory.CreateDirectory(folder);

        await using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
        await file.CopyToAsync(stream);

        return WebFolder + fileName;
    }

    public void Delete(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath) ||
            !photoPath.StartsWith(WebFolder, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // GetFileName strips any folder parts, so a bad path can never point outside the uploads folder.
        var physicalPath = Path.Combine(GetPhysicalFolder(), Path.GetFileName(photoPath));
        if (File.Exists(physicalPath))
        {
            File.Delete(physicalPath);
        }
    }

    private string GetPhysicalFolder()
    {
        return Path.Combine(_env.WebRootPath, "uploads", "patients");
    }

    private static async Task<bool> LooksLikeImageAsync(IFormFile file)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
        if (read < header.Length)
        {
            return false;
        }

        var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        var isWebp = header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                  && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P';

        return isJpeg || isPng || isWebp;
    }
}