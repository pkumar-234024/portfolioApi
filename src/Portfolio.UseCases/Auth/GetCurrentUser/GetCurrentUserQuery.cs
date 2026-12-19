using Portfolio.Core.UserAggregate;

namespace Portfolio.UseCases.Auth.GetCurrentUser;

public record GetCurrentUserQuery(UserId UserId) : IQuery<Result<UserDto>>;
