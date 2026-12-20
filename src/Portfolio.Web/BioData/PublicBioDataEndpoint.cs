using Microsoft.AspNetCore.Http.HttpResults;
using Portfolio.UseCases.BioData.GetPublicBySlug;

namespace Portfolio.Web.BioData;

public sealed class GetPublicBioDataRequest
{
  public const string Route = "/api/public/share/{Slug}";
  public string Slug { get; set; } = string.Empty;
}

public sealed class GetPublicBioData(IMediator mediator)
  : Endpoint<GetPublicBioDataRequest, Results<Ok<BioDataResponse>, NotFound>>
{
  public override void Configure()
  {
    Get(GetPublicBioDataRequest.Route);
    AllowAnonymous();
    Tags("Public BioData");
    Summary(s =>
    {
      s.Summary = "View publicly shared bio-data";
      s.Description = "Returns a read-only bio-data profile when its owner has enabled public sharing.";
    });
  }

  public override async Task<Results<Ok<BioDataResponse>, NotFound>>
    ExecuteAsync(GetPublicBioDataRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(new GetPublicBioDataBySlugQuery(request.Slug), ct);
    return result.Status == ResultStatus.Ok
      ? TypedResults.Ok(BioDataResponse.FromDto(result.Value))
      : TypedResults.NotFound();
  }
}
