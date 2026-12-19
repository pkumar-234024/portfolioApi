using Portfolio.Core.UserAggregate;
using Portfolio.Core.UserAggregate.Specifications;

namespace Portfolio.UseCases.Auth.GetCurrentUser;

public class GetCurrentUserHandler(IReadRepository<User> repository)
  : IQueryHandler<GetCurrentUserQuery, Result<UserDto>>
{
  public async ValueTask<Result<UserDto>> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken)
  {
    var user = await repository.FirstOrDefaultAsync(new UserByIdSpec(query.UserId), cancellationToken);
    if (user is null)
    {
      return Result.NotFound();
    }

    return new UserDto(
      user.Id.Value,
      user.FullName,
      user.Email,
      user.Role.Name,
      user.IsActive,
      user.CreatedAtUtc);
  }
}
