namespace Portfolio.Core.BioDataAggregate;

public class EducationItem : EntityBase<EducationItem, EducationItemId>
{
  public const int MaxDegreeLength = 150;
  public const int MaxInstitutionLength = 180;
  public const int MaxYearLength = 40;
  public const int MaxScoreLength = 60;

  public BioDataId BioDataId { get; private set; }
  public BioData BioData { get; private set; } = null!;
  public int SortOrder { get; private set; }
  public string Degree { get; private set; } = string.Empty;
  public string Institution { get; private set; } = string.Empty;
  public string Year { get; private set; } = string.Empty;
  public string Score { get; private set; } = string.Empty;

  // Required by EF Core
  private EducationItem() { }

  public EducationItem(int sortOrder, string degree, string institution, string year, string score)
  {
    SortOrder = sortOrder;
    Degree = Truncate(degree, MaxDegreeLength);
    Institution = Truncate(institution, MaxInstitutionLength);
    Year = Truncate(year, MaxYearLength);
    Score = Truncate(score, MaxScoreLength);
  }

  private static string Truncate(string? value, int maxLength)
  {
    if (string.IsNullOrWhiteSpace(value))
    {
      return string.Empty;
    }

    var trimmed = value.Trim();
    return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
  }
}
