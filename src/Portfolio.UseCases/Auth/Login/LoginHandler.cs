using Microsoft.Extensions.Logging;
using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.Core.UserAggregate.Specifications;
using Portfolio.UseCases.AuditLogs;
using Portfolio.UseCases.Auth.Interfaces;

namespace Portfolio.UseCases.Auth.Login;

public class LoginHandler(
  IRepository<User> repository,
  IPasswordHasher passwordHasher,
  IJwtTokenGenerator jwtTokenGenerator,
  IAuditLogService auditLogService,
  ILogger<LoginHandler> logger)
  : ICommandHandler<LoginCommand, Result<AuthResultDto>>
{
  public async ValueTask<Result<AuthResultDto>> Handle(LoginCommand command, CancellationToken cancellationToken)
  {
    var normalizedEmail = User.NormalizeEmail(command.Email);
    var user = await repository.FirstOrDefaultAsync(new UserByEmailSpec(normalizedEmail), cancellationToken);

    if (user is null || !user.IsActive || !passwordHasher.Verify(command.Password, user.PasswordHash))
    {
      logger.LogWarning("Failed login attempt for email {Email}", normalizedEmail);

      await auditLogService.LogAsync(new AuditLogEntry(
        Action: AuditActions.AuthLoginFailed,
        IsSuccess: false,
        UserId: user?.Id.Value,
        UserEmail: normalizedEmail,
        UserRole: user?.Role.Name,
        EntityName: nameof(User),
        EntityId: user?.Id.Value.ToString(),
        StatusCode: 401,
        Details: user is null ? "User not found." : !user.IsActive ? "User account is inactive." : "Invalid password."),
        cancellationToken);

      return Result.Unauthorized("Invalid email or password.");
    }

    var tokens = jwtTokenGenerator.GenerateTokens(user);
    user.SetRefreshToken(tokens.RefreshToken, tokens.RefreshTokenExpiresAtUtc);
    await repository.UpdateAsync(user, cancellationToken);

    logger.LogInformation("User {UserId} logged in successfully", user.Id.Value);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AuthLogin,
      IsSuccess: true,
      UserId: user.Id.Value,
      UserEmail: user.Email,
      UserRole: user.Role.Name,
      EntityName: nameof(User),
      EntityId: user.Id.Value.ToString(),
      StatusCode: 200,
      Details: "User logged in successfully."),
      cancellationToken);

    return new AuthResultDto(
      user.Id.Value,
      user.FullName,
      user.Email,
      user.Role.Name,
      tokens.AccessToken,
      tokens.RefreshToken,
      tokens.AccessTokenExpiresAtUtc);
  }
}
