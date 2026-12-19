using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.AuditLogAggregate.Specifications;

namespace Portfolio.UseCases.AuditLogs.List;

public sealed class ListAuditLogsHandler(IReadRepository<AuditLog> repository)
  : IQueryHandler<ListAuditLogsQuery, Result<PagedResult<AuditLogDto>>>
{
  public async ValueTask<Result<PagedResult<AuditLogDto>>> Handle(
    ListAuditLogsQuery query,
    CancellationToken cancellationToken)
  {
    var page = Math.Max(1, query.Page);
    var perPage = Math.Clamp(query.PerPage, 1, Constants.MAX_PAGE_SIZE);
    var skip = (page - 1) * perPage;

    var countSpec = new AuditLogsCountSpec(query.Action, query.UserId, query.IsSuccess, query.FromUtc, query.ToUtc);
    var totalCount = await repository.CountAsync(countSpec, cancellationToken);

    var filterSpec = new AuditLogsFilterSpec(skip, perPage, query.Action, query.UserId, query.IsSuccess, query.FromUtc, query.ToUtc);
    var entities = await repository.ListAsync(filterSpec, cancellationToken);

    var items = entities
      .Select(x => new AuditLogDto(
        x.Id.Value,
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

    var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)perPage);
    return new PagedResult<AuditLogDto>(items, page, perPage, totalCount, totalPages);
  }
}
