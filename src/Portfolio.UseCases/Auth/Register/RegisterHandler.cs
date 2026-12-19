using Microsoft.Extensions.Logging;
using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.Core.UserAggregate.Specifications;
using Portfolio.UseCases.AuditLogs;
using Portfolio.UseCases.Auth.Interfaces;

namespace Portfolio.UseCases.Auth.Register;

public class RegisterHandler(
  IRepository<User> repository,
  IPasswordHasher passwordHasher,
  IJwtTokenGenerator jwtTokenGenerator,
  IAuditLogService auditLogService,
  ILogger<RegisterHandler> logger)
  : ICommandHandler<RegisterCommand, Result<AuthResultDto>>
{
  public async ValueTask<Result<AuthResultDto>> Handle(RegisterCommand command, CancellationToken cancellationToken)
  {
    var normalizedEmail = User.NormalizeEmail(command.Email);
    var existingUser = await repository.FirstOrDefaultAsync(new UserByEmailSpec(normalizedEmail), cancellationToken);
    if (existingUser is not null)
    {
      logger.LogWarning("Registration rejected: email {Email} is already registered", normalizedEmail);

      await auditLogService.LogAsync(new AuditLogEntry(
        Action: AuditActions.AuthRegisterFailed,
        IsSuccess: false,
        UserEmail: normalizedEmail,
        EntityName: nameof(User),
        StatusCode: 409,
        Details: "Email is already registered."),
        cancellationToken);

      return Result.Conflict("A user with this email already exists.");
    }

    var passwordHash = passwordHasher.Hash(command.Password);
    var user = new User(command.FullName, normalizedEmail, passwordHash, UserRole.User);

    // Persist first so the database-generated UserId is included in the JWT 'sub' claim.
    var createdUser = await repository.AddAsync(user, cancellationToken);

    var tokens = jwtTokenGenerator.GenerateTokens(createdUser);
    createdUser.SetRefreshToken(tokens.RefreshToken, tokens.RefreshTokenExpiresAtUtc);
    await repository.UpdateAsync(createdUser, cancellationToken);

    logger.LogInformation("User registered successfully with ID {UserId} and email {Email}",
      createdUser.Id.Value, createdUser.Email);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AuthRegister,
      IsSuccess: true,
      UserId: createdUser.Id.Value,
      UserEmail: createdUser.Email,
      UserRole: createdUser.Role.Name,
      EntityName: nameof(User),
      EntityId: createdUser.Id.Value.ToString(),
      StatusCode: 201,
      Details: "User registered successfully."),
      cancellationToken);

    return new AuthResultDto(
      createdUser.Id.Value,
      createdUser.FullName,
      createdUser.Email,
      createdUser.Role.Name,
      tokens.AccessToken,
      tokens.RefreshToken,
      tokens.AccessTokenExpiresAtUtc);
  }
}
