using Portfolio.Core.AuditLogAggregate;
using Portfolio.UseCases.AuditLogs;

namespace Portfolio.Web.Middleware;

public sealed class AuditLoggingMiddleware(RequestDelegate next)
{
  private static readonly HashSet<string> MutatingMethods = new(StringComparer.OrdinalIgnoreCase)
  {
    HttpMethods.Post,
    HttpMethods.Put,
    HttpMethods.Patch,
    HttpMethods.Delete
  };

  public async Task InvokeAsync(HttpContext context, IAuditLogService auditLogService)
  {
    await next(context);

    var path = context.Request.Path;
    if (!MutatingMethods.Contains(context.Request.Method) ||
        path.StartsWithSegments("/auth", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/alive", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/scalar", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWithSegments("/openapi", StringComparison.OrdinalIgnoreCase))
    {
      return;
    }

    // 403 responses are already recorded as ACCESS_DENIED by JwtBearerEvents.OnForbidden.
    if (context.Response.StatusCode == StatusCodes.Status403Forbidden)
    {
      return;
    }

    // Avoid duplicating business-level audit logs for role updates handled in UpdateUserRoleHandler.
    if (path.Value?.StartsWith("/admin/users/", StringComparison.OrdinalIgnoreCase) == true &&
        path.Value.EndsWith("/role", StringComparison.OrdinalIgnoreCase) &&
        context.Response.StatusCode is >= 200 and < 300)
    {
      return;
    }

    var isSuccess = context.Response.StatusCode < StatusCodes.Status400BadRequest;
    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.HttpRequest,
      IsSuccess: isSuccess,
      StatusCode: context.Response.StatusCode,
      Details: $"{context.Request.Method} {path.Value} completed with status {context.Response.StatusCode}."));
  }
}
