using Microsoft.Extensions.Logging;
using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.Core.UserAggregate.Specifications;
using Portfolio.UseCases.AuditLogs;

namespace Portfolio.UseCases.Auth.RevokeToken;

public class RevokeTokenHandler(
  IRepository<User> repository,
  IAuditLogService auditLogService,
  ILogger<RevokeTokenHandler> logger)
  : ICommandHandler<RevokeTokenCommand, Result>
{
  public async ValueTask<Result> Handle(RevokeTokenCommand command, CancellationToken cancellationToken)
  {
    var user = await repository.FirstOrDefaultAsync(new UserByIdSpec(command.UserId), cancellationToken);
    if (user is null)
    {
      return Result.NotFound();
    }

    user.RevokeRefreshToken();
    await repository.UpdateAsync(user, cancellationToken);

    logger.LogInformation("Refresh token revoked for user {UserId}", user.Id.Value);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AuthLogout,
      IsSuccess: true,
      UserId: user.Id.Value,
      UserEmail: user.Email,
      UserRole: user.Role.Name,
      EntityName: nameof(User),
      EntityId: user.Id.Value.ToString(),
      StatusCode: 204,
      Details: "User logged out and refresh token revoked."),
      cancellationToken);

    return Result.Success();
  }
}
