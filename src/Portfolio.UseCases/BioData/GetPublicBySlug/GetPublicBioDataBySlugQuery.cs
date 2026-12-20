using Portfolio.Core.BioDataAggregate.Specifications;

namespace Portfolio.UseCases.BioData.GetPublicBySlug;

public sealed record GetPublicBioDataBySlugQuery(string Slug) : IQuery<Result<BioDataResponseDto>>;

public sealed class GetPublicBioDataBySlugHandler(IReadRepository<Core.BioDataAggregate.BioData> repository)
  : IQueryHandler<GetPublicBioDataBySlugQuery, Result<BioDataResponseDto>>
{
  public async ValueTask<Result<BioDataResponseDto>> Handle(
    GetPublicBioDataBySlugQuery query,
    CancellationToken cancellationToken)
  {
    if (string.IsNullOrWhiteSpace(query.Slug))
    {
      return Result.NotFound();
    }

    var entity = await repository.FirstOrDefaultAsync(
      new PublicBioDataBySlugSpec(query.Slug),
      cancellationToken);

    return entity is null ? Result.NotFound() : BioDataMapper.ToDto(entity);
  }
}
