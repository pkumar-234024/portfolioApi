using Portfolio.Core.BioDataAggregate.Specifications;
using Portfolio.Core.UserAggregate;

namespace Portfolio.UseCases.BioData.GetByGender;

public sealed record GetBioDataByGenderQuery(UserId UserId, string Gender) : IQuery<Result<BioDataResponseDto>>;

public sealed class GetBioDataByGenderHandler(IReadRepository<Core.BioDataAggregate.BioData> repository)
  : IQueryHandler<GetBioDataByGenderQuery, Result<BioDataResponseDto>>
{
  public async ValueTask<Result<BioDataResponseDto>> Handle(
    GetBioDataByGenderQuery query,
    CancellationToken cancellationToken)
  {
    if (!Core.BioDataAggregate.BioData.IsValidGender(query.Gender))
    {
      return Result.Invalid(new ValidationError(nameof(query.Gender), "Gender must be 'male' or 'female'."));
    }

    var entity = await repository.FirstOrDefaultAsync(
      new BioDataByUserAndGenderSpec(query.UserId, query.Gender),
      cancellationToken);

    return entity is null ? Result.NotFound() : BioDataMapper.ToDto(entity);
  }
}
