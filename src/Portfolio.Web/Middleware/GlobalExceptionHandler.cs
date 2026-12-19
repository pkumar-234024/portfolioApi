using Microsoft.AspNetCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Portfolio.Core.AuditLogAggregate;
using Portfolio.UseCases.AuditLogs;
using Vogen;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Portfolio.Web.Middleware;

public sealed class GlobalExceptionHandler(
  ILogger<GlobalExceptionHandler> logger,
  IHostEnvironment environment,
  IProblemDetailsService problemDetailsService,
  IServiceScopeFactory serviceScopeFactory) : IExceptionHandler
{
  private const int ClientClosedRequestStatusCode = 499;

  public async ValueTask<bool> TryHandleAsync(
    HttpContext httpContext,
    Exception exception,
    CancellationToken cancellationToken)
  {
    var (statusCode, title, detail, rfcType) = MapException(exception);
    var traceId = httpContext.TraceIdentifier;
    var userId = httpContext.User.FindFirst("sub")?.Value ?? "anonymous";

    if (statusCode == ClientClosedRequestStatusCode)
    {
      logger.LogInformation(
        "Request cancelled by client: {Method} {Path} TraceId={TraceId} UserId={UserId}",
        httpContext.Request.Method,
        httpContext.Request.Path,
        traceId,
        userId);
    }
    else if (statusCode >= StatusCodes.Status500InternalServerError)
    {
      logger.LogError(
        exception,
        "Unhandled exception occurred: {Method} {Path} StatusCode={StatusCode} TraceId={TraceId} UserId={UserId}",
        httpContext.Request.Method,
        httpContext.Request.Path,
        statusCode,
        traceId,
        userId);
    }
    else
    {
      logger.LogWarning(
        exception,
        "Handled client exception: {Method} {Path} StatusCode={StatusCode} TraceId={TraceId} UserId={UserId} Message={Message}",
        httpContext.Request.Method,
        httpContext.Request.Path,
        statusCode,
        traceId,
        userId,
        exception.Message);
    }

    if (statusCode != ClientClosedRequestStatusCode)
    {
      try
      {
        using var scope = serviceScopeFactory.CreateScope();
        var auditLogService = scope.ServiceProvider.GetRequiredService<IAuditLogService>();
        await auditLogService.LogAsync(new AuditLogEntry(
          Action: AuditActions.UnhandledException,
          IsSuccess: false,
          StatusCode: statusCode,
          Details: $"{exception.GetType().Name}: {detail}"),
          cancellationToken);
      }
      catch (Exception auditEx)
      {
        logger.LogError(auditEx, "Failed to persist exception audit log for TraceId={TraceId}", traceId);
      }
    }

    if (httpContext.Response.HasStarted)
    {
      return false;
    }

    httpContext.Response.StatusCode = statusCode;

    var problemDetails = new ProblemDetails
    {
      Type = rfcType,
      Title = title,
      Status = statusCode,
      Detail = statusCode >= StatusCodes.Status500InternalServerError && !environment.IsDevelopment()
        ? "An unexpected error occurred. Please try again later."
        : detail,
      Instance = httpContext.Request.Path
    };

    problemDetails.Extensions["traceId"] = traceId;
    problemDetails.Extensions["timestamp"] = DateTimeOffset.UtcNow;

    if (environment.IsDevelopment())
    {
      problemDetails.Extensions["exceptionType"] = exception.GetType().FullName;
      problemDetails.Extensions["stackTrace"] = exception.StackTrace;
    }

    return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
    {
      HttpContext = httpContext,
      Exception = exception,
      ProblemDetails = problemDetails
    });
  }

  private static (int StatusCode, string Title, string Detail, string RfcType) MapException(Exception exception)
    => exception switch
    {
      ValueObjectValidationException ex => (
        StatusCodes.Status400BadRequest,
        "Validation Error",
        ex.Message,
        "https://tools.ietf.org/html/rfc9110#section-15.5.1"),

      BadHttpRequestException ex => (
        ex.StatusCode,
        "Bad Request",
        ex.Message,
        "https://tools.ietf.org/html/rfc9110#section-15.5.1"),

      ArgumentException ex => (
        StatusCodes.Status400BadRequest,
        "Invalid Request",
        ex.Message,
        "https://tools.ietf.org/html/rfc9110#section-15.5.1"),

      FormatException ex => (
        StatusCodes.Status400BadRequest,
        "Invalid Format",
        ex.Message,
        "https://tools.ietf.org/html/rfc9110#section-15.5.1"),

      UnauthorizedAccessException ex => (
        StatusCodes.Status401Unauthorized,
        "Unauthorized",
        string.IsNullOrWhiteSpace(ex.Message) ? "Authentication is required." : ex.Message,
        "https://tools.ietf.org/html/rfc9110#section-15.5.2"),

      SecurityTokenException => (
        StatusCodes.Status401Unauthorized,
        "Unauthorized",
        "The provided security token is invalid.",
        "https://tools.ietf.org/html/rfc9110#section-15.5.2"),

      KeyNotFoundException ex => (
        StatusCodes.Status404NotFound,
        "Resource Not Found",
        ex.Message,
        "https://tools.ietf.org/html/rfc9110#section-15.5.5"),

      OperationCanceledException => (
        ClientClosedRequestStatusCode,
        "Client Closed Request",
        "The request was cancelled before it completed.",
        "https://tools.ietf.org/html/rfc9110#section-15.5"),

      _ => (
        StatusCodes.Status500InternalServerError,
        "Internal Server Error",
        exception.Message,
        "https://tools.ietf.org/html/rfc9110#section-15.6.1")
    };
}
