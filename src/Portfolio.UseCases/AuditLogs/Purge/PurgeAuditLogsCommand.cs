using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.AuditLogAggregate.Specifications;

namespace Portfolio.UseCases.AuditLogs.Purge;

public sealed record PurgeAuditLogsCommand(int OlderThanDays) : ICommand<Result<int>>;

public sealed class PurgeAuditLogsHandler(
  IRepository<AuditLog> repository,
  IAuditLogService auditLogService)
  : ICommandHandler<PurgeAuditLogsCommand, Result<int>>
{
  public async ValueTask<Result<int>> Handle(
    PurgeAuditLogsCommand command,
    CancellationToken cancellationToken)
  {
    if (command.OlderThanDays < 1)
    {
      return Result.Invalid(new ValidationError(nameof(command.OlderThanDays), "older_than_days must be at least 1."));
    }

    var cutoffUtc = DateTimeOffset.UtcNow.AddDays(-command.OlderThanDays);
    var oldLogs = await repository.ListAsync(new AuditLogsOlderThanSpec(cutoffUtc), cancellationToken);
    var deletedCount = oldLogs.Count;

    if (deletedCount > 0)
    {
      await repository.DeleteRangeAsync(oldLogs, cancellationToken);
    }

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AuditLogsPurged,
      IsSuccess: true,
      EntityName: nameof(AuditLog),
      StatusCode: 200,
      Details: $"Purged {deletedCount} audit log(s) older than {command.OlderThanDays} day(s)."),
      cancellationToken);

    return deletedCount;
  }
}
