namespace Portfolio.UseCases.AuditLogs;

public sealed record AuditLogEntry(
  string Action,
  bool IsSuccess,
  int? UserId = null,
  string? UserEmail = null,
  string? UserRole = null,
  string? EntityName = null,
  string? EntityId = null,
  string? HttpMethod = null,
  string? Path = null,
  int? StatusCode = null,
  string? IpAddress = null,
  string? UserAgent = null,
  string? TraceId = null,
  string? Details = null);

public sealed record AuditLogDto(
  int Id,
  int? UserId,
  string? UserEmail,
  string? UserRole,
  string Action,
  string? EntityName,
  string? EntityId,
  string? HttpMethod,
  string? Path,
  int? StatusCode,
  string? IpAddress,
  string? UserAgent,
  string? TraceId,
  bool IsSuccess,
  string? Details,
  DateTimeOffset CreatedAtUtc);

public sealed record AuditRequestContext(
  int? UserId,
  string? UserEmail,
  string? UserRole,
  string? HttpMethod,
  string? Path,
  string? IpAddress,
  string? UserAgent,
  string? TraceId);

public interface IAuditContextAccessor
{
  AuditRequestContext? GetCurrent();
}

public interface IAuditLogService
{
  Task LogAsync(AuditLogEntry entry, CancellationToken cancellationToken = default);
}
