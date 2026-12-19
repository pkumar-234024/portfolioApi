using Portfolio.Core.ContributorAggregate;

namespace Portfolio.UseCases.Contributors.GetById;

public record GetContributorByIdQuery(ContributorId ContributorId) : IQuery<Result<ContributorDto>>;
