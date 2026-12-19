using Portfolio.UseCases.AuditLogs;
using Portfolio.UseCases.Auth.Interfaces;

namespace Portfolio.Web.Services;

public sealed class HttpAuditContextAccessor(
  IHttpContextAccessor httpContextAccessor,
  ICurrentUserService currentUserService) : IAuditContextAccessor
{
  public AuditRequestContext? GetCurrent()
  {
    var httpContext = httpContextAccessor.HttpContext;
    if (httpContext is null)
    {
      return null;
    }

    return new AuditRequestContext(
      UserId: currentUserService.UserId,
      UserEmail: currentUserService.Email,
      UserRole: currentUserService.Role,
      HttpMethod: httpContext.Request.Method,
      Path: httpContext.Request.Path.Value,
      IpAddress: httpContext.Connection.RemoteIpAddress?.ToString(),
      UserAgent: httpContext.Request.Headers.UserAgent.ToString(),
      TraceId: httpContext.TraceIdentifier);
  }
}
