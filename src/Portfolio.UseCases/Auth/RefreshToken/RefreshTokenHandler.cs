using Microsoft.Extensions.Logging;
using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.Core.UserAggregate.Specifications;
using Portfolio.UseCases.AuditLogs;
using Portfolio.UseCases.Auth.Interfaces;

namespace Portfolio.UseCases.Auth.RefreshToken;

public class RefreshTokenHandler(
  IRepository<User> repository,
  IJwtTokenGenerator jwtTokenGenerator,
  IAuditLogService auditLogService,
  ILogger<RefreshTokenHandler> logger)
  : ICommandHandler<RefreshTokenCommand, Result<AuthResultDto>>
{
  public async ValueTask<Result<AuthResultDto>> Handle(RefreshTokenCommand command, CancellationToken cancellationToken)
  {
    var user = await repository.FirstOrDefaultAsync(
      new UserByRefreshTokenSpec(command.RefreshToken),
      cancellationToken);

    if (user is null || !user.IsActive || !user.HasValidRefreshToken(command.RefreshToken, DateTimeOffset.UtcNow))
    {
      logger.LogWarning("Refresh token attempt rejected: invalid or expired token");

      await auditLogService.LogAsync(new AuditLogEntry(
        Action: AuditActions.AuthTokenRefreshFailed,
        IsSuccess: false,
        UserId: user?.Id.Value,
        UserEmail: user?.Email,
        UserRole: user?.Role.Name,
        EntityName: nameof(User),
        EntityId: user?.Id.Value.ToString(),
        StatusCode: 401,
        Details: "Invalid or expired refresh token."),
        cancellationToken);

      return Result.Unauthorized("Invalid or expired refresh token.");
    }

    var tokens = jwtTokenGenerator.GenerateTokens(user);
    user.SetRefreshToken(tokens.RefreshToken, tokens.RefreshTokenExpiresAtUtc);
    await repository.UpdateAsync(user, cancellationToken);

    logger.LogInformation("Access token refreshed for user {UserId}", user.Id.Value);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AuthTokenRefresh,
      IsSuccess: true,
      UserId: user.Id.Value,
      UserEmail: user.Email,
      UserRole: user.Role.Name,
      EntityName: nameof(User),
      EntityId: user.Id.Value.ToString(),
      StatusCode: 200,
      Details: "Access token refreshed and refresh token rotated."),
      cancellationToken);

    return new AuthResultDto(
      user.Id.Value,
      user.FullName,
      user.Email,
      user.Role.Name,
      tokens.AccessToken,
      tokens.RefreshToken,
      tokens.AccessTokenExpiresAtUtc);
  }
}
