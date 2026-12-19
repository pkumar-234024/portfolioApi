using System.ComponentModel.DataAnnotations;

namespace Portfolio.Infrastructure.Auth;

public sealed class JwtSettings
{
  public const string SectionName = "Jwt";

  [Required]
  public string Issuer { get; init; } = string.Empty;

  [Required]
  public string Audience { get; init; } = string.Empty;

  [Required]
  [MinLength(32, ErrorMessage = "Jwt:SecretKey must be at least 32 characters long.")]
  public string SecretKey { get; init; } = string.Empty;

  [Range(1, 1440)]
  public int AccessTokenExpirationMinutes { get; init; } = 60;

  [Range(1, 90)]
  public int RefreshTokenExpirationDays { get; init; } = 7;
}
