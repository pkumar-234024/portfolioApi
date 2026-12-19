using System.Security.Cryptography;
using Portfolio.UseCases.Auth.Interfaces;

namespace Portfolio.Infrastructure.Auth;

public sealed class PasswordHasher : IPasswordHasher
{
  private const string FormatVersion = "v1";
  private const int SaltSize = 16;
  private const int KeySize = 32;
  private const int Iterations = 100_000;
  private static readonly HashAlgorithmName Algorithm = HashAlgorithmName.SHA256;

  public string Hash(string password)
  {
    Guard.Against.NullOrEmpty(password);

    var salt = RandomNumberGenerator.GetBytes(SaltSize);
    var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, Algorithm, KeySize);

    return $"{FormatVersion}.{Iterations}.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
  }

  public bool Verify(string password, string passwordHash)
  {
    if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(passwordHash))
    {
      return false;
    }

    var parts = passwordHash.Split('.');
    if (parts.Length != 4 || parts[0] != FormatVersion)
    {
      return false;
    }

    if (!int.TryParse(parts[1], out var iterations) || iterations <= 0)
    {
      return false;
    }

    byte[] salt;
    byte[] expectedHash;
    try
    {
      salt = Convert.FromBase64String(parts[2]);
      expectedHash = Convert.FromBase64String(parts[3]);
    }
    catch (FormatException)
    {
      return false;
    }

    var actualHash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, Algorithm, expectedHash.Length);
    return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
  }
}
