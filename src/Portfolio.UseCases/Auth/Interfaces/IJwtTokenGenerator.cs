using Portfolio.Core.UserAggregate;

namespace Portfolio.UseCases.Auth.Interfaces;

public record TokenGenerationResult(
  string AccessToken,
  DateTimeOffset AccessTokenExpiresAtUtc,
  string RefreshToken,
  DateTimeOffset RefreshTokenExpiresAtUtc);

public interface IJwtTokenGenerator
{
  TokenGenerationResult GenerateTokens(User user);
}
