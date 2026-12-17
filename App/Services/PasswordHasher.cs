using System.Buffers.Binary;
using System.Security.Cryptography;

namespace App.Services;

/// <summary>
/// Salted password hashing with PBKDF2 (HMAC-SHA512), built into .NET (System.Security.Cryptography).
/// No custom algorithm: only the standard PBKDF2 key derivation and a constant-time comparison.
///
/// The stored string uses the same layout as ASP.NET Core Identity's "version 3" hashes, so passwords
/// of users created while the app still used Identity keep working without a reset:
///   [0x01][PRF: uint32][iterations: uint32][salt length: uint32][salt][derived key]   (big-endian, Base64)
/// </summary>
public static class PasswordHasher
{
    private const int SaltSize = 16;          // 128-bit random salt per password
    private const int KeySize = 32;           // 256-bit derived key
    private const int Iterations = 210_000;   // OWASP recommendation for PBKDF2-HMAC-SHA512
    private const uint PrfHmacSha256 = 1;
    private const uint PrfHmacSha512 = 2;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA512, KeySize);

        var output = new byte[13 + SaltSize + KeySize];
        output[0] = 0x01;
        BinaryPrimitives.WriteUInt32BigEndian(output.AsSpan(1), PrfHmacSha512);
        BinaryPrimitives.WriteUInt32BigEndian(output.AsSpan(5), Iterations);
        BinaryPrimitives.WriteUInt32BigEndian(output.AsSpan(9), SaltSize);
        salt.CopyTo(output, 13);
        key.CopyTo(output, 13 + SaltSize);

        return Convert.ToBase64String(output);
    }

    public static bool Verify(string password, string storedHash)
    {
        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(storedHash);
        }
        catch (FormatException)
        {
            return false;
        }

        if (bytes.Length < 13 || bytes[0] != 0x01)
        {
            return false;
        }

        // The algorithm, iteration count and salt length are read from the stored hash,
        // so older hashes (for example Identity's 100,000 iterations) still verify.
        var prf = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(1));
        var iterations = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(5));
        var saltLength = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(9));

        HashAlgorithmName algorithm;
        if (prf == PrfHmacSha512) algorithm = HashAlgorithmName.SHA512;
        else if (prf == PrfHmacSha256) algorithm = HashAlgorithmName.SHA256;
        else return false;

        if (iterations is < 1 or > 10_000_000 || saltLength < 16 || 13 + saltLength >= bytes.Length)
        {
            return false;
        }

        var salt = bytes.AsSpan(13, (int)saltLength);
        var expectedKey = bytes.AsSpan(13 + (int)saltLength);
        var actualKey = Rfc2898DeriveBytes.Pbkdf2(
            System.Text.Encoding.UTF8.GetBytes(password), salt, (int)iterations, algorithm, expectedKey.Length);

        return CryptographicOperations.FixedTimeEquals(actualKey, expectedKey);
    }
}
