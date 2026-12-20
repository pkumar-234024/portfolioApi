using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.Auth.Interfaces;
using Portfolio.UseCases.Users.AdminCrud;
using Portfolio.Web.Auth;
using Portfolio.Web.Configurations;

namespace Portfolio.Web.Admin;

public sealed class AdminGetUserByIdRequest
{
  public const string Route = "/admin/users/{UserId:int}";
  public static string BuildRoute(int userId) => $"/admin/users/{userId}";

  public int UserId { get; set; }
}

public sealed class AdminGetUserById(IMediator mediator)
  : Endpoint<AdminGetUserByIdRequest, Results<Ok<UserResponse>, NotFound>>
{
  public override void Configure()
  {
    Get(AdminGetUserByIdRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s => s.Summary = "Get a user by ID (Admin only)");
  }

  public override async Task<Results<Ok<UserResponse>, NotFound>>
    ExecuteAsync(AdminGetUserByIdRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new AdminGetUserByIdQuery(UserId.From(request.UserId)), ct);
    return result.Status == ResultStatus.Ok
      ? TypedResults.Ok(new UserResponse(
        result.Value.Id,
        result.Value.FullName,
        result.Value.Email,
        result.Value.Role,
        result.Value.IsActive,
        result.Value.CreatedAtUtc))
      : TypedResults.NotFound();
  }
}

public sealed class AdminCreateUserRequest
{
  public const string Route = "/admin/users";

  [Required]
  public string FullName { get; set; } = string.Empty;

  [Required]
  public string Email { get; set; } = string.Empty;

  [Required]
  public string Password { get; set; } = string.Empty;

  public string Role { get; set; } = UserRole.User.Name;

  public bool IsActive { get; set; } = true;
}

public sealed class AdminCreateUserValidator : Validator<AdminCreateUserRequest>
{
  public AdminCreateUserValidator()
  {
    RuleFor(x => x.FullName).NotEmpty().MinimumLength(2).MaximumLength(User.MaxFullNameLength);
    RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(User.MaxEmailLength);
    RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
    RuleFor(x => x.Role)
      .NotEmpty()
      .Must(role => UserRole.TryFromName(role.Trim(), ignoreCase: true, out _))
      .WithMessage($"Role must be one of: {string.Join(", ", UserRole.List.Select(r => r.Name))}.");
  }
}

public sealed class AdminCreateUser(IMediator mediator)
  : Endpoint<AdminCreateUserRequest, Results<Created<UserResponse>, ValidationProblem, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post(AdminCreateUserRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s => s.Summary = "Create a new user (Admin only)");
  }

  public override async Task<Results<Created<UserResponse>, ValidationProblem, ProblemHttpResult>>
    ExecuteAsync(AdminCreateUserRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new AdminCreateUserCommand(request.FullName, request.Email, request.Password, request.Role, request.IsActive),
      ct);

    return result.Status switch
    {
      ResultStatus.Ok => TypedResults.Created(
        AdminGetUserByIdRequest.BuildRoute(result.Value.Id),
        new UserResponse(
          result.Value.Id,
          result.Value.FullName,
          result.Value.Email,
          result.Value.Role,
          result.Value.IsActive,
          result.Value.CreatedAtUtc)),
      ResultStatus.Conflict => TypedResults.Problem(
        title: "Conflict",
        detail: string.Join("; ", result.Errors),
        statusCode: StatusCodes.Status409Conflict),
      ResultStatus.Invalid => TypedResults.ValidationProblem(
        result.ValidationErrors
          .GroupBy(e => e.Identifier ?? string.Empty)
          .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
      _ => TypedResults.Problem(
        title: "Create user failed",
        detail: string.Join("; ", result.Errors),
        statusCode: StatusCodes.Status400BadRequest)
    };
  }
}

public sealed class AdminUpdateUserRequest
{
  public const string Route = "/admin/users/{UserId:int}";
  public static string BuildRoute(int userId) => $"/admin/users/{userId}";

  public int UserId { get; set; }

  [Required]
  public string FullName { get; set; } = string.Empty;

  [Required]
  public string Email { get; set; } = string.Empty;

  [Required]
  public string Role { get; set; } = UserRole.User.Name;

  public bool IsActive { get; set; } = true;

  public string? NewPassword { get; set; }
}

public sealed class AdminUpdateUserValidator : Validator<AdminUpdateUserRequest>
{
  public AdminUpdateUserValidator()
  {
    RuleFor(x => x.UserId).GreaterThan(0);
    RuleFor(x => x.FullName).NotEmpty().MinimumLength(2).MaximumLength(User.MaxFullNameLength);
    RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(User.MaxEmailLength);
    RuleFor(x => x.Role)
      .NotEmpty()
      .Must(role => UserRole.TryFromName(role.Trim(), ignoreCase: true, out _))
      .WithMessage($"Role must be one of: {string.Join(", ", UserRole.List.Select(r => r.Name))}.");
    RuleFor(x => x.NewPassword)
      .MinimumLength(8)
      .MaximumLength(128)
      .When(x => !string.IsNullOrWhiteSpace(x.NewPassword));
  }
}

public sealed class AdminUpdateUser(IMediator mediator, ICurrentUserService currentUser)
  : Endpoint<AdminUpdateUserRequest, Results<Ok<UserResponse>, NotFound, ValidationProblem, ProblemHttpResult, UnauthorizedHttpResult>>
{
  public override void Configure()
  {
    Put(AdminUpdateUserRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s => s.Summary = "Update a user's details, role, status, or password (Admin only)");
  }

  public override async Task<Results<Ok<UserResponse>, NotFound, ValidationProblem, ProblemHttpResult, UnauthorizedHttpResult>>
    ExecuteAsync(AdminUpdateUserRequest request, CancellationToken ct)
  {
    if (currentUser.UserId is not { } adminId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(
      new AdminUpdateUserCommand(
        UserId.From(request.UserId),
        request.FullName,
        request.Email,
        request.Role,
        request.IsActive,
        request.NewPassword,
        adminId),
      ct);

    return result.Status switch
    {
      ResultStatus.Ok => TypedResults.Ok(new UserResponse(
        result.Value.Id,
        result.Value.FullName,
        result.Value.Email,
        result.Value.Role,
        result.Value.IsActive,
        result.Value.CreatedAtUtc)),
      ResultStatus.NotFound => TypedResults.NotFound(),
      ResultStatus.Conflict => TypedResults.Problem(
        title: "Conflict",
        detail: string.Join("; ", result.Errors),
        statusCode: StatusCodes.Status409Conflict),
      ResultStatus.Invalid => TypedResults.ValidationProblem(
        result.ValidationErrors
          .GroupBy(e => e.Identifier ?? string.Empty)
          .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
      _ => TypedResults.Problem(
        title: "Update user failed",
        detail: string.Join("; ", result.Errors),
        statusCode: StatusCodes.Status400BadRequest)
    };
  }
}
