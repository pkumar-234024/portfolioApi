using Portfolio.Core.ContributorAggregate;

namespace Portfolio.UseCases.Contributors;
public record ContributorDto(ContributorId Id, ContributorName Name, PhoneNumber PhoneNumber);
