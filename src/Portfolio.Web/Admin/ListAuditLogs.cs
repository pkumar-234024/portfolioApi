using FluentValidation;
using Portfolio.UseCases.AuditLogs.List;
using Portfolio.Web.Configurations;

namespace Portfolio.Web.Admin;

public sealed class ListAuditLogs(IMediator mediator)
  : Endpoint<ListAuditLogsRequest, AuditLogListResponse>
{
  public const string Route = "/admin/audit-logs";

  public override void Configure()
  {
    Get(Route);
    Policies(AuthConfig.AdminOnlyPolicy);

    Summary(s =>
    {
      s.Summary = "List audit logs (Admin only)";
      s.Description = "Returns a paginated, filterable list of security, request, and exception audit logs. Requires the Admin role.";
      s.Responses[200] = "Audit logs returned successfully";
      s.Responses[401] = "Authentication required";
      s.Responses[403] = "Admin role required";
    });

    Tags("Admin");

    Description(builder => builder
      .Produces<AuditLogListResponse>(200, "application/json")
      .ProducesProblem(401)
      .ProducesProblem(403));
  }

  public override async Task HandleAsync(ListAuditLogsRequest request, CancellationToken cancellationToken)
  {
    var result = await mediator.Send(
      new ListAuditLogsQuery(
        request.Page,
        request.PerPage,
        request.Action,
        request.UserId,
        request.IsSuccess,
        request.FromUtc,
        request.ToUtc),
      cancellationToken);

    var paged = result.Value;
    var items = paged.Items
      .Select(x => new AuditLogResponse(
        x.Id,
        x.UserId,
        x.UserEmail,
        x.UserRole,
        x.Action,
        x.EntityName,
        x.EntityId,
        x.HttpMethod,
        x.Path,
        x.StatusCode,
        x.IpAddress,
        x.UserAgent,
        x.TraceId,
        x.IsSuccess,
        x.Details,
        x.CreatedAtUtc))
      .ToList();

    await Send.OkAsync(
      new AuditLogListResponse(items, paged.Page, paged.PerPage, paged.TotalCount, paged.TotalPages),
      cancellationToken);
  }
}

public sealed class ListAuditLogsRequest
{
  [BindFrom("page")]
  public int Page { get; init; } = 1;

  [BindFrom("per_page")]
  public int PerPage { get; init; } = UseCases.Constants.DEFAULT_PAGE_SIZE;

  [BindFrom("action")]
  public string? Action { get; init; }

  [BindFrom("user_id")]
  public int? UserId { get; init; }

  [BindFrom("is_success")]
  public bool? IsSuccess { get; init; }

  [BindFrom("from_utc")]
  public DateTimeOffset? FromUtc { get; init; }

  [BindFrom("to_utc")]
  public DateTimeOffset? ToUtc { get; init; }
}

public sealed record AuditLogResponse(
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

public sealed record AuditLogListResponse(
  IReadOnlyList<AuditLogResponse> Items,
  int Page,
  int PerPage,
  int TotalCount,
  int TotalPages)
  : UseCases.PagedResult<AuditLogResponse>(Items, Page, PerPage, TotalCount, TotalPages);

public sealed class ListAuditLogsValidator : Validator<ListAuditLogsRequest>
{
  public ListAuditLogsValidator()
  {
    RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
    RuleFor(x => x.PerPage).InclusiveBetween(1, UseCases.Constants.MAX_PAGE_SIZE);
    RuleFor(x => x.UserId).GreaterThan(0).When(x => x.UserId.HasValue);
  }
}
