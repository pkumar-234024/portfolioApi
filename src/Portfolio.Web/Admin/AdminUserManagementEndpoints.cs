using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.Auth.Interfaces;
using Portfolio.UseCases.Users.Delete;
using Portfolio.UseCases.Users.UpdateStatus;
using Portfolio.Web.Auth;
using Portfolio.Web.Configurations;

namespace Portfolio.Web.Admin;

public sealed class UpdateUserStatusRequest
{
  public const string Route = "/admin/users/{UserId:int}/status";
  public static string BuildRoute(int userId) => $"/admin/users/{userId}/status";

  public int UserId { get; set; }
  public bool IsActive { get; set; }
}

public sealed class UpdateUserStatusValidator : Validator<UpdateUserStatusRequest>
{
  public UpdateUserStatusValidator()
  {
    RuleFor(x => x.UserId).GreaterThan(0);
  }
}

public sealed class UpdateUserStatus(IMediator mediator, ICurrentUserService currentUser)
  : Endpoint<UpdateUserStatusRequest, Results<Ok<UserResponse>, NotFound, ValidationProblem, UnauthorizedHttpResult>>
{
  public override void Configure()
  {
    Patch(UpdateUserStatusRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s =>
    {
      s.Summary = "Activate or deactivate a user account (Admin only)";
      s.Description = "Enables or disables a user account. Deactivating also revokes the user's refresh token.";
    });
  }

  public override async Task<Results<Ok<UserResponse>, NotFound, ValidationProblem, UnauthorizedHttpResult>>
    ExecuteAsync(UpdateUserStatusRequest request, CancellationToken ct)
  {
    if (currentUser.UserId is not { } adminId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(
      new UpdateUserStatusCommand(UserId.From(request.UserId), request.IsActive, adminId),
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
      _ => TypedResults.ValidationProblem(result.ValidationErrors
        .GroupBy(e => e.Identifier ?? string.Empty)
        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
    };
  }
}

public sealed class DeleteUserRequest
{
  public const string Route = "/admin/users/{UserId:int}";
  public static string BuildRoute(int userId) => $"/admin/users/{userId}";

  public int UserId { get; set; }
}

public sealed class DeleteUserValidator : Validator<DeleteUserRequest>
{
  public DeleteUserValidator()
  {
    RuleFor(x => x.UserId).GreaterThan(0);
  }
}

public sealed class DeleteUser(IMediator mediator, ICurrentUserService currentUser)
  : Endpoint<DeleteUserRequest, Results<NoContent, NotFound, ValidationProblem, UnauthorizedHttpResult>>
{
  public override void Configure()
  {
    Delete(DeleteUserRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s =>
    {
      s.Summary = "Delete a user account (Admin only)";
      s.Description = "Deletes the specified user, cascades their bio-data profiles, and removes uploaded photos.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ValidationProblem, UnauthorizedHttpResult>>
    ExecuteAsync(DeleteUserRequest request, CancellationToken ct)
  {
    if (currentUser.UserId is not { } adminId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(
      new DeleteUserCommand(UserId.From(request.UserId), adminId),
      ct);

    return result.Status switch
    {
      ResultStatus.Ok => TypedResults.NoContent(),
      ResultStatus.NotFound => TypedResults.NotFound(),
      _ => TypedResults.ValidationProblem(result.ValidationErrors
        .GroupBy(e => e.Identifier ?? string.Empty)
        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
    };
  }
}
