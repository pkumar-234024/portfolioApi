using System.ComponentModel.DataAnnotations;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.Users.UpdateRole;
using Portfolio.Web.Auth;
using Portfolio.Web.Configurations;

namespace Portfolio.Web.Admin;

public sealed class UpdateUserRole(IMediator mediator)
  : Endpoint<UpdateUserRoleRequest,
             Results<Ok<UserResponse>,
                     NotFound,
                     ValidationProblem,
                     ProblemHttpResult>>
{
  public override void Configure()
  {
    Put(UpdateUserRoleRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);

    Summary(s =>
    {
      s.Summary = "Update a user's role (Admin only)";
      s.Description = "Assigns a role (User or Admin) to an existing user and records an audit log entry.";
      s.Responses[200] = "User role updated successfully";
      s.Responses[400] = "Invalid role or user ID";
      s.Responses[401] = "Authentication required";
      s.Responses[403] = "Admin role required";
      s.Responses[404] = "User not found";
    });

    Tags("Admin");

    Description(builder => builder
      .Accepts<UpdateUserRoleRequest>("application/json")
      .Produces<UserResponse>(200, "application/json")
      .ProducesProblem(400)
      .ProducesProblem(401)
      .ProducesProblem(403)
      .ProducesProblem(404));
  }

  public override async Task<Results<Ok<UserResponse>, NotFound, ValidationProblem, ProblemHttpResult>>
    ExecuteAsync(UpdateUserRoleRequest request, CancellationToken cancellationToken)
  {
    var result = await mediator.Send(
      new UpdateUserRoleCommand(UserId.From(request.UserId), request.Role),
      cancellationToken);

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
      ResultStatus.Invalid => TypedResults.ValidationProblem(
        result.ValidationErrors
          .GroupBy(e => e.Identifier ?? string.Empty)
          .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),
      _ => TypedResults.Problem(
        title: "Failed to update role",
        detail: string.Join("; ", result.Errors),
        statusCode: StatusCodes.Status400BadRequest)
    };
  }
}

public sealed class UpdateUserRoleRequest
{
  public const string Route = "/admin/users/{UserId:int}/role";

  public static string BuildRoute(int userId) => $"/admin/users/{userId}/role";

  public int UserId { get; set; }

  [Required]
  public string Role { get; set; } = string.Empty;
}

public sealed class UpdateUserRoleValidator : Validator<UpdateUserRoleRequest>
{
  public UpdateUserRoleValidator()
  {
    RuleFor(x => x.UserId).GreaterThan(0);

    RuleFor(x => x.Role)
      .NotEmpty().WithMessage("Role is required.")
      .Must(role => UserRole.TryFromName(role.Trim(), ignoreCase: true, out _))
      .WithMessage($"Role must be one of: {string.Join(", ", UserRole.List.Select(r => r.Name))}.");
  }
}
