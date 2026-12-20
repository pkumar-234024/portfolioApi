using Portfolio.Core.BioDataAggregate;
using Portfolio.Core.UserAggregate;

namespace Portfolio.UnitTests.Core.BioDataAggregate;

public class BioDataTests
{
  [Fact]
  public void UpdateProfile_IgnoresBase64DataUri_AndNormalizesTheme()
  {
    var bioData = new BioData(UserId.From(1), "male");

    bioData.UpdateProfile(
      themeKey: "unknown-theme",
      photoUrl: "data:image/png;base64,iVBORw0KGgo=",
      secondaryPhotoUrl: "/images/1/male_full-length_abc.jpg",
      personal: new PersonalInfo { FullName = "Alice" },
      career: new CareerInfo(),
      family: new FamilyInfo { Siblings = ["1 Brother"] },
      contact: new ContactInfo(),
      partnerPreferences: "Kind",
      educationItems: [new EducationItem(0, "B.Tech", "BU", "2021", "7.5")]);

    bioData.ThemeKey.ShouldBe(BioData.ThemeRoyalNavy);
    bioData.PhotoUrl.ShouldBe(string.Empty);
    bioData.SecondaryPhotoUrl.ShouldBe("/images/1/male_full-length_abc.jpg");
    bioData.Education.Count.ShouldBe(1);
    bioData.Family.Siblings.ShouldBe(["1 Brother"]);
  }

  [Fact]
  public void SetShareVisibility_GeneratesSlugWhenEnabled_AndKeepsSlugWhenDisabled()
  {
    var bioData = new BioData(UserId.From(1), "female");
    bioData.IsPublic.ShouldBeFalse();
    bioData.ShareSlug.ShouldBeNull();

    bioData.SetShareVisibility(true);
    bioData.IsPublic.ShouldBeTrue();
    bioData.ShareSlug.ShouldNotBeNullOrWhiteSpace();
    bioData.ShareSlug!.ShouldStartWith("female-");

    var generatedSlug = bioData.ShareSlug;
    bioData.SetShareVisibility(false);
    bioData.IsPublic.ShouldBeFalse();
    bioData.ShareSlug.ShouldBe(generatedSlug);
  }

  [Fact]
  public void SetAndClearPhoto_ReturnsPreviousUrl()
  {
    var bioData = new BioData(UserId.From(1), "male");

    var initial = bioData.SetPhoto("passport", "/images/1/first.jpg");
    initial.ShouldBe(string.Empty);
    bioData.PhotoUrl.ShouldBe("/images/1/first.jpg");

    var previous = bioData.SetPhoto("passport", "/images/1/second.jpg");
    previous.ShouldBe("/images/1/first.jpg");
    bioData.PhotoUrl.ShouldBe("/images/1/second.jpg");

    var cleared = bioData.ClearPhoto("passport");
    cleared.ShouldBe("/images/1/second.jpg");
    bioData.PhotoUrl.ShouldBe(string.Empty);
  }

  [Fact]
  public void Constructor_ThrowsForInvalidGender()
  {
    Should.Throw<ArgumentException>(() => new BioData(UserId.From(1), "other"));
  }
}
