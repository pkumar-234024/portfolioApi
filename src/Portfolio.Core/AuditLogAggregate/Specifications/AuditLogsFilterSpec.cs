namespace Portfolio.Core.AuditLogAggregate.Specifications;

public sealed class AuditLogsFilterSpec : Specification<AuditLog>
{
  public AuditLogsFilterSpec(
    int skip,
    int take,
    string? action = null,
    int? userId = null,
    bool? isSuccess = null,
    DateTimeOffset? fromUtc = null,
    DateTimeOffset? toUtc = null)
  {
    if (!string.IsNullOrWhiteSpace(action))
    {
      var normalizedAction = action.Trim();
      Query.Where(x => x.Action == normalizedAction);
    }

    if (userId.HasValue)
    {
      Query.Where(x => x.UserId == userId.Value);
    }

    if (isSuccess.HasValue)
    {
      Query.Where(x => x.IsSuccess == isSuccess.Value);
    }

    if (fromUtc.HasValue)
    {
      Query.Where(x => x.CreatedAtUtc >= fromUtc.Value);
    }

    if (toUtc.HasValue)
    {
      Query.Where(x => x.CreatedAtUtc <= toUtc.Value);
    }

    Query
      .OrderByDescending(x => x.CreatedAtUtc)
      .Skip(skip)
      .Take(take);
  }
}
