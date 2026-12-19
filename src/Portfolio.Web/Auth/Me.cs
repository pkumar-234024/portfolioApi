using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.Auth.GetCurrentUser;
using Portfolio.UseCases.Auth.Interfaces;

namespace Portfolio.Web.Auth;

public sealed class Me(IMediator mediator, ICurrentUserService currentUserService)
  : EndpointWithoutRequest<Results<Ok<UserResponse>, UnauthorizedHttpResult, NotFound, ProblemHttpResult>>
{
  public const string Route = "/auth/me";

  public override void Configure()
  {
    Get(Route);

    Summary(s =>
    {
      s.Summary = "Get current authenticated user";
      s.Description = "Returns the profile details of the currently authenticated user.";
      s.Responses[200] = "User profile returned successfully";
      s.Responses[401] = "Authentication required";
      s.Responses[404] = "User not found";
    });

    Tags("Auth");

    Description(builder => builder
      .Produces<UserResponse>(200, "application/json")
      .ProducesProblem(401)
      .ProducesProblem(404));
  }

  public override async Task<Results<Ok<UserResponse>, UnauthorizedHttpResult, NotFound, ProblemHttpResult>>
    ExecuteAsync(CancellationToken cancellationToken)
  {
    if (currentUserService.UserId is not { } userId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(new GetCurrentUserQuery(UserId.From(userId)), cancellationToken);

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
      _ => TypedResults.Problem(
        title: "Failed to retrieve user",
        detail: string.Join("; ", result.Errors),
        statusCode: StatusCodes.Status400BadRequest)
    };
  }
}
