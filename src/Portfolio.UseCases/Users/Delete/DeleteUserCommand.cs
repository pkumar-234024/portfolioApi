using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.BioDataAggregate.Specifications;
using Portfolio.Core.UserAggregate;
using Portfolio.Core.UserAggregate.Specifications;
using Portfolio.UseCases.AuditLogs;
using Portfolio.UseCases.BioData;

namespace Portfolio.UseCases.Users.Delete;

public sealed record DeleteUserCommand(
  UserId TargetUserId,
  int ActingAdminId) : ICommand<Result>;

public sealed class DeleteUserHandler(
  IRepository<User> userRepository,
  IReadRepository<Core.BioDataAggregate.BioData> bioDataRepository,
  IBioDataPhotoService photoService,
  IAuditLogService auditLogService)
  : ICommandHandler<DeleteUserCommand, Result>
{
  public async ValueTask<Result> Handle(
    DeleteUserCommand command,
    CancellationToken cancellationToken)
  {
    if (command.TargetUserId.Value == command.ActingAdminId)
    {
      return Result.Invalid(new ValidationError(nameof(command.TargetUserId), "Admins cannot delete their own account."));
    }

    var user = await userRepository.FirstOrDefaultAsync(new UserByIdSpec(command.TargetUserId), cancellationToken);
    if (user is null)
    {
      return Result.NotFound();
    }

    var userBioDatas = await bioDataRepository.ListAsync(new BioDatasByUserSpec(command.TargetUserId), cancellationToken);
    var photoUrls = userBioDatas
      .SelectMany(b => new[] { b.PhotoUrl, b.SecondaryPhotoUrl })
      .Where(url => !string.IsNullOrWhiteSpace(url))
      .ToList();

    var deletedEmail = user.Email;
    var deletedId = user.Id.Value.ToString();

    await userRepository.DeleteAsync(user, cancellationToken);

    foreach (var url in photoUrls)
    {
      await photoService.DeleteIfExistsAsync(url, cancellationToken);
    }

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.UserDeleted,
      IsSuccess: true,
      EntityName: nameof(User),
      EntityId: deletedId,
      StatusCode: 204,
      Details: $"Deleted user {deletedEmail} along with {userBioDatas.Count} bio-data profile(s)."),
      cancellationToken);

    return Result.Success();
  }
}
