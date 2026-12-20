using Portfolio.Core.BioDataAggregate;
using Portfolio.UseCases.BioData;

namespace Portfolio.Web.BioData;

public sealed record BioDataEducationRequest(
  string? Degree,
  string? Institution,
  string? Year,
  string? Score);

public sealed class BioDataUpsertRequest
{
  public string? Gender { get; set; }
  public string? ThemeKey { get; set; }
  public string? PhotoUrl { get; set; }
  public string? SecondaryPhotoUrl { get; set; }
  public PersonalInfo? Personal { get; set; }
  public CareerInfo? Career { get; set; }
  public List<BioDataEducationRequest>? Education { get; set; }
  public FamilyInfo? Family { get; set; }
  public ContactInfo? Contact { get; set; }
  public string? PartnerPreferences { get; set; }

  public BioDataUpsertDto ToDto()
    => new(
      Gender,
      ThemeKey,
      PhotoUrl,
      SecondaryPhotoUrl,
      Personal,
      Career,
      Education?.Select(e => new EducationItemDto(
        e.Degree ?? string.Empty,
        e.Institution ?? string.Empty,
        e.Year ?? string.Empty,
        e.Score ?? string.Empty)).ToList(),
      Family,
      Contact,
      PartnerPreferences);
}

public sealed record SyncTempBioDataRequest(
  BioDataUpsertRequest? Male,
  BioDataUpsertRequest? Female,
  bool OverwriteExisting = false);

public sealed record ShareToggleRequest(bool IsPublic);

public sealed record ShareToggleResponse(bool IsPublic, string? ShareSlug);

public sealed record PhotoUploadResponse(string Slot, string Url);

public sealed record BioDataResponse(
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
  DateTimeOffset UpdatedAtUtc)
{
  public static BioDataResponse FromDto(BioDataResponseDto dto)
    => new(
      dto.Id,
      dto.Gender,
      dto.ThemeKey,
      dto.PhotoUrl,
      dto.SecondaryPhotoUrl,
      dto.Personal,
      dto.Career,
      dto.Education,
      dto.Family,
      dto.Contact,
      dto.PartnerPreferences,
      dto.IsPublic,
      dto.ShareSlug,
      dto.UpdatedAtUtc);
}
