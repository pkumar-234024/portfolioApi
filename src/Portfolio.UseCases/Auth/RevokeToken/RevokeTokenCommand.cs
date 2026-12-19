using Portfolio.Core.UserAggregate;

namespace Portfolio.UseCases.Auth.RevokeToken;

public record RevokeTokenCommand(UserId UserId) : ICommand<Result>;
