namespace Portfolio.Web.Auth;

public sealed record AuthResponse(
  int UserId,
  string FullName,
  string Email,
  string Role,
  string AccessToken,
  string RefreshToken,
  DateTimeOffset AccessTokenExpiresAtUtc);

public sealed record UserResponse(
  int Id,
  string FullName,
  string Email,
  string Role,
  bool IsActive,
  DateTimeOffset CreatedAtUtc);
