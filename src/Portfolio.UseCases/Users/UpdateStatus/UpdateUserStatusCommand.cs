using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.Core.UserAggregate.Specifications;
using Portfolio.UseCases.AuditLogs;
using Portfolio.UseCases.Auth;

namespace Portfolio.UseCases.Users.UpdateStatus;

public sealed record UpdateUserStatusCommand(
  UserId TargetUserId,
  bool IsActive,
  int ActingAdminId) : ICommand<Result<UserDto>>;

public sealed class UpdateUserStatusHandler(
  IRepository<User> repository,
  IAuditLogService auditLogService)
  : ICommandHandler<UpdateUserStatusCommand, Result<UserDto>>
{
  public async ValueTask<Result<UserDto>> Handle(
    UpdateUserStatusCommand command,
    CancellationToken cancellationToken)
  {
    if (!command.IsActive && command.TargetUserId.Value == command.ActingAdminId)
    {
      return Result.Invalid(new ValidationError(nameof(command.TargetUserId), "Admins cannot deactivate their own account."));
    }

    var user = await repository.FirstOrDefaultAsync(new UserByIdSpec(command.TargetUserId), cancellationToken);
    if (user is null)
    {
      return Result.NotFound();
    }

    if (command.IsActive)
    {
      user.Activate();
    }
    else
    {
      user.Deactivate();
    }

    await repository.UpdateAsync(user, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.UserStatusUpdated,
      IsSuccess: true,
      EntityName: nameof(User),
      EntityId: user.Id.Value.ToString(),
      StatusCode: 200,
      Details: $"User {user.Email} status set to {(user.IsActive ? "Active" : "Inactive")}."),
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
