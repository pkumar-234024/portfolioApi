namespace Portfolio.Core.AuditLogAggregate;

public class AuditLog : EntityBase<AuditLog, AuditLogId>, IAggregateRoot
{
  public const int MaxActionLength = 100;
  public const int MaxEmailLength = 256;
  public const int MaxRoleLength = 50;
  public const int MaxEntityNameLength = 100;
  public const int MaxEntityIdLength = 100;
  public const int MaxHttpMethodLength = 16;
  public const int MaxPathLength = 512;
  public const int MaxIpAddressLength = 64;
  public const int MaxUserAgentLength = 512;
  public const int MaxTraceIdLength = 128;
  public const int MaxDetailsLength = 2000;

  public int? UserId { get; private set; }
  public string? UserEmail { get; private set; }
  public string? UserRole { get; private set; }
  public string Action { get; private set; } = string.Empty;
  public string? EntityName { get; private set; }
  public string? EntityId { get; private set; }
  public string? HttpMethod { get; private set; }
  public string? Path { get; private set; }
  public int? StatusCode { get; private set; }
  public string? IpAddress { get; private set; }
  public string? UserAgent { get; private set; }
  public string? TraceId { get; private set; }
  public bool IsSuccess { get; private set; }
  public string? Details { get; private set; }
  public DateTimeOffset CreatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;

  // Required by EF Core
  private AuditLog() { }

  public static AuditLog Create(
    string action,
    bool isSuccess,
    int? userId = null,
    string? userEmail = null,
    string? userRole = null,
    string? entityName = null,
    string? entityId = null,
    string? httpMethod = null,
    string? path = null,
    int? statusCode = null,
    string? ipAddress = null,
    string? userAgent = null,
    string? traceId = null,
    string? details = null)
  {
    Guard.Against.NullOrWhiteSpace(action);

    return new AuditLog
    {
      Action = Truncate(action.Trim(), MaxActionLength)!,
      IsSuccess = isSuccess,
      UserId = userId,
      UserEmail = Truncate(userEmail?.Trim().ToLowerInvariant(), MaxEmailLength),
      UserRole = Truncate(userRole?.Trim(), MaxRoleLength),
      EntityName = Truncate(entityName?.Trim(), MaxEntityNameLength),
      EntityId = Truncate(entityId?.Trim(), MaxEntityIdLength),
      HttpMethod = Truncate(httpMethod?.Trim().ToUpperInvariant(), MaxHttpMethodLength),
      Path = Truncate(path?.Trim(), MaxPathLength),
      StatusCode = statusCode,
      IpAddress = Truncate(ipAddress?.Trim(), MaxIpAddressLength),
      UserAgent = Truncate(userAgent?.Trim(), MaxUserAgentLength),
      TraceId = Truncate(traceId?.Trim(), MaxTraceIdLength),
      Details = Truncate(details, MaxDetailsLength),
      CreatedAtUtc = DateTimeOffset.UtcNow
    };
  }

  private static string? Truncate(string? value, int maxLength)
  {
    if (string.IsNullOrEmpty(value))
    {
      return null;
    }

    return value.Length <= maxLength ? value : value[..maxLength];
  }
}
