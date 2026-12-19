namespace Portfolio.UseCases.Auth;

public record AuthResultDto(
  int UserId,
  string FullName,
  string Email,
  string Role,
  string AccessToken,
  string RefreshToken,
  DateTimeOffset AccessTokenExpiresAtUtc);

public record UserDto(
  int Id,
  string FullName,
  string Email,
  string Role,
  bool IsActive,
  DateTimeOffset CreatedAtUtc);
