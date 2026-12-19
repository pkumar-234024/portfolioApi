using Portfolio.Core.UserAggregate;
using Portfolio.Core.UserAggregate.Specifications;
using Portfolio.UseCases.Auth;

namespace Portfolio.UseCases.Users.List;

public sealed class ListUsersHandler(IReadRepository<User> repository)
  : IQueryHandler<ListUsersQuery, Result<PagedResult<UserDto>>>
{
  public async ValueTask<Result<PagedResult<UserDto>>> Handle(
    ListUsersQuery query,
    CancellationToken cancellationToken)
  {
    var page = Math.Max(1, query.Page);
    var perPage = Math.Clamp(query.PerPage, 1, Constants.MAX_PAGE_SIZE);
    var skip = (page - 1) * perPage;

    var totalCount = await repository.CountAsync(cancellationToken);
    var users = await repository.ListAsync(new UsersPagedSpec(skip, perPage), cancellationToken);

    var items = users
      .Select(u => new UserDto(
        u.Id.Value,
        u.FullName,
        u.Email,
        u.Role.Name,
        u.IsActive,
        u.CreatedAtUtc))
      .ToList();

    var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)perPage);
    return new PagedResult<UserDto>(items, page, perPage, totalCount, totalPages);
  }
}
