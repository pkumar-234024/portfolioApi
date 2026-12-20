using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Core.BioDataAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.BioData;
using Portfolio.UseCases.BioData.Admin;
using Portfolio.Web.BioData;
using Portfolio.Web.Configurations;

namespace Portfolio.Web.Admin;

public sealed record AdminBioDataResponse(
  int Id,
  int UserId,
  string Gender,
  string ThemeKey,
  string PhotoUrl,
  string SecondaryPhotoUrl,
  PersonalInfo Personal,
  CareerInfo Career,
  List<EducationItemDto> Education,
  FamilyInfo Family,
  ContactInfo Contact,
  string PartnerPreferences,
  bool IsPublic,
  string? ShareSlug,
  DateTimeOffset UpdatedAtUtc)
{
  public static AdminBioDataResponse FromDto(AdminBioDataDto dto)
    => new(
      dto.Id,
      dto.UserId,
      dto.Gender,
      dto.ThemeKey,
      dto.PhotoUrl,
      dto.SecondaryPhotoUrl,
      dto.Personal,
      dto.Career,
      dto.Education,
      dto.Family,
      dto.Contact,
      dto.PartnerPreferences,
      dto.IsPublic,
      dto.ShareSlug,
      dto.UpdatedAtUtc);
}

public sealed record AdminBioDataListResponse(
  IReadOnlyList<AdminBioDataResponse> Items,
  int Page,
  int PerPage,
  int TotalCount,
  int TotalPages)
  : UseCases.PagedResult<AdminBioDataResponse>(Items, Page, PerPage, TotalCount, TotalPages);

public sealed class AdminListBioDatasRequest
{
  [BindFrom("page")]
  public int Page { get; init; } = 1;

  [BindFrom("per_page")]
  public int PerPage { get; init; } = UseCases.Constants.DEFAULT_PAGE_SIZE;

  [BindFrom("gender")]
  public string? Gender { get; init; }

  [BindFrom("user_id")]
  public int? UserId { get; init; }

  [BindFrom("is_public")]
  public bool? IsPublic { get; init; }
}

public sealed class AdminListBioDatasValidator : Validator<AdminListBioDatasRequest>
{
  public AdminListBioDatasValidator()
  {
    RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
    RuleFor(x => x.PerPage).InclusiveBetween(1, UseCases.Constants.MAX_PAGE_SIZE);
    RuleFor(x => x.UserId).GreaterThan(0).When(x => x.UserId.HasValue);
    RuleFor(x => x.Gender)
      .Must(g => Core.BioDataAggregate.BioData.IsValidGender(g))
      .When(x => !string.IsNullOrWhiteSpace(x.Gender))
      .WithMessage("gender must be 'male' or 'female'.");
  }
}

public sealed class AdminListBioDatas(IMediator mediator)
  : Endpoint<AdminListBioDatasRequest, AdminBioDataListResponse>
{
  public const string Route = "/admin/biodata";

  public override void Configure()
  {
    Get(Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s =>
    {
      s.Summary = "List all users' bio-data profiles (Admin only)";
      s.Description = "Returns a paginated, filterable list of all bio-data profiles across all users.";
    });
  }

  public override async Task HandleAsync(AdminListBioDatasRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new AdminListBioDatasQuery(
        request.Page,
        request.PerPage,
        request.Gender,
        request.UserId.HasValue ? UserId.From(request.UserId.Value) : null,
        request.IsPublic),
      ct);

    var paged = result.Value;
    var items = paged.Items.Select(AdminBioDataResponse.FromDto).ToList();
    await Send.OkAsync(
      new AdminBioDataListResponse(items, paged.Page, paged.PerPage, paged.TotalCount, paged.TotalPages),
      ct);
  }
}

public sealed class AdminBioDataByIdRequest
{
  public const string Route = "/admin/biodata/{BioDataId:int}";
  public static string BuildRoute(int bioDataId) => $"/admin/biodata/{bioDataId}";

  public int BioDataId { get; set; }
}

public sealed class AdminGetBioDataById(IMediator mediator)
  : Endpoint<AdminBioDataByIdRequest, Results<Ok<AdminBioDataResponse>, NotFound>>
{
  public override void Configure()
  {
    Get(AdminBioDataByIdRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s =>
    {
      s.Summary = "Get any bio-data profile by ID (Admin only)";
    });
  }

  public override async Task<Results<Ok<AdminBioDataResponse>, NotFound>>
    ExecuteAsync(AdminBioDataByIdRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new AdminGetBioDataByIdQuery(BioDataId.From(request.BioDataId)), ct);
    return result.Status == ResultStatus.Ok
      ? TypedResults.Ok(AdminBioDataResponse.FromDto(result.Value))
      : TypedResults.NotFound();
  }
}

public sealed class AdminUpdateBioDataRequest
{
  public const string Route = "/admin/biodata/{BioDataId:int}";
  public int BioDataId { get; set; }
  public string? ThemeKey { get; set; }
  public string? PhotoUrl { get; set; }
  public string? SecondaryPhotoUrl { get; set; }
  public PersonalInfo? Personal { get; set; }
  public CareerInfo? Career { get; set; }
  public List<BioDataEducationRequest>? Education { get; set; }
  public FamilyInfo? Family { get; set; }
  public ContactInfo? Contact { get; set; }
  public string? PartnerPreferences { get; set; }
}

public sealed class AdminUpdateBioData(IMediator mediator)
  : Endpoint<AdminUpdateBioDataRequest, Results<Ok<AdminBioDataResponse>, NotFound>>
{
  public override void Configure()
  {
    Put(AdminUpdateBioDataRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s =>
    {
      s.Summary = "Update any user's bio-data profile (Admin only)";
    });
  }

  public override async Task<Results<Ok<AdminBioDataResponse>, NotFound>>
    ExecuteAsync(AdminUpdateBioDataRequest request, CancellationToken ct)
  {
    var dto = new BioDataUpsertDto(
      null,
      request.ThemeKey,
      request.PhotoUrl,
      request.SecondaryPhotoUrl,
      request.Personal,
      request.Career,
      request.Education?.Select(e => new EducationItemDto(
        e.Degree ?? string.Empty,
        e.Institution ?? string.Empty,
        e.Year ?? string.Empty,
        e.Score ?? string.Empty)).ToList(),
      request.Family,
      request.Contact,
      request.PartnerPreferences);

    var result = await mediator.Send(new AdminUpdateBioDataCommand(BioDataId.From(request.BioDataId), dto), ct);
    return result.Status == ResultStatus.Ok
      ? TypedResults.Ok(AdminBioDataResponse.FromDto(result.Value))
      : TypedResults.NotFound();
  }
}

public sealed class AdminToggleBioDataShareRequest
{
  public const string Route = "/admin/biodata/{BioDataId:int}/share";
  public int BioDataId { get; set; }
  public bool IsPublic { get; set; }
}

public sealed class AdminToggleBioDataShare(IMediator mediator)
  : Endpoint<AdminToggleBioDataShareRequest, Results<Ok<ShareToggleResponse>, NotFound>>
{
  public override void Configure()
  {
    Patch(AdminToggleBioDataShareRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s =>
    {
      s.Summary = "Toggle public visibility for any bio-data profile (Admin only)";
    });
  }

  public override async Task<Results<Ok<ShareToggleResponse>, NotFound>>
    ExecuteAsync(AdminToggleBioDataShareRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new AdminToggleBioDataShareCommand(BioDataId.From(request.BioDataId), request.IsPublic),
      ct);

    return result.Status == ResultStatus.Ok
      ? TypedResults.Ok(new ShareToggleResponse(result.Value.IsPublic, result.Value.ShareSlug))
      : TypedResults.NotFound();
  }
}

public sealed class AdminDeleteBioData(IMediator mediator)
  : Endpoint<AdminBioDataByIdRequest, Results<NoContent, NotFound>>
{
  public override void Configure()
  {
    Delete(AdminBioDataByIdRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s =>
    {
      s.Summary = "Delete any user's bio-data profile (Admin only)";
      s.Description = "Deletes the specified bio-data profile and removes any stored photos from www/images.";
    });
  }

  public override async Task<Results<NoContent, NotFound>>
    ExecuteAsync(AdminBioDataByIdRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new AdminDeleteBioDataCommand(BioDataId.From(request.BioDataId)), ct);
    return result.Status == ResultStatus.Ok
      ? TypedResults.NoContent()
      : TypedResults.NotFound();
  }
}
