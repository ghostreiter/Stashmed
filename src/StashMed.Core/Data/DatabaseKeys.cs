using System.Security.Cryptography;

namespace StashMed.Core.Data;

/// <summary>Creates and checks database master keys.</summary>
public static class DatabaseKeys
{
    /// <summary>SQLCipher's raw key size: 256 bits for AES-256.</summary>
    public const int KeySizeBytes = 32;

    /// <summary>A new key from the operating system's cryptographic random generator.</summary>
    public static byte[] Generate() => RandomNumberGenerator.GetBytes(KeySizeBytes);

    /// <summary>Throws unless <paramref name="key"/> is exactly <see cref="KeySizeBytes"/> long.</summary>
    /// <exception cref="ArgumentException">The key is the wrong length.</exception>
    public static void Validate(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (key.Length != KeySizeBytes)
        {
            throw new ArgumentException($@"A database key must be {KeySizeBytes} bytes.", nameof(key));
        }
    }
}
