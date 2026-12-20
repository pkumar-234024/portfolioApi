using Portfolio.Core.BioDataAggregate.Specifications;
using Portfolio.Core.UserAggregate;

namespace Portfolio.UseCases.BioData.GetAll;

public sealed record GetUserBioDatasQuery(UserId UserId) : IQuery<Result<List<BioDataResponseDto>>>;

public sealed class GetUserBioDatasHandler(IReadRepository<Core.BioDataAggregate.BioData> repository)
  : IQueryHandler<GetUserBioDatasQuery, Result<List<BioDataResponseDto>>>
{
  public async ValueTask<Result<List<BioDataResponseDto>>> Handle(
    GetUserBioDatasQuery query,
    CancellationToken cancellationToken)
  {
    var items = await repository.ListAsync(new BioDatasByUserSpec(query.UserId), cancellationToken);
    return items.Select(BioDataMapper.ToDto).ToList();
  }
}
