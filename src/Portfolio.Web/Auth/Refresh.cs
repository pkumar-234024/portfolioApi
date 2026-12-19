using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.UseCases.Auth.RefreshToken;
using Portfolio.Web.Extensions;

namespace Portfolio.Web.Auth;

public sealed class Refresh(IMediator mediator)
  : Endpoint<RefreshRequest,
             Results<Ok<AuthResponse>,
                     ProblemHttpResult>>
{
  public override void Configure()
  {
    Post(RefreshRequest.Route);
    AllowAnonymous();

    Summary(s =>
    {
      s.Summary = "Refresh JWT access token";
      s.Description = "Exchanges a valid refresh token for a new JWT access token and rotated refresh token.";
      s.Responses[200] = "Token refreshed successfully";
      s.Responses[400] = "Invalid request data";
      s.Responses[401] = "Invalid or expired refresh token";
    });

    Tags("Auth");

    Description(builder => builder
      .Accepts<RefreshRequest>("application/json")
      .Produces<AuthResponse>(200, "application/json")
      .ProducesProblem(400)
      .ProducesProblem(401));
  }

  public override async Task<Results<Ok<AuthResponse>, ProblemHttpResult>>
    ExecuteAsync(RefreshRequest request, CancellationToken cancellationToken)
  {
    var result = await mediator.Send(
      new RefreshTokenCommand(request.RefreshToken),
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

public sealed class RefreshRequest
{
  public const string Route = "/auth/refresh";

  [Required]
  public string RefreshToken { get; set; } = string.Empty;
}

public sealed class RefreshValidator : Validator<RefreshRequest>
{
  public RefreshValidator()
  {
    RuleFor(x => x.RefreshToken)
      .NotEmpty().WithMessage("Refresh token is required.");
  }
}
