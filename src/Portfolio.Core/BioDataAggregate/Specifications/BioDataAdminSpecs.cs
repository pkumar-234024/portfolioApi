using Portfolio.Core.UserAggregate;

namespace Portfolio.Core.BioDataAggregate.Specifications;

public sealed class BioDataByIdWithEducationSpec : SingleResultSpecification<BioData>
{
  public BioDataByIdWithEducationSpec(BioDataId bioDataId)
  {
    Query
      .Where(b => b.Id == bioDataId)
      .Include(b => b.Education.OrderBy(e => e.SortOrder));
  }
}

public sealed class BioDatasAdminFilterSpec : Specification<BioData>
{
  public BioDatasAdminFilterSpec(
    int skip,
    int take,
    string? gender = null,
    UserId? userId = null,
    bool? isPublic = null)
  {
    if (!string.IsNullOrWhiteSpace(gender))
    {
      var normalizedGender = BioData.NormalizeGender(gender);
      Query.Where(b => b.Gender == normalizedGender);
    }

    if (userId.HasValue)
    {
      Query.Where(b => b.UserId == userId.Value);
    }

    if (isPublic.HasValue)
    {
      Query.Where(b => b.IsPublic == isPublic.Value);
    }

    Query
      .Include(b => b.Education.OrderBy(e => e.SortOrder))
      .OrderByDescending(b => b.UpdatedAtUtc)
      .Skip(skip)
      .Take(take);
  }
}

public sealed class BioDatasAdminCountSpec : Specification<BioData>
{
  public BioDatasAdminCountSpec(
    string? gender = null,
    UserId? userId = null,
    bool? isPublic = null)
  {
    if (!string.IsNullOrWhiteSpace(gender))
    {
      var normalizedGender = BioData.NormalizeGender(gender);
      Query.Where(b => b.Gender == normalizedGender);
    }

    if (userId.HasValue)
    {
      Query.Where(b => b.UserId == userId.Value);
    }

    if (isPublic.HasValue)
    {
      Query.Where(b => b.IsPublic == isPublic.Value);
    }
  }
}
