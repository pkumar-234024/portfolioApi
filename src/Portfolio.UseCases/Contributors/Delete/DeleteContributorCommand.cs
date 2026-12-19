using Portfolio.Core.ContributorAggregate;

namespace Portfolio.UseCases.Contributors.Delete;

public record DeleteContributorCommand(ContributorId ContributorId) : ICommand<Result>;
