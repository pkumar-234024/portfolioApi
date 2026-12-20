using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.Core.UserAggregate;
using Portfolio.UseCases.Auth.Interfaces;
using Portfolio.UseCases.BioData.Delete;
using Portfolio.UseCases.BioData.GetAll;
using Portfolio.UseCases.BioData.GetByGender;
using Portfolio.UseCases.BioData.SyncTemp;
using Portfolio.UseCases.BioData.Upsert;

namespace Portfolio.Web.BioData;

public sealed class GetAllBioDatas(IMediator mediator, ICurrentUserService currentUser)
  : EndpointWithoutRequest<Results<Ok<List<BioDataResponse>>, UnauthorizedHttpResult>>
{
  public const string Route = "/api/biodata";

  public override void Configure()
  {
    Get(Route);
    Tags("BioData");
    Summary(s =>
    {
      s.Summary = "Get all bio-data profiles for the current user";
      s.Description = "Returns the authenticated user's saved Groom (male) and Bride (female) profiles.";
    });
  }

  public override async Task<Results<Ok<List<BioDataResponse>>, UnauthorizedHttpResult>>
    ExecuteAsync(CancellationToken ct)
  {
    if (currentUser.UserId is not { } userId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(new GetUserBioDatasQuery(UserId.From(userId)), ct);
    return TypedResults.Ok(result.Value.Select(BioDataResponse.FromDto).ToList());
  }
}

public sealed class GetBioDataByGenderRequest
{
  public const string Route = "/api/biodata/{Gender}";
  public string Gender { get; set; } = string.Empty;
}

public sealed class GetBioDataByGender(IMediator mediator, ICurrentUserService currentUser)
  : Endpoint<GetBioDataByGenderRequest, Results<Ok<BioDataResponse>, NotFound, ValidationProblem, UnauthorizedHttpResult>>
{
  public override void Configure()
  {
    Get(GetBioDataByGenderRequest.Route);
    Tags("BioData");
    Summary(s =>
    {
      s.Summary = "Get current user's bio-data profile by gender";
      s.Description = "Fetches the authenticated user's 'male' or 'female' bio-data profile.";
    });
  }

  public override async Task<Results<Ok<BioDataResponse>, NotFound, ValidationProblem, UnauthorizedHttpResult>>
    ExecuteAsync(GetBioDataByGenderRequest request, CancellationToken ct)
  {
    if (currentUser.UserId is not { } userId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(new GetBioDataByGenderQuery(UserId.From(userId), request.Gender), ct);
    return result.Status switch
    {
      ResultStatus.Ok => TypedResults.Ok(BioDataResponse.FromDto(result.Value)),
      ResultStatus.NotFound => TypedResults.NotFound(),
      _ => TypedResults.ValidationProblem(result.ValidationErrors
        .GroupBy(e => e.Identifier ?? string.Empty)
        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
    };
  }
}

public sealed class UpsertBioDataEndpointRequest
{
  public const string Route = "/api/biodata/{Gender}";
  public string Gender { get; set; } = string.Empty;
  public string? ThemeKey { get; set; }
  public string? PhotoUrl { get; set; }
  public string? SecondaryPhotoUrl { get; set; }
  public Core.BioDataAggregate.PersonalInfo? Personal { get; set; }
  public Core.BioDataAggregate.CareerInfo? Career { get; set; }
  public List<BioDataEducationRequest>? Education { get; set; }
  public Core.BioDataAggregate.FamilyInfo? Family { get; set; }
  public Core.BioDataAggregate.ContactInfo? Contact { get; set; }
  public string? PartnerPreferences { get; set; }

  public BioDataUpsertRequest ToUpsertRequest() => new()
  {
    Gender = Gender,
    ThemeKey = ThemeKey,
    PhotoUrl = PhotoUrl,
    SecondaryPhotoUrl = SecondaryPhotoUrl,
    Personal = Personal,
    Career = Career,
    Education = Education,
    Family = Family,
    Contact = Contact,
    PartnerPreferences = PartnerPreferences
  };
}

public sealed class UpsertBioData(IMediator mediator, ICurrentUserService currentUser)
  : Endpoint<UpsertBioDataEndpointRequest, Results<Ok<BioDataResponse>, ValidationProblem, UnauthorizedHttpResult>>
{
  public override void Configure()
  {
    Put(UpsertBioDataEndpointRequest.Route);
    Tags("BioData");
    Summary(s =>
    {
      s.Summary = "Create or update current user's bio-data profile";
      s.Description = "Upserts the authenticated user's 'male' or 'female' bio-data profile. Inline data: Base64 URLs are ignored.";
    });
  }

  public override async Task<Results<Ok<BioDataResponse>, ValidationProblem, UnauthorizedHttpResult>>
    ExecuteAsync(UpsertBioDataEndpointRequest request, CancellationToken ct)
  {
    if (currentUser.UserId is not { } userId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(
      new UpsertBioDataCommand(UserId.From(userId), request.Gender, request.ToUpsertRequest().ToDto()),
      ct);

    return result.Status switch
    {
      ResultStatus.Ok => TypedResults.Ok(BioDataResponse.FromDto(result.Value)),
      _ => TypedResults.ValidationProblem(result.ValidationErrors
        .GroupBy(e => e.Identifier ?? string.Empty)
        .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray()))
    };
  }
}

public sealed class SyncTempBioData(IMediator mediator, ICurrentUserService currentUser)
  : Endpoint<SyncTempBioDataRequest, Results<Ok<List<BioDataResponse>>, UnauthorizedHttpResult>>
{
  public const string Route = "/api/biodata/sync-temp";

  public override void Configure()
  {
    Post(Route);
    Tags("BioData");
    Summary(s =>
    {
      s.Summary = "Import guest localStorage bio-data drafts after login";
      s.Description = "Saves temporary male/female drafts under the authenticated user. Existing profiles are preserved unless overwriteExisting is true.";
    });
  }

  public override async Task<Results<Ok<List<BioDataResponse>>, UnauthorizedHttpResult>>
    ExecuteAsync(SyncTempBioDataRequest request, CancellationToken ct)
  {
    if (currentUser.UserId is not { } userId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(
      new SyncTempBioDataCommand(
        UserId.From(userId),
        request.Male?.ToDto(),
        request.Female?.ToDto(),
        request.OverwriteExisting),
      ct);

    return TypedResults.Ok(result.Value.Select(BioDataResponse.FromDto).ToList());
  }
}

public sealed class DeleteBioDataRequest
{
  public const string Route = "/api/biodata/{Gender}";
  public string Gender { get; set; } = string.Empty;
}

public sealed class DeleteBioData(IMediator mediator, ICurrentUserService currentUser)
  : Endpoint<DeleteBioDataRequest, Results<NoContent, NotFound, ValidationProblem, UnauthorizedHttpResult>>
{
  public override void Configure()
  {
    Delete(DeleteBioDataRequest.Route);
    Tags("BioData");
    Summary(s =>
    {
      s.Summary = "Delete current user's bio-data profile";
      s.Description = "Deletes the specified gender profile and removes any uploaded photos from storage.";
    });
  }

  public override async Task<Results<NoContent, NotFound, ValidationProblem, UnauthorizedHttpResult>>
    ExecuteAsync(DeleteBioDataRequest request, CancellationToken ct)
  {
    if (currentUser.UserId is not { } userId)
    {
      return TypedResults.Unauthorized();
    }

    var result = await mediator.Send(new DeleteBioDataCommand(UserId.From(userId), request.Gender), ct);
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
