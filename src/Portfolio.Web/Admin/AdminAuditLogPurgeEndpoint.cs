using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.UseCases.AuditLogs.Purge;
using Portfolio.Web.Configurations;

namespace Portfolio.Web.Admin;

public sealed class PurgeAuditLogsRequest
{
  public const string Route = "/admin/audit-logs";

  [BindFrom("older_than_days")]
  public int OlderThanDays { get; init; } = 90;
}

public sealed record PurgeAuditLogsResponse(int DeletedCount, int OlderThanDays);

public sealed class PurgeAuditLogsValidator : Validator<PurgeAuditLogsRequest>
{
  public PurgeAuditLogsValidator()
  {
    RuleFor(x => x.OlderThanDays)
      .GreaterThanOrEqualTo(1)
      .WithMessage("older_than_days must be at least 1.");
  }
}

public sealed class PurgeAuditLogs(IMediator mediator)
  : Endpoint<PurgeAuditLogsRequest, Results<Ok<PurgeAuditLogsResponse>, ValidationProblem>>
{
  public override void Configure()
  {
    Delete(PurgeAuditLogsRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s =>
    {
      s.Summary = "Purge old audit logs (Admin only)";
      s.Description = "Deletes audit log records older than the specified number of days (minimum 1) and records an AUDIT_LOGS_PURGED entry.";
    });
  }

  public override async Task<Results<Ok<PurgeAuditLogsResponse>, ValidationProblem>>
    ExecuteAsync(PurgeAuditLogsRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new PurgeAuditLogsCommand(request.OlderThanDays), ct);
    return result.Status switch
    {
      ResultStatus.Ok => TypedResults.Ok(new PurgeAuditLogsResponse(result.Value, request.OlderThanDays)),
      _ => TypedResults.ValidationProblem(result.ValidationErrors
        .GroupBy(e => e.Identifier ?? string.Empty)
        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
    };
  }
}
