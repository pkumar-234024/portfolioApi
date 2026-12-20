using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Core.BioDataAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.BioData;
using Portfolio.UseCases.BioData.Admin;
using Portfolio.Web.BioData;
using Portfolio.Web.Configurations;
using Portfolio.Web.Services;

namespace Portfolio.Web.Admin;

public sealed class AdminCreateBioDataRequest
{
  public const string Route = "/admin/biodata";

  public int UserId { get; set; }
  public string Gender { get; set; } = string.Empty;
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

public sealed class AdminCreateBioDataValidator : Validator<AdminCreateBioDataRequest>
{
  public AdminCreateBioDataValidator()
  {
    RuleFor(x => x.UserId).GreaterThan(0);
    RuleFor(x => x.Gender)
      .NotEmpty()
      .Must(g => Core.BioDataAggregate.BioData.IsValidGender(g))
      .WithMessage("gender must be 'male' or 'female'.");
  }
}

public sealed class AdminCreateBioData(IMediator mediator)
  : Endpoint<AdminCreateBioDataRequest, Results<Created<AdminBioDataResponse>, NotFound, ValidationProblem, ProblemHttpResult>>
{
  public override void Configure()
  {
    Post(AdminCreateBioDataRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s => s.Summary = "Create a bio-data profile for any user (Admin only)");
  }

  public override async Task<Results<Created<AdminBioDataResponse>, NotFound, ValidationProblem, ProblemHttpResult>>
    ExecuteAsync(AdminCreateBioDataRequest request, CancellationToken ct)
  {
    var dto = new BioDataUpsertDto(
      request.Gender,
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

    var result = await mediator.Send(
      new AdminCreateBioDataCommand(UserId.From(request.UserId), request.Gender, dto),
      ct);

    return result.Status switch
    {
      ResultStatus.Ok => TypedResults.Created(
        AdminBioDataByIdRequest.BuildRoute(result.Value.Id),
        AdminBioDataResponse.FromDto(result.Value)),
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
        title: "Create bio-data failed",
        detail: string.Join("; ", result.Errors),
        statusCode: StatusCodes.Status400BadRequest)
    };
  }
}

public sealed class AdminUploadBioDataPhotoRequest
{
  public const string Route = "/admin/biodata/{BioDataId:int}/photos/{Slot}";
  public int BioDataId { get; set; }
  public string Slot { get; set; } = string.Empty;
  public IFormFile? File { get; set; }
}

public sealed class AdminUploadBioDataPhoto(IMediator mediator)
  : Endpoint<AdminUploadBioDataPhotoRequest, Results<Ok<PhotoUploadResponse>, NotFound, ValidationProblem>>
{
  public override void Configure()
  {
    Post(AdminUploadBioDataPhotoRequest.Route);
    AllowFileUploads();
    Options(builder => builder.WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(LocalBioDataPhotoService.MaxBytes + (1024 * 1024))));
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s => s.Summary = "Upload or replace a photo for any bio-data profile (Admin only)");
  }

  public override async Task<Results<Ok<PhotoUploadResponse>, NotFound, ValidationProblem>>
    ExecuteAsync(AdminUploadBioDataPhotoRequest request, CancellationToken ct)
  {
    if (request.File is null || request.File.Length == 0)
    {
      return TypedResults.ValidationProblem(new Dictionary<string, string[]>
      {
        ["File"] = ["An image file is required."]
      });
    }

    await using var stream = request.File.OpenReadStream();
    var result = await mediator.Send(
      new AdminUploadBioDataPhotoCommand(
        BioDataId.From(request.BioDataId),
        request.Slot,
        stream,
        request.File.FileName,
        request.File.ContentType,
        request.File.Length),
      ct);

    return result.Status switch
    {
      ResultStatus.Ok => TypedResults.Ok(new PhotoUploadResponse(result.Value.Slot, result.Value.Url)),
      ResultStatus.NotFound => TypedResults.NotFound(),
      _ => TypedResults.ValidationProblem(result.ValidationErrors
        .GroupBy(e => e.Identifier ?? string.Empty)
        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
    };
  }
}

public sealed class AdminDeleteBioDataPhotoRequest
{
  public const string Route = "/admin/biodata/{BioDataId:int}/photos/{Slot}";
  public int BioDataId { get; set; }
  public string Slot { get; set; } = string.Empty;
}

public sealed class AdminDeleteBioDataPhoto(IMediator mediator)
  : Endpoint<AdminDeleteBioDataPhotoRequest, Results<NoContent, NotFound, ValidationProblem>>
{
  public override void Configure()
  {
    Delete(AdminDeleteBioDataPhotoRequest.Route);
    Policies(AuthConfig.AdminOnlyPolicy);
    Tags("Admin");
    Summary(s => s.Summary = "Delete a photo from any bio-data profile (Admin only)");
  }

  public override async Task<Results<NoContent, NotFound, ValidationProblem>>
    ExecuteAsync(AdminDeleteBioDataPhotoRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new AdminDeleteBioDataPhotoCommand(BioDataId.From(request.BioDataId), request.Slot),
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
