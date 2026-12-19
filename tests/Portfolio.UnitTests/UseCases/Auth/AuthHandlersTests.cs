using Ardalis.Result;
using Ardalis.Specification;
using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.AuditLogs;
using Portfolio.UseCases.Auth.Interfaces;
using Portfolio.UseCases.Auth.Login;
using Portfolio.UseCases.Auth.RefreshToken;
using Portfolio.UseCases.Auth.Register;
using Portfolio.UseCases.Auth.RevokeToken;
using Portfolio.UseCases.Users.UpdateRole;

namespace Portfolio.UnitTests.UseCases.Auth;

public class AuthHandlersTests
{
  private readonly IRepository<User> _repository = Substitute.For<IRepository<User>>();
  private readonly IPasswordHasher _passwordHasher = Substitute.For<IPasswordHasher>();
  private readonly IJwtTokenGenerator _jwtTokenGenerator = Substitute.For<IJwtTokenGenerator>();
  private readonly IAuditLogService _auditLogService = Substitute.For<IAuditLogService>();

  private static TokenGenerationResult FakeTokens(string access = "access-token", string refresh = "refresh-token")
    => new(
      access,
      DateTimeOffset.UtcNow.AddMinutes(60),
      refresh,
      DateTimeOffset.UtcNow.AddDays(7));

  private static User CreateUser(int id = 1, string email = "alice@example.com", string hash = "hashed-pw", bool active = true)
  {
    var user = new User("Alice Example", email, hash, UserRole.User);
    typeof(User).GetProperty(nameof(User.Id))?.SetValue(user, UserId.From(id));
    if (!active)
    {
      user.Deactivate();
    }
    return user;
  }

  [Fact]
  public async Task Register_ReturnsConflict_AndLogsAudit_WhenEmailAlreadyExists()
  {
    var existing = CreateUser();
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<User>>(), Arg.Any<CancellationToken>())
      .Returns(existing);

    var handler = new RegisterHandler(
      _repository,
      _passwordHasher,
      _jwtTokenGenerator,
      _auditLogService,
      Substitute.For<ILogger<RegisterHandler>>());

    var result = await handler.Handle(
      new RegisterCommand("Alice", "ALICE@example.com", "Password123!"),
      CancellationToken.None);

    result.Status.ShouldBe(ResultStatus.Conflict);
    await _repository.DidNotReceive().AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    await _auditLogService.Received(1).LogAsync(
      Arg.Is<AuditLogEntry>(e => e.Action == AuditActions.AuthRegisterFailed && !e.IsSuccess),
      Arg.Any<CancellationToken>());
  }

  [Fact]
  public async Task Register_PersistsUserAndReturnsTokens_WhenValid()
  {
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<User>>(), Arg.Any<CancellationToken>())
      .Returns((User?)null);
    _passwordHasher.Hash("Password123!").Returns("hashed-pw");
    _repository.AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>())
      .Returns(callInfo =>
      {
        var savedUser = callInfo.Arg<User>();
        typeof(User).GetProperty(nameof(User.Id))?.SetValue(savedUser, UserId.From(42));
        return savedUser;
      });
    _jwtTokenGenerator.GenerateTokens(Arg.Any<User>()).Returns(FakeTokens());

    var handler = new RegisterHandler(
      _repository,
      _passwordHasher,
      _jwtTokenGenerator,
      _auditLogService,
      Substitute.For<ILogger<RegisterHandler>>());

    var result = await handler.Handle(
      new RegisterCommand("Alice Example", "ALICE@example.com", "Password123!"),
      CancellationToken.None);

    result.IsSuccess.ShouldBeTrue();
    result.Value.Email.ShouldBe("alice@example.com");
    result.Value.AccessToken.ShouldBe("access-token");
    result.Value.RefreshToken.ShouldBe("refresh-token");

    Received.InOrder(() =>
    {
      _repository.AddAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
      _jwtTokenGenerator.GenerateTokens(Arg.Any<User>());
      _repository.UpdateAsync(Arg.Any<User>(), Arg.Any<CancellationToken>());
    });

    await _auditLogService.Received(1).LogAsync(
      Arg.Is<AuditLogEntry>(e => e.Action == AuditActions.AuthRegister && e.IsSuccess),
      Arg.Any<CancellationToken>());
  }

  [Fact]
  public async Task Login_ReturnsUnauthorized_AndLogsAudit_WhenPasswordIsInvalid()
  {
    var user = CreateUser();
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<User>>(), Arg.Any<CancellationToken>())
      .Returns(user);
    _passwordHasher.Verify("wrong", "hashed-pw").Returns(false);

    var handler = new LoginHandler(
      _repository,
      _passwordHasher,
      _jwtTokenGenerator,
      _auditLogService,
      Substitute.For<ILogger<LoginHandler>>());

    var result = await handler.Handle(
      new LoginCommand("alice@example.com", "wrong"),
      CancellationToken.None);

    result.Status.ShouldBe(ResultStatus.Unauthorized);
    await _auditLogService.Received(1).LogAsync(
      Arg.Is<AuditLogEntry>(e => e.Action == AuditActions.AuthLoginFailed && !e.IsSuccess),
      Arg.Any<CancellationToken>());
  }

  [Fact]
  public async Task Login_ReturnsUnauthorized_WhenUserIsInactive()
  {
    var user = CreateUser(active: false);
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<User>>(), Arg.Any<CancellationToken>())
      .Returns(user);

    var handler = new LoginHandler(
      _repository,
      _passwordHasher,
      _jwtTokenGenerator,
      _auditLogService,
      Substitute.For<ILogger<LoginHandler>>());

    var result = await handler.Handle(
      new LoginCommand("alice@example.com", "Password123!"),
      CancellationToken.None);

    result.Status.ShouldBe(ResultStatus.Unauthorized);
  }

  [Fact]
  public async Task Refresh_RotatesTokens_WhenRefreshTokenIsValid()
  {
    var user = CreateUser();
    user.SetRefreshToken("old-refresh", DateTimeOffset.UtcNow.AddDays(1));
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<User>>(), Arg.Any<CancellationToken>())
      .Returns(user);
    _jwtTokenGenerator.GenerateTokens(user).Returns(FakeTokens("new-access", "new-refresh"));

    var handler = new RefreshTokenHandler(
      _repository,
      _jwtTokenGenerator,
      _auditLogService,
      Substitute.For<ILogger<RefreshTokenHandler>>());

    var result = await handler.Handle(new RefreshTokenCommand("old-refresh"), CancellationToken.None);

    result.IsSuccess.ShouldBeTrue();
    result.Value.AccessToken.ShouldBe("new-access");
    result.Value.RefreshToken.ShouldBe("new-refresh");
    user.RefreshToken.ShouldBe("new-refresh");
    await _auditLogService.Received(1).LogAsync(
      Arg.Is<AuditLogEntry>(e => e.Action == AuditActions.AuthTokenRefresh && e.IsSuccess),
      Arg.Any<CancellationToken>());
  }

  [Fact]
  public async Task Refresh_ReturnsUnauthorized_WhenRefreshTokenIsExpired()
  {
    var user = CreateUser();
    user.SetRefreshToken("expired-refresh", DateTimeOffset.UtcNow.AddMinutes(-5));
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<User>>(), Arg.Any<CancellationToken>())
      .Returns(user);

    var handler = new RefreshTokenHandler(
      _repository,
      _jwtTokenGenerator,
      _auditLogService,
      Substitute.For<ILogger<RefreshTokenHandler>>());

    var result = await handler.Handle(new RefreshTokenCommand("expired-refresh"), CancellationToken.None);

    result.Status.ShouldBe(ResultStatus.Unauthorized);
    await _auditLogService.Received(1).LogAsync(
      Arg.Is<AuditLogEntry>(e => e.Action == AuditActions.AuthTokenRefreshFailed && !e.IsSuccess),
      Arg.Any<CancellationToken>());
  }

  [Fact]
  public async Task Revoke_ClearsRefreshToken_AndLogsAudit_WhenUserExists()
  {
    var user = CreateUser();
    user.SetRefreshToken("active-refresh", DateTimeOffset.UtcNow.AddDays(1));
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<User>>(), Arg.Any<CancellationToken>())
      .Returns(user);

    var handler = new RevokeTokenHandler(
      _repository,
      _auditLogService,
      Substitute.For<ILogger<RevokeTokenHandler>>());

    var result = await handler.Handle(new RevokeTokenCommand(UserId.From(1)), CancellationToken.None);

    result.IsSuccess.ShouldBeTrue();
    user.RefreshToken.ShouldBeNull();
    user.RefreshTokenExpiryTime.ShouldBeNull();
    await _auditLogService.Received(1).LogAsync(
      Arg.Is<AuditLogEntry>(e => e.Action == AuditActions.AuthLogout && e.IsSuccess),
      Arg.Any<CancellationToken>());
  }

  [Fact]
  public async Task UpdateUserRole_ReturnsInvalid_WhenRoleIsUnknown()
  {
    var handler = new UpdateUserRoleHandler(
      _repository,
      _auditLogService,
      Substitute.For<ILogger<UpdateUserRoleHandler>>());

    var result = await handler.Handle(
      new UpdateUserRoleCommand(UserId.From(1), "SuperHacker"),
      CancellationToken.None);

    result.Status.ShouldBe(ResultStatus.Invalid);
  }

  [Fact]
  public async Task UpdateUserRole_UpdatesRole_AndLogsAudit_WhenValid()
  {
    var user = CreateUser(id: 7);
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<User>>(), Arg.Any<CancellationToken>())
      .Returns(user);

    var handler = new UpdateUserRoleHandler(
      _repository,
      _auditLogService,
      Substitute.For<ILogger<UpdateUserRoleHandler>>());

    var result = await handler.Handle(
      new UpdateUserRoleCommand(UserId.From(7), UserRole.Admin.Name),
      CancellationToken.None);

    result.IsSuccess.ShouldBeTrue();
    result.Value.Role.ShouldBe(UserRole.Admin.Name);
    user.Role.ShouldBe(UserRole.Admin);

    await _auditLogService.Received(1).LogAsync(
      Arg.Is<AuditLogEntry>(e => e.Action == AuditActions.UserRoleUpdated && e.IsSuccess && e.EntityId == "7"),
      Arg.Any<CancellationToken>());
  }

  [Fact]
  public void SensitiveCommands_RedactSecretsInToString()
  {
    new RegisterCommand("Alice", "alice@example.com", "SuperSecret123!")
      .ToString().ShouldNotContain("SuperSecret123!");

    new LoginCommand("alice@example.com", "SuperSecret123!")
      .ToString().ShouldNotContain("SuperSecret123!");

    new RefreshTokenCommand("raw-refresh-token-xyz")
      .ToString().ShouldNotContain("raw-refresh-token-xyz");
  }
}
