using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.Core.UserAggregate.Specifications;
using Portfolio.UseCases.AuditLogs;
using Portfolio.UseCases.Auth;
using Portfolio.UseCases.Auth.Interfaces;

namespace Portfolio.UseCases.Users.AdminCrud;

public sealed record AdminGetUserByIdQuery(UserId UserId) : IQuery<Result<UserDto>>;

public sealed class AdminGetUserByIdHandler(IReadRepository<User> repository)
  : IQueryHandler<AdminGetUserByIdQuery, Result<UserDto>>
{
  public async ValueTask<Result<UserDto>> Handle(AdminGetUserByIdQuery query, CancellationToken cancellationToken)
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

public sealed record AdminCreateUserCommand(
  string FullName,
  string Email,
  string Password,
  string RoleName,
  bool IsActive = true) : ICommand<Result<UserDto>>
{
  public override string ToString()
    => $"AdminCreateUserCommand {{ FullName = {FullName}, Email = {Email}, RoleName = {RoleName}, IsActive = {IsActive}, Password = [REDACTED] }}";
}

public sealed class AdminCreateUserHandler(
  IRepository<User> repository,
  IPasswordHasher passwordHasher,
  IAuditLogService auditLogService)
  : ICommandHandler<AdminCreateUserCommand, Result<UserDto>>
{
  public async ValueTask<Result<UserDto>> Handle(AdminCreateUserCommand command, CancellationToken cancellationToken)
  {
    if (!UserRole.TryFromName(command.RoleName.Trim(), ignoreCase: true, out var role))
    {
      return Result.Invalid(new ValidationError(
        nameof(command.RoleName),
        $"Invalid role '{command.RoleName}'. Allowed roles: {string.Join(", ", UserRole.List.Select(r => r.Name))}."));
    }

    var normalizedEmail = User.NormalizeEmail(command.Email);
    var existing = await repository.FirstOrDefaultAsync(new UserByEmailSpec(normalizedEmail), cancellationToken);
    if (existing is not null)
    {
      return Result.Conflict("A user with this email already exists.");
    }

    var user = new User(command.FullName, normalizedEmail, passwordHasher.Hash(command.Password), role);
    if (!command.IsActive)
    {
      user.Deactivate();
    }

    var created = await repository.AddAsync(user, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AdminUserCreated,
      IsSuccess: true,
      EntityName: nameof(User),
      EntityId: created.Id.Value.ToString(),
      StatusCode: 201,
      Details: $"Admin created user {created.Email} with role {created.Role.Name} (IsActive={created.IsActive})."),
      cancellationToken);

    return new UserDto(
      created.Id.Value,
      created.FullName,
      created.Email,
      created.Role.Name,
      created.IsActive,
      created.CreatedAtUtc);
  }
}

public sealed record AdminUpdateUserCommand(
  UserId TargetUserId,
  string FullName,
  string Email,
  string RoleName,
  bool IsActive,
  string? NewPassword,
  int ActingAdminId) : ICommand<Result<UserDto>>
{
  public override string ToString()
    => $"AdminUpdateUserCommand {{ TargetUserId = {TargetUserId}, FullName = {FullName}, Email = {Email}, RoleName = {RoleName}, IsActive = {IsActive}, NewPassword = [REDACTED] }}";
}

public sealed class AdminUpdateUserHandler(
  IRepository<User> repository,
  IPasswordHasher passwordHasher,
  IAuditLogService auditLogService)
  : ICommandHandler<AdminUpdateUserCommand, Result<UserDto>>
{
  public async ValueTask<Result<UserDto>> Handle(AdminUpdateUserCommand command, CancellationToken cancellationToken)
  {
    if (!UserRole.TryFromName(command.RoleName.Trim(), ignoreCase: true, out var newRole))
    {
      return Result.Invalid(new ValidationError(
        nameof(command.RoleName),
        $"Invalid role '{command.RoleName}'. Allowed roles: {string.Join(", ", UserRole.List.Select(r => r.Name))}."));
    }

    if (!command.IsActive && command.TargetUserId.Value == command.ActingAdminId)
    {
      return Result.Invalid(new ValidationError(nameof(command.IsActive), "Admins cannot deactivate their own account."));
    }

    var user = await repository.FirstOrDefaultAsync(new UserByIdSpec(command.TargetUserId), cancellationToken);
    if (user is null)
    {
      return Result.NotFound();
    }

    var normalizedEmail = User.NormalizeEmail(command.Email);
    if (!string.Equals(user.Email, normalizedEmail, StringComparison.OrdinalIgnoreCase))
    {
      var emailOwner = await repository.FirstOrDefaultAsync(new UserByEmailSpec(normalizedEmail), cancellationToken);
      if (emailOwner is not null && emailOwner.Id != user.Id)
      {
        return Result.Conflict("A user with this email already exists.");
      }
    }

    user.UpdateDetails(command.FullName, normalizedEmail);
    user.UpdateRole(newRole);

    if (command.IsActive)
    {
      user.Activate();
    }
    else
    {
      user.Deactivate();
    }

    if (!string.IsNullOrWhiteSpace(command.NewPassword))
    {
      user.UpdatePasswordHash(passwordHasher.Hash(command.NewPassword));
    }

    await repository.UpdateAsync(user, cancellationToken);

    await auditLogService.LogAsync(new AuditLogEntry(
      Action: AuditActions.AdminUserUpdated,
      IsSuccess: true,
      EntityName: nameof(User),
      EntityId: user.Id.Value.ToString(),
      StatusCode: 200,
      Details: $"Admin updated user {user.Email} (Role={user.Role.Name}, IsActive={user.IsActive}, PasswordChanged={!string.IsNullOrWhiteSpace(command.NewPassword)})."),
      cancellationToken);

    return new UserDto(
      user.Id.Value,
      user.FullName,
      user.Email,
      user.Role.Name,
      user.IsActive,
      user.CreatedAtUtc);
  }
}
