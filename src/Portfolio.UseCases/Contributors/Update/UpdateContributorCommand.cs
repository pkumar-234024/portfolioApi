using Portfolio.Core.ContributorAggregate;

namespace Portfolio.UseCases.Contributors.Update;

public record UpdateContributorCommand(ContributorId ContributorId, ContributorName NewName) : ICommand<Result<ContributorDto>>;
