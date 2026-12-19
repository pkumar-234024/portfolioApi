using Portfolio.Core.AuditLogAggregate;
using Portfolio.Infrastructure.Data;
using Portfolio.UseCases.AuditLogs;

namespace Portfolio.Infrastructure.Audit;

public sealed class AuditLogService(
  AppDbContext dbContext,
  IAuditContextAccessor auditContextAccessor,
  ILogger<AuditLogService> logger) : IAuditLogService
{
  public async Task LogAsync(AuditLogEntry entry, CancellationToken cancellationToken = default)
  {
    try
    {
      var requestContext = auditContextAccessor.GetCurrent();

      var auditLog = AuditLog.Create(
        action: entry.Action,
        isSuccess: entry.IsSuccess,
        userId: entry.UserId ?? requestContext?.UserId,
        userEmail: entry.UserEmail ?? requestContext?.UserEmail,
        userRole: entry.UserRole ?? requestContext?.UserRole,
        entityName: entry.EntityName,
        entityId: entry.EntityId,
        httpMethod: entry.HttpMethod ?? requestContext?.HttpMethod,
        path: entry.Path ?? requestContext?.Path,
        statusCode: entry.StatusCode,
        ipAddress: entry.IpAddress ?? requestContext?.IpAddress,
        userAgent: entry.UserAgent ?? requestContext?.UserAgent,
        traceId: entry.TraceId ?? requestContext?.TraceId,
        details: entry.Details);

      dbContext.AuditLogs.Add(auditLog);
      await dbContext.SaveChangesAsync(cancellationToken);
    }
    catch (Exception ex)
    {
      // Audit persistence failures must never break the primary user operation.
      logger.LogError(ex, "Failed to persist audit log for action {AuditAction}", entry.Action);
    }
  }
}
