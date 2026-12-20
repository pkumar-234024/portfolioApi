using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Portfolio.Core.BioDataAggregate;
using Portfolio.Web.Auth;
using Portfolio.Web.BioData;

namespace Portfolio.FunctionalTests.ApiEndpoints;

[Collection("Sequential")]
public class BioDataFlowTests(CustomWebApplicationFactory<Program> factory)
  : IClassFixture<CustomWebApplicationFactory<Program>>
{
  private readonly HttpClient _client = factory.CreateClient();

  private async Task<AuthResponse> RegisterUserAsync(string prefix, CancellationToken ct)
  {
    var response = await _client.PostAsJsonAsync(RegisterRequest.Route, new RegisterRequest
    {
      FullName = prefix,
      Email = $"{prefix}-{Guid.NewGuid():N}@example.com",
      Password = "StrongPassword123!"
    }, ct);

    response.StatusCode.ShouldBe(HttpStatusCode.Created);
    var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(ct);
    auth.ShouldNotBeNull();
    return auth;
  }

  private void UseToken(string? token)
  {
    _client.DefaultRequestHeaders.Authorization =
      token is null ? null : new AuthenticationHeaderValue("Bearer", token);
  }

  [Fact]
  public async Task Guest_CannotAccessProtectedBioDataEndpoints()
  {
    var ct = TestContext.Current.CancellationToken;
    UseToken(null);

    var response = await _client.GetAsync(GetAllBioDatas.Route, ct);
    response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }

  [Fact]
  public async Task FullBioDataFlow_IsolatesUsers_HandlesSyncPhotosAndPublicShare()
  {
    var ct = TestContext.Current.CancellationToken;
    var userA = await RegisterUserAsync("biodata-a", ct);
    var userB = await RegisterUserAsync("biodata-b", ct);

    // 1. User A upserts male profile with Base64 photo (must be ignored) & 2 education items
    UseToken(userA.AccessToken);
    var upsertResponse = await _client.PutAsJsonAsync("/api/biodata/male", new
    {
      gender = "male",
      themeKey = "heritage-crimson",
      photoUrl = "data:image/png;base64,iVBORw0KGgo=",
      personal = new PersonalInfo
      {
        FullName = "Praveen Kumar",
        Dob = "10th December 1999",
        Religion = "Hindu"
      },
      career = new CareerInfo
      {
        Designation = "SDE I",
        CurrentOrganization = "Momentum Pvt. Ltd.",
        CurrentLocation = "Noida"
      },
      education = new[]
      {
        new { degree = "B.Tech", institution = "Bundelkhand University", year = "2017-2021", score = "7.5" },
        new { degree = "Intermediate", institution = "ABC School", year = "2017", score = "85%" }
      },
      family = new FamilyInfo
      {
        FatherName = "VP Singh",
        Siblings = ["1 Elder Brother"]
      },
      contact = new ContactInfo
      {
        Email = "praveen@example.com"
      },
      partnerPreferences = "Understanding partner."
    }, ct);

    upsertResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var saved = await upsertResponse.Content.ReadFromJsonAsync<BioDataResponse>(ct);
    saved.ShouldNotBeNull();
    saved.Gender.ShouldBe("male");
    saved.ThemeKey.ShouldBe("heritage-crimson");
    saved.PhotoUrl.ShouldBe(string.Empty); // data: Base64 rejected
    saved.Education.Count.ShouldBe(2);
    saved.Family.Siblings.ShouldBe(["1 Elder Brother"]);

    // 2. Replace education list on re-upsert (no orphaned rows)
    var updateResponse = await _client.PutAsJsonAsync("/api/biodata/male", new
    {
      gender = "male",
      themeKey = "emerald-gold",
      personal = new PersonalInfo { FullName = "Praveen Kumar" },
      education = new[]
      {
        new { degree = "M.Tech", institution = "IIT Delhi", year = "2022-2024", score = "8.9" }
      }
    }, ct);
    updateResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var updated = await updateResponse.Content.ReadFromJsonAsync<BioDataResponse>(ct);
    updated.ShouldNotBeNull();
    updated.ThemeKey.ShouldBe("emerald-gold");
    updated.Education.Count.ShouldBe(1);
    updated.Education[0].Degree.ShouldBe("M.Tech");

    // 3. sync-temp preserves existing male when overwriteExisting=false, imports missing female
    var syncResponse = await _client.PostAsJsonAsync(SyncTempBioData.Route, new
    {
      male = new { themeKey = "royal-navy", personal = new PersonalInfo { FullName = "SHOULD NOT OVERWRITE" } },
      female = new { themeKey = "royal-navy", personal = new PersonalInfo { FullName = "Guest Bride Draft" } },
      overwriteExisting = false
    }, ct);
    syncResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var synced = await syncResponse.Content.ReadFromJsonAsync<List<BioDataResponse>>(ct);
    synced.ShouldNotBeNull();
    synced.Count.ShouldBe(2);
    synced.Single(b => b.Gender == "male").Personal.FullName.ShouldBe("Praveen Kumar");
    synced.Single(b => b.Gender == "female").Personal.FullName.ShouldBe("Guest Bride Draft");

    // 4. Upload invalid spoofed PNG -> 400 ValidationProblem
    using var badContent = new MultipartFormDataContent();
    var badBytes = new ByteArrayContent([0x01, 0x02, 0x03, 0x04]);
    badBytes.Headers.ContentType = new MediaTypeHeaderValue("image/png");
    badContent.Add(badBytes, "file", "fake.png");
    var badUpload = await _client.PostAsync("/api/biodata/male/photos/passport", badContent, ct);
    badUpload.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    // 5. Upload valid PNG signature -> 200 OK
    byte[] validPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
    using var pngContent = new MultipartFormDataContent();
    var pngBytes = new ByteArrayContent(validPng);
    pngBytes.Headers.ContentType = new MediaTypeHeaderValue("image/png");
    pngContent.Add(pngBytes, "file", "avatar.png");
    var uploadResponse = await _client.PostAsync("/api/biodata/male/photos/passport", pngContent, ct);
    uploadResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var uploaded = await uploadResponse.Content.ReadFromJsonAsync<PhotoUploadResponse>(ct);
    uploaded.ShouldNotBeNull();
    uploaded.Slot.ShouldBe("passport");
    uploaded.Url.ShouldStartWith($"/images/{userA.UserId}/");

    // Verify image is served statically from www/images (not DB)
    var staticFileResponse = await _client.GetAsync(uploaded.Url, ct);
    staticFileResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    staticFileResponse.Content.Headers.ContentType?.MediaType.ShouldBe("image/png");

    // 6. User B isolation: cannot see User A's bio-data (IDOR protection)
    UseToken(userB.AccessToken);
    var userBList = await _client.GetFromJsonAsync<List<BioDataResponse>>(GetAllBioDatas.Route, ct);
    userBList.ShouldNotBeNull();
    userBList.ShouldBeEmpty();
    var userBGet = await _client.GetAsync("/api/biodata/male", ct);
    userBGet.StatusCode.ShouldBe(HttpStatusCode.NotFound);

    // 7. User A enables public share -> anonymous user can read /api/public/share/{slug}
    UseToken(userA.AccessToken);
    var shareResponse = await _client.PatchAsJsonAsync("/api/biodata/male/share", new { isPublic = true }, ct);
    shareResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var share = await shareResponse.Content.ReadFromJsonAsync<ShareToggleResponse>(ct);
    share.ShouldNotBeNull();
    share.IsPublic.ShouldBeTrue();
    share.ShareSlug.ShouldNotBeNullOrWhiteSpace();

    UseToken(null);
    var publicResponse = await _client.GetAsync($"/api/public/share/{share.ShareSlug}", ct);
    publicResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var publicBioData = await publicResponse.Content.ReadFromJsonAsync<BioDataResponse>(ct);
    publicBioData.ShouldNotBeNull();
    publicBioData.Personal.FullName.ShouldBe("Praveen Kumar");

    // 8. Disabling share hides the public link (404)
    UseToken(userA.AccessToken);
    var unshareResponse = await _client.PatchAsJsonAsync("/api/biodata/male/share", new { isPublic = false }, ct);
    unshareResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    UseToken(null);
    var privateResponse = await _client.GetAsync($"/api/public/share/{share.ShareSlug}", ct);
    privateResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);

    // 9. Delete photo + verify static file removed from disk + delete bio-data cleanup
    UseToken(userA.AccessToken);
    var deletePhotoResponse = await _client.DeleteAsync("/api/biodata/male/photos/passport", ct);
    deletePhotoResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

    var deletedFileResponse = await _client.GetAsync(uploaded.Url, ct);
    deletedFileResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);

    var deleteMaleResponse = await _client.DeleteAsync("/api/biodata/male", ct);
    deleteMaleResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

    var deleteFemaleResponse = await _client.DeleteAsync("/api/biodata/female", ct);
    deleteFemaleResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);
  }
}
