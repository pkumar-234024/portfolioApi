using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.Auth.Interfaces;

namespace Portfolio.Infrastructure.Auth;

public sealed class JwtTokenGenerator(IOptions<JwtSettings> jwtOptions) : IJwtTokenGenerator
{
  private readonly JwtSettings _settings = jwtOptions.Value;

  public TokenGenerationResult GenerateTokens(User user)
  {
    Guard.Against.Null(user);

    var nowUtc = DateTimeOffset.UtcNow;
    var accessTokenExpiresAtUtc = nowUtc.AddMinutes(_settings.AccessTokenExpirationMinutes);
    var refreshTokenExpiresAtUtc = nowUtc.AddDays(_settings.RefreshTokenExpirationDays);

    var keyBytes = Encoding.UTF8.GetBytes(_settings.SecretKey);
    var securityKey = new SymmetricSecurityKey(keyBytes);
    var signingCredentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

    var claims = new Dictionary<string, object>
    {
      [JwtRegisteredClaimNames.Sub] = user.Id.Value.ToString(),
      [JwtRegisteredClaimNames.Email] = user.Email,
      [JwtRegisteredClaimNames.Name] = user.FullName,
      [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString(),
      [ClaimTypes.Role] = user.Role.Name
    };

    var tokenDescriptor = new SecurityTokenDescriptor
    {
      Issuer = _settings.Issuer,
      Audience = _settings.Audience,
      Claims = claims,
      NotBefore = nowUtc.UtcDateTime,
      IssuedAt = nowUtc.UtcDateTime,
      Expires = accessTokenExpiresAtUtc.UtcDateTime,
      SigningCredentials = signingCredentials
    };

    var handler = new JsonWebTokenHandler();
    var accessToken = handler.CreateToken(tokenDescriptor);
    var refreshToken = GenerateRefreshToken();

    return new TokenGenerationResult(
      accessToken,
      accessTokenExpiresAtUtc,
      refreshToken,
      refreshTokenExpiresAtUtc);
  }

  private static string GenerateRefreshToken()
  {
    var randomBytes = RandomNumberGenerator.GetBytes(64);
    return Convert.ToBase64String(randomBytes);
  }
}
