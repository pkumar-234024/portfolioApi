using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.Auth.Register;
using Portfolio.Web.Extensions;

namespace Portfolio.Web.Auth;

public sealed class Register(IMediator mediator)
  : Endpoint<RegisterRequest,
             Results<Created<AuthResponse>,
                     ValidationProblem,
                     ProblemHttpResult>>
{
  public override void Configure()
  {
    Post(RegisterRequest.Route);
    AllowAnonymous();

    Summary(s =>
    {
      s.Summary = "Register a new user";
      s.Description = "Creates a new user account and returns a JWT access token and refresh token.";
      s.Responses[201] = "User registered successfully";
      s.Responses[400] = "Invalid registration input";
      s.Responses[409] = "Email is already registered";
    });

    Tags("Auth");

    Description(builder => builder
      .Accepts<RegisterRequest>("application/json")
      .Produces<AuthResponse>(201, "application/json")
      .ProducesProblem(400)
      .ProducesProblem(409));
  }

  public override async Task<Results<Created<AuthResponse>, ValidationProblem, ProblemHttpResult>>
    ExecuteAsync(RegisterRequest request, CancellationToken cancellationToken)
  {
    var result = await mediator.Send(
      new RegisterCommand(request.FullName, request.Email, request.Password),
      cancellationToken);

    return result.ToAuthCreatedResult(
      "/auth/me",
      dto => new AuthResponse(
        dto.UserId,
        dto.FullName,
        dto.Email,
        dto.Role,
        dto.AccessToken,
        dto.RefreshToken,
        dto.AccessTokenExpiresAtUtc));
  }
}

public sealed class RegisterRequest
{
  public const string Route = "/auth/register";

  [Required]
  public string FullName { get; set; } = string.Empty;

  [Required]
  public string Email { get; set; } = string.Empty;

  [Required]
  public string Password { get; set; } = string.Empty;
}

public sealed class RegisterValidator : Validator<RegisterRequest>
{
  public RegisterValidator()
  {
    RuleFor(x => x.FullName)
      .NotEmpty().WithMessage("Full name is required.")
      .MinimumLength(2)
      .MaximumLength(User.MaxFullNameLength);

    RuleFor(x => x.Email)
      .NotEmpty().WithMessage("Email is required.")
      .EmailAddress().WithMessage("A valid email address is required.")
      .MaximumLength(User.MaxEmailLength);

    RuleFor(x => x.Password)
      .NotEmpty().WithMessage("Password is required.")
      .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
      .MaximumLength(128);
  }
}
