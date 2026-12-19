using FluentValidation;
using Portfolio.UseCases.Users.List;
using Portfolio.Web.Auth;
using Portfolio.Web.Configurations;

namespace Portfolio.Web.Admin;

public sealed class ListUsers(IMediator mediator)
  : Endpoint<ListUsersRequest, UserListResponse>
{
  public const string Route = "/admin/users";

  public override void Configure()
  {
    Get(Route);
    Policies(AuthConfig.AdminOnlyPolicy);

    Summary(s =>
    {
      s.Summary = "List all users (Admin only)";
      s.Description = "Returns a paginated list of registered users. Requires the Admin role.";
      s.Responses[200] = "Users returned successfully";
      s.Responses[401] = "Authentication required";
      s.Responses[403] = "Admin role required";
    });

    Tags("Admin");

    Description(builder => builder
      .Produces<UserListResponse>(200, "application/json")
      .ProducesProblem(401)
      .ProducesProblem(403));
  }

  public override async Task HandleAsync(ListUsersRequest request, CancellationToken cancellationToken)
  {
    var result = await mediator.Send(new ListUsersQuery(request.Page, request.PerPage), cancellationToken);
    var paged = result.Value;

    var items = paged.Items
      .Select(u => new UserResponse(u.Id, u.FullName, u.Email, u.Role, u.IsActive, u.CreatedAtUtc))
      .ToList();

    await Send.OkAsync(
      new UserListResponse(items, paged.Page, paged.PerPage, paged.TotalCount, paged.TotalPages),
      cancellationToken);
  }
}

public sealed class ListUsersRequest
{
  [BindFrom("page")]
  public int Page { get; init; } = 1;

  [BindFrom("per_page")]
  public int PerPage { get; init; } = UseCases.Constants.DEFAULT_PAGE_SIZE;
}

public sealed record UserListResponse(
  IReadOnlyList<UserResponse> Items,
  int Page,
  int PerPage,
  int TotalCount,
  int TotalPages)
  : UseCases.PagedResult<UserResponse>(Items, Page, PerPage, TotalCount, TotalPages);

public sealed class ListUsersValidator : Validator<ListUsersRequest>
{
  public ListUsersValidator()
  {
    RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
    RuleFor(x => x.PerPage).InclusiveBetween(1, UseCases.Constants.MAX_PAGE_SIZE);
  }
}
