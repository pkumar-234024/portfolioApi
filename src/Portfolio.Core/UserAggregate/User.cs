namespace Portfolio.Core.UserAggregate;

public class User : EntityBase<User, UserId>, IAggregateRoot
{
  public const int MaxFullNameLength = 100;
  public const int MaxEmailLength = 256;
  public const int MaxPasswordHashLength = 512;
  public const int MaxRefreshTokenLength = 256;

  public string FullName { get; private set; } = string.Empty;
  public string Email { get; private set; } = string.Empty;
  public string PasswordHash { get; private set; } = string.Empty;
  public UserRole Role { get; private set; } = UserRole.User;
  public string? RefreshToken { get; private set; }
  public DateTimeOffset? RefreshTokenExpiryTime { get; private set; }
  public bool IsActive { get; private set; } = true;
  public DateTimeOffset CreatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;

  // Required by EF Core
  private User() { }

  public User(string fullName, string email, string passwordHash, UserRole? role = null)
  {
    FullName = Guard.Against.NullOrWhiteSpace(fullName).Trim();
    Email = NormalizeEmail(email);
    PasswordHash = Guard.Against.NullOrWhiteSpace(passwordHash);
    Role = role ?? UserRole.User;
    IsActive = true;
    CreatedAtUtc = DateTimeOffset.UtcNow;
  }

  public static string NormalizeEmail(string email)
    => Guard.Against.NullOrWhiteSpace(email).Trim().ToLowerInvariant();

  public void SetRefreshToken(string refreshToken, DateTimeOffset expiryTimeUtc)
  {
    RefreshToken = Guard.Against.NullOrWhiteSpace(refreshToken);
    RefreshTokenExpiryTime = expiryTimeUtc;
  }

  public void RevokeRefreshToken()
  {
    RefreshToken = null;
    RefreshTokenExpiryTime = null;
  }

  public bool HasValidRefreshToken(string refreshToken, DateTimeOffset nowUtc)
    => !string.IsNullOrWhiteSpace(RefreshToken)
       && string.Equals(RefreshToken, refreshToken, StringComparison.Ordinal)
       && RefreshTokenExpiryTime.HasValue
       && RefreshTokenExpiryTime.Value > nowUtc;

  public void UpdatePasswordHash(string newPasswordHash)
  {
    PasswordHash = Guard.Against.NullOrWhiteSpace(newPasswordHash);
  }

  public void UpdateRole(UserRole newRole)
  {
    Role = Guard.Against.Null(newRole);
  }

  public void UpdateDetails(string fullName, string email)
  {
    FullName = Guard.Against.NullOrWhiteSpace(fullName).Trim();
    Email = NormalizeEmail(email);
  }

  public void Deactivate()
  {
    IsActive = false;
    RevokeRefreshToken();
  }

  public void Activate()
  {
    IsActive = true;
  }
}
