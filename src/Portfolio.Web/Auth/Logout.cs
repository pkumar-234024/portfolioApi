using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.Auth.Interfaces;
using Portfolio.UseCases.Auth.RevokeToken;

namespace Portfolio.Web.Auth;

public sealed class Logout(IMediator mediator, ICurrentUserService currentUserService)
  : EndpointWithoutRequest<Results<NoContent, UnauthorizedHttpResult, NotFound>>
{
  public const string Route = "/auth/logout";

  public override void Configure()
  {
    Post(Route);

    Summary(s =>
    {
      s.Summary = "Logout current user";
      s.Description = "Revokes the authenticated user's refresh token.";
      s.Responses[204] = "Logged out successfully";
      s.Responses[401] = "Authentication required";
      s.Responses[404] = "User not found";
    });

    Tags("Auth");

    Description(builder => builder
      .Produces(204)
      .ProducesProblem(401)
      .ProducesProblem(404));
  }

  public override async Task<Results<NoContent, UnauthorizedHttpResult, NotFound>>
    ExecuteAsync(CancellationToken cancellationToken)
  {
    if (currentUserService.UserId is not { } userId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(new RevokeTokenCommand(UserId.From(userId)), cancellationToken);
    return result.Status == ResultStatus.NotFound
      ? TypedResults.NotFound()
      : TypedResults.NoContent();
  }
}
