using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace HospitalManagementSystem.Utilities;

/// <summary>
/// PBKDF2 password hashing (SHA-256, 100,000 iterations, 16-byte salt).
/// Stored format: {iterations}.{saltBase64}.{hashBase64}
/// Passwords are never stored in plaintext.
///
/// Why the manual PBKDF2 loop instead of <c>Rfc2898DeriveBytes.Pbkdf2</c>?
/// On Windows .NET calls the CNG function BCryptDeriveKeyPBKDF2, which is
/// not implemented by Wine (throws "Unknown error (0xC1000008)" at login
/// on Linux/Wine). HMAC-SHA256 works everywhere, and this implementation
/// is byte-identical to the platform PBKDF2 (verified against official
/// test vectors), so hashes remain compatible across platforms.
/// </summary>
public static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 100_000;

    public static string Hash(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = DeriveKey(password, salt, Iterations, KeySize);

        return string.Join('.', Iterations, Convert.ToBase64String(salt), Convert.ToBase64String(key));
    }

    public static bool Verify(string password, string storedHash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        var parts = storedHash.Split('.');
        if (parts.Length != 3 || !int.TryParse(parts[0], out var iterations) || iterations <= 0)
        {
            return false;
        }

        byte[] salt;
        byte[] expected;
        try
        {
            salt = Convert.FromBase64String(parts[1]);
            expected = Convert.FromBase64String(parts[2]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (expected.Length == 0)
        {
            return false;
        }

        var actual = DeriveKey(password, salt, iterations, expected.Length);

        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    /// <summary>
    /// PBKDF2-HMAC-SHA256 (RFC 8018). Exposed so the verification suite can
    /// prove it matches the platform implementation and published vectors.
    /// </summary>
    public static byte[] DeriveKey(string password, byte[] salt, int iterations, int keySize)
    {
        if (iterations <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(iterations));
        }

        if (keySize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(keySize));
        }

        const int hashSize = 32; // SHA-256 output
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(password));

        var blockCount = (keySize + hashSize - 1) / hashSize;
        var derived = new byte[blockCount * hashSize];

        // U1 = HMAC(password, salt || INT_32_BE(i)),
        // U(j) = HMAC(password, U(j-1)),
        // T(i) = U1 xor U2 xor ... xor U(iterations)
        var input = new byte[salt.Length + 4];
        salt.CopyTo(input, 0);

        var u = new byte[hashSize];
        var t = new byte[hashSize];

        for (var block = 1; block <= blockCount; block++)
        {
            BinaryPrimitives.WriteInt32BigEndian(input.AsSpan(salt.Length), block);

            u = hmac.ComputeHash(input);
            Buffer.BlockCopy(u, 0, t, 0, hashSize);

            for (var i = 1; i < iterations; i++)
            {
                u = hmac.ComputeHash(u);

                for (var k = 0; k < hashSize; k++)
                {
                    t[k] ^= u[k];
                }
            }

            Buffer.BlockCopy(t, 0, derived, (block - 1) * hashSize, hashSize);
        }

        if (derived.Length == keySize)
        {
            return derived;
        }

        return derived[..keySize];
    }
}
