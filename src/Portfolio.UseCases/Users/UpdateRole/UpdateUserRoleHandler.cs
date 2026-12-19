using Microsoft.Extensions.Logging;
using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.Core.UserAggregate.Specifications;
using Portfolio.UseCases.AuditLogs;
using Portfolio.UseCases.Auth;

namespace Portfolio.UseCases.Users.UpdateRole;

public sealed class UpdateUserRoleHandler(
  IRepository<User> repository,
  IAuditLogService auditLogService,
  ILogger<UpdateUserRoleHandler> logger)
  : ICommandHandler<UpdateUserRoleCommand, Result<UserDto>>
{
  public async ValueTask<Result<UserDto>> Handle(
    UpdateUserRoleCommand command,
    CancellationToken cancellationToken)
  {
    if (!UserRole.TryFromName(command.RoleName.Trim(), ignoreCase: true, out var newRole))
    {
      return Result.Invalid(new ValidationError(
        nameof(command.RoleName),
        $"Invalid role '{command.RoleName}'. Allowed roles: {string.Join(", ", UserRole.List.Select(r => r.Name))}."));
    }

    var user = await repository.FirstOrDefaultAsync(new UserByIdSpec(command.UserId), cancellationToken);
    if (user is null)
    {
      return Result.NotFound();
    }

    var previousRole = user.Role.Name;
    if (user.Role == newRole)
    {
      return new UserDto(
        user.Id.Value,
        user.FullName,
        user.Email,
        user.Role.Name,
        user.IsActive,
        user.CreatedAtUtc);
    }

    user.UpdateRole(newRole);
    await repository.UpdateAsync(user, cancellationToken);

    logger.LogInformation("Updated role for user {UserId} from {PreviousRole} to {NewRole}",
      user.Id.Value, previousRole, newRole.Name);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.UserRoleUpdated,
      IsSuccess: true,
      EntityName: nameof(User),
      EntityId: user.Id.Value.ToString(),
      Details: $"Role changed for user {user.Email}: {previousRole} -> {newRole.Name}"),
      cancellationToken);

    return new UserDto(
      user.Id.Value,
      user.FullName,
      user.Email,
      user.Role.Name,
      user.IsActive,
      user.CreatedAtUtc);
  }
}
