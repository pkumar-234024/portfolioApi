using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.Auth.Login;
using Portfolio.Web.Extensions;

namespace Portfolio.Web.Auth;

public sealed class Login(IMediator mediator)
  : Endpoint<LoginRequest,
             Results<Ok<AuthResponse>,
                     ProblemHttpResult>>
{
  public override void Configure()
  {
    Post(LoginRequest.Route);
    AllowAnonymous();

    Summary(s =>
    {
      s.Summary = "Authenticate a user";
      s.Description = "Validates user credentials and returns a JWT access token and refresh token.";
      s.Responses[200] = "Authenticated successfully";
      s.Responses[400] = "Invalid request data";
      s.Responses[401] = "Invalid email or password";
    });

    Tags("Auth");

    Description(builder => builder
      .Accepts<LoginRequest>("application/json")
      .Produces<AuthResponse>(200, "application/json")
      .ProducesProblem(400)
      .ProducesProblem(401));
  }

  public override async Task<Results<Ok<AuthResponse>, ProblemHttpResult>>
    ExecuteAsync(LoginRequest request, CancellationToken cancellationToken)
  {
    var result = await mediator.Send(
      new LoginCommand(request.Email, request.Password),
      cancellationToken);

    return result.ToAuthOkResult(dto => new AuthResponse(
      dto.UserId,
      dto.FullName,
      dto.Email,
      dto.Role,
      dto.AccessToken,
      dto.RefreshToken,
      dto.AccessTokenExpiresAtUtc));
  }
}

public sealed class LoginRequest
{
  public const string Route = "/auth/login";

  [Required]
  public string Email { get; set; } = string.Empty;

  [Required]
  public string Password { get; set; } = string.Empty;
}

public sealed class LoginValidator : Validator<LoginRequest>
{
  public LoginValidator()
  {
    RuleFor(x => x.Email)
      .NotEmpty().WithMessage("Email is required.")
      .EmailAddress().WithMessage("A valid email address is required.")
      .MaximumLength(User.MaxEmailLength);

    RuleFor(x => x.Password)
      .NotEmpty().WithMessage("Password is required.");
  }
}
