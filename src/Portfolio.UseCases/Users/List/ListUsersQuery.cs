using Portfolio.UseCases.Auth;

namespace Portfolio.UseCases.Users.List;

public sealed record ListUsersQuery(
  int Page = 1,
  int PerPage = Constants.DEFAULT_PAGE_SIZE) : IQuery<Result<PagedResult<UserDto>>>;
