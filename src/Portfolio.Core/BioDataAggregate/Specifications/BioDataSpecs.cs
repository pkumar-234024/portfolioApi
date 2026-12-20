using Portfolio.Core.UserAggregate;

namespace Portfolio.Core.BioDataAggregate.Specifications;

public sealed class BioDatasByUserSpec : Specification<BioData>
{
  public BioDatasByUserSpec(UserId userId)
  {
    Query
      .Where(b => b.UserId == userId)
      .Include(b => b.Education.OrderBy(e => e.SortOrder))
      .OrderBy(b => b.Gender);
  }
}

public sealed class BioDataByUserAndGenderSpec : SingleResultSpecification<BioData>
{
  public BioDataByUserAndGenderSpec(UserId userId, string gender)
  {
    var normalizedGender = BioData.NormalizeGender(gender);
    Query
      .Where(b => b.UserId == userId && b.Gender == normalizedGender)
      .Include(b => b.Education.OrderBy(e => e.SortOrder));
  }
}

public sealed class PublicBioDataBySlugSpec : SingleResultSpecification<BioData>
{
  public PublicBioDataBySlugSpec(string slug)
  {
    var normalizedSlug = slug.Trim();
    Query
      .Where(b => b.ShareSlug == normalizedSlug && b.IsPublic)
      .Include(b => b.Education.OrderBy(e => e.SortOrder));
  }
}
