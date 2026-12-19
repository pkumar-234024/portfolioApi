namespace Portfolio.UseCases.AuditLogs.List;

public sealed record ListAuditLogsQuery(
  int Page = 1,
  int PerPage = Constants.DEFAULT_PAGE_SIZE,
  string? Action = null,
  int? UserId = null,
  bool? IsSuccess = null,
  DateTimeOffset? FromUtc = null,
  DateTimeOffset? ToUtc = null) : IQuery<Result<PagedResult<AuditLogDto>>>;
