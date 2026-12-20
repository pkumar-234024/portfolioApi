using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.Auth.Interfaces;
using Portfolio.UseCases.BioData.Photos;
using Portfolio.UseCases.BioData.Share;
using Portfolio.Web.Services;

namespace Portfolio.Web.BioData;

public sealed class ToggleBioDataShareEndpointRequest
{
  public const string Route = "/api/biodata/{Gender}/share";
  public string Gender { get; set; } = string.Empty;
  public bool IsPublic { get; set; }
}

public sealed class ToggleBioDataShare(IMediator mediator, ICurrentUserService currentUser)
  : Endpoint<ToggleBioDataShareEndpointRequest, Results<Ok<ShareToggleResponse>, NotFound, ValidationProblem, UnauthorizedHttpResult>>
{
  public override void Configure()
  {
    Patch(ToggleBioDataShareEndpointRequest.Route);
    Tags("BioData");
    Summary(s =>
    {
      s.Summary = "Toggle public share link visibility";
      s.Description = "Enables or disables public read-only sharing and generates a unique share slug when enabled.";
    });
  }

  public override async Task<Results<Ok<ShareToggleResponse>, NotFound, ValidationProblem, UnauthorizedHttpResult>>
    ExecuteAsync(ToggleBioDataShareEndpointRequest request, CancellationToken ct)
  {
    if (currentUser.UserId is not { } userId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(
      new ToggleBioDataShareCommand(UserId.From(userId), request.Gender, request.IsPublic),
      ct);

    return result.Status switch
    {
      ResultStatus.Ok => TypedResults.Ok(new ShareToggleResponse(result.Value.IsPublic, result.Value.ShareSlug)),
      ResultStatus.NotFound => TypedResults.NotFound(),
      _ => TypedResults.ValidationProblem(result.ValidationErrors
        .GroupBy(e => e.Identifier ?? string.Empty)
        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
    };
  }
}

public sealed class UploadBioDataPhotoRequest
{
  public const string Route = "/api/biodata/{Gender}/photos/{Slot}";
  public string Gender { get; set; } = string.Empty;
  public string Slot { get; set; } = string.Empty;
  public IFormFile? File { get; set; }
}

public sealed class UploadBioDataPhoto(IMediator mediator, ICurrentUserService currentUser)
  : Endpoint<UploadBioDataPhotoRequest, Results<Ok<PhotoUploadResponse>, ValidationProblem, UnauthorizedHttpResult>>
{
  public override void Configure()
  {
    Post(UploadBioDataPhotoRequest.Route);
    AllowFileUploads();
    Options(builder => builder.WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(LocalBioDataPhotoService.MaxBytes + (1024 * 1024))));
    Tags("BioData");
    Summary(s =>
    {
      s.Summary = "Upload bio-data photo";
      s.Description = "Uploads a JPG, PNG, or WEBP image (max 5 MB) to the 'passport' or 'full-length' slot.";
    });
  }

  public override async Task<Results<Ok<PhotoUploadResponse>, ValidationProblem, UnauthorizedHttpResult>>
    ExecuteAsync(UploadBioDataPhotoRequest request, CancellationToken ct)
  {
    if (currentUser.UserId is not { } userId)
    {
      return TypedResults.Unauthorized();
    }

    if (request.File is null || request.File.Length == 0)
    {
      return TypedResults.ValidationProblem(new Dictionary<string, string[]>
      {
        ["File"] = ["An image file is required."]
      });
    }

    await using var stream = request.File.OpenReadStream();
    var result = await mediator.Send(
      new UploadBioDataPhotoCommand(
        UserId.From(userId),
        request.Gender,
        request.Slot,
        stream,
        request.File.FileName,
        request.File.ContentType,
        request.File.Length),
      ct);

    return result.Status switch
    {
      ResultStatus.Ok => TypedResults.Ok(new PhotoUploadResponse(result.Value.Slot, result.Value.Url)),
      _ => TypedResults.ValidationProblem(result.ValidationErrors
        .GroupBy(e => e.Identifier ?? string.Empty)
        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
    };
  }
}

public sealed class DeleteBioDataPhotoRequest
{
  public const string Route = "/api/biodata/{Gender}/photos/{Slot}";
  public string Gender { get; set; } = string.Empty;
  public string Slot { get; set; } = string.Empty;
}

public sealed class DeleteBioDataPhoto(IMediator mediator, ICurrentUserService currentUser)
  : Endpoint<DeleteBioDataPhotoRequest, Results<NoContent, NotFound, ValidationProblem, UnauthorizedHttpResult>>
{
  public override void Configure()
  {
    Delete(DeleteBioDataPhotoRequest.Route);
    Tags("BioData");
    Summary(s =>
    {
      s.Summary = "Delete bio-data photo";
      s.Description = "Removes the stored photo file and clears its URL for the specified slot.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ValidationProblem, UnauthorizedHttpResult>>
    ExecuteAsync(DeleteBioDataPhotoRequest request, CancellationToken ct)
  {
    if (currentUser.UserId is not { } userId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(
      new DeleteBioDataPhotoCommand(UserId.From(userId), request.Gender, request.Slot),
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
