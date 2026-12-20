using Portfolio.Core.UserAggregate;

namespace Portfolio.Core.BioDataAggregate;

public class BioData : EntityBase<BioData, BioDataId>, IAggregateRoot
{
  public const string GenderMale = "male";
  public const string GenderFemale = "female";

  public const string ThemeRoyalNavy = "royal-navy";
  public const string ThemeHeritageCrimson = "heritage-crimson";
  public const string ThemeEmeraldGold = "emerald-gold";

  public const string PhotoSlotPassport = "passport";
  public const string PhotoSlotFullLength = "full-length";

  public const int MaxGenderLength = 10;
  public const int MaxThemeKeyLength = 30;
  public const int MaxPhotoUrlLength = 500;
  public const int MaxPartnerPreferencesLength = 1500;
  public const int MaxShareSlugLength = 64;

  public UserId UserId { get; private set; }
  public string Gender { get; private set; } = GenderMale;
  public string ThemeKey { get; private set; } = ThemeRoyalNavy;
  public string PhotoUrl { get; private set; } = string.Empty;
  public string SecondaryPhotoUrl { get; private set; } = string.Empty;

  public PersonalInfo Personal { get; private set; } = new();
  public CareerInfo Career { get; private set; } = new();
  public FamilyInfo Family { get; private set; } = new();
  public ContactInfo Contact { get; private set; } = new();

  public string PartnerPreferences { get; private set; } = string.Empty;
  public bool IsPublic { get; private set; }
  public string? ShareSlug { get; private set; }

  public DateTimeOffset CreatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;
  public DateTimeOffset UpdatedAtUtc { get; private set; } = DateTimeOffset.UtcNow;

  private readonly List<EducationItem> _education = [];
  public IReadOnlyCollection<EducationItem> Education => _education.AsReadOnly();

  // Required by EF Core
  private BioData() { }

  public BioData(UserId userId, string gender)
  {
    UserId = userId;
    Gender = NormalizeGender(gender);
    if (!IsValidGender(Gender))
    {
      throw new ArgumentException("Gender must be 'male' or 'female'.", nameof(gender));
    }

    var now = DateTimeOffset.UtcNow;
    CreatedAtUtc = now;
    UpdatedAtUtc = now;
  }

  public static string NormalizeGender(string? gender)
    => (gender ?? string.Empty).Trim().ToLowerInvariant();

  public static bool IsValidGender(string? gender)
    => NormalizeGender(gender) is GenderMale or GenderFemale;

  public static string NormalizePhotoSlot(string? slot)
    => (slot ?? string.Empty).Trim().ToLowerInvariant();

  public static bool IsValidPhotoSlot(string? slot)
    => NormalizePhotoSlot(slot) is PhotoSlotPassport or PhotoSlotFullLength;

  public static string NormalizeThemeKey(string? themeKey)
    => themeKey?.Trim().ToLowerInvariant() switch
    {
      ThemeHeritageCrimson => ThemeHeritageCrimson,
      ThemeEmeraldGold => ThemeEmeraldGold,
      _ => ThemeRoyalNavy
    };

  public void UpdateProfile(
    string? themeKey,
    string? photoUrl,
    string? secondaryPhotoUrl,
    PersonalInfo? personal,
    CareerInfo? career,
    FamilyInfo? family,
    ContactInfo? contact,
    string? partnerPreferences,
    IEnumerable<EducationItem> educationItems)
  {
    ThemeKey = NormalizeThemeKey(themeKey);

    // Reject inline Base64 data URIs; photos must be uploaded via the dedicated photos endpoint.
    if (!string.IsNullOrWhiteSpace(photoUrl) &&
        !photoUrl.TrimStart().StartsWith("data:", StringComparison.OrdinalIgnoreCase))
    {
      PhotoUrl = Truncate(photoUrl.Trim(), MaxPhotoUrlLength);
    }

    if (!string.IsNullOrWhiteSpace(secondaryPhotoUrl) &&
        !secondaryPhotoUrl.TrimStart().StartsWith("data:", StringComparison.OrdinalIgnoreCase))
    {
      SecondaryPhotoUrl = Truncate(secondaryPhotoUrl.Trim(), MaxPhotoUrlLength);
    }

    Personal = personal ?? new PersonalInfo();
    Career = career ?? new CareerInfo();
    Family = family ?? new FamilyInfo();
    Contact = contact ?? new ContactInfo();
    PartnerPreferences = Truncate(partnerPreferences ?? string.Empty, MaxPartnerPreferencesLength);

    _education.Clear();
    _education.AddRange(educationItems);

    UpdatedAtUtc = DateTimeOffset.UtcNow;
  }

  public string SetPhoto(string slot, string url)
  {
    var normalizedSlot = NormalizePhotoSlot(slot);
    if (!IsValidPhotoSlot(normalizedSlot))
    {
      throw new ArgumentException("Photo slot must be 'passport' or 'full-length'.", nameof(slot));
    }

    var safeUrl = Truncate(Guard.Against.NullOrWhiteSpace(url).Trim(), MaxPhotoUrlLength);
    string previousUrl;

    if (normalizedSlot == PhotoSlotPassport)
    {
      previousUrl = PhotoUrl;
      PhotoUrl = safeUrl;
    }
    else
    {
      previousUrl = SecondaryPhotoUrl;
      SecondaryPhotoUrl = safeUrl;
    }

    UpdatedAtUtc = DateTimeOffset.UtcNow;
    return previousUrl;
  }

  public string ClearPhoto(string slot)
  {
    var normalizedSlot = NormalizePhotoSlot(slot);
    if (!IsValidPhotoSlot(normalizedSlot))
    {
      throw new ArgumentException("Photo slot must be 'passport' or 'full-length'.", nameof(slot));
    }

    string previousUrl;
    if (normalizedSlot == PhotoSlotPassport)
    {
      previousUrl = PhotoUrl;
      PhotoUrl = string.Empty;
    }
    else
    {
      previousUrl = SecondaryPhotoUrl;
      SecondaryPhotoUrl = string.Empty;
    }

    UpdatedAtUtc = DateTimeOffset.UtcNow;
    return previousUrl;
  }

  public void SetShareVisibility(bool isPublic)
  {
    IsPublic = isPublic;
    if (isPublic && string.IsNullOrWhiteSpace(ShareSlug))
    {
      ShareSlug = $"{Gender}-{Guid.NewGuid():N}"[..Math.Min(Gender.Length + 1 + 10, MaxShareSlugLength)];
    }

    UpdatedAtUtc = DateTimeOffset.UtcNow;
  }

  private static string Truncate(string value, int maxLength)
    => value.Length <= maxLength ? value : value[..maxLength];
}
