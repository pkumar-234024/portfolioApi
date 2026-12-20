using Portfolio.Core.BioDataAggregate;

namespace Portfolio.UseCases.BioData;

public sealed record EducationItemDto(
  string Degree,
  string Institution,
  string Year,
  string Score);

public sealed record BioDataUpsertDto(
  string? Gender,
  string? ThemeKey,
  string? PhotoUrl,
  string? SecondaryPhotoUrl,
  PersonalInfo? Personal,
  CareerInfo? Career,
  List<EducationItemDto>? Education,
  FamilyInfo? Family,
  ContactInfo? Contact,
  string? PartnerPreferences);

public sealed record BioDataResponseDto(
  int Id,
  string Gender,
  string ThemeKey,
  string PhotoUrl,
  string SecondaryPhotoUrl,
  PersonalInfo Personal,
  CareerInfo Career,
  List<EducationItemDto> Education,
  FamilyInfo Family,
  ContactInfo Contact,
  string PartnerPreferences,
  bool IsPublic,
  string? ShareSlug,
  DateTimeOffset UpdatedAtUtc);

public sealed record BioDataShareDto(bool IsPublic, string? ShareSlug);

public sealed record BioDataPhotoResultDto(string Slot, string Url);

public interface IBioDataPhotoService
{
  Task<string> SaveImageAsync(
    Stream content,
    string fileName,
    string contentType,
    long length,
    int userId,
    string gender,
    string slot,
    CancellationToken cancellationToken = default);

  Task DeleteIfExistsAsync(string? photoUrl, CancellationToken cancellationToken = default);
}

internal static class BioDataMapper
{
  public static BioDataResponseDto ToDto(Core.BioDataAggregate.BioData entity)
    => new(
      entity.Id.Value,
      entity.Gender,
      entity.ThemeKey,
      entity.PhotoUrl,
      entity.SecondaryPhotoUrl,
      entity.Personal,
      entity.Career,
      entity.Education
        .OrderBy(e => e.SortOrder)
        .Select(e => new EducationItemDto(e.Degree, e.Institution, e.Year, e.Score))
        .ToList(),
      entity.Family,
      entity.Contact,
      entity.PartnerPreferences,
      entity.IsPublic,
      entity.ShareSlug,
      entity.UpdatedAtUtc);

  public static List<EducationItem> ToEducationEntities(List<EducationItemDto>? items)
    => (items ?? [])
      .Where(e => !string.IsNullOrWhiteSpace(e.Degree) || !string.IsNullOrWhiteSpace(e.Institution))
      .Select((e, index) => new EducationItem(index, e.Degree, e.Institution, e.Year, e.Score))
      .ToList();
}
