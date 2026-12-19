using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.Auth;

namespace Portfolio.UseCases.Users.UpdateRole;

public sealed record UpdateUserRoleCommand(UserId UserId, string RoleName) : ICommand<Result<UserDto>>;
