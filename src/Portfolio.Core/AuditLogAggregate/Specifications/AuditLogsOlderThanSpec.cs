namespace Portfolio.Core.AuditLogAggregate.Specifications;

public sealed class AuditLogsOlderThanSpec : Specification<AuditLog>
{
  public AuditLogsOlderThanSpec(DateTimeOffset cutoffUtc)
  {
    Query.Where(x => x.CreatedAtUtc < cutoffUtc);
  }
}
