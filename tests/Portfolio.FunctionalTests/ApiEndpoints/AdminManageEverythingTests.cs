using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.BioDataAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.Infrastructure.Data;
using Portfolio.UseCases.Auth.Interfaces;
using Portfolio.Web.Admin;
using Portfolio.Web.Auth;
using Portfolio.Web.BioData;

namespace Portfolio.FunctionalTests.ApiEndpoints;

[Collection("Sequential")]
public class AdminManageEverythingTests(CustomWebApplicationFactory<Program> factory)
  : IClassFixture<CustomWebApplicationFactory<Program>>
{
  private readonly HttpClient _client = factory.CreateClient();

  private async Task<AuthResponse> SeedAndLoginAdminAsync(CancellationToken ct)
  {
    var email = $"super-admin-{Guid.NewGuid():N}@example.com";
    const string password = "StrongPassword123!";

    using (var scope = factory.Services.CreateScope())
    {
      var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
      var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
      db.Users.Add(new User("Super Admin", email, hasher.Hash(password), UserRole.Admin));
      await db.SaveChangesAsync(ct);
    }

    var loginResponse = await _client.PostAsJsonAsync(LoginRequest.Route, new LoginRequest
    {
      Email = email,
      Password = password
    }, ct);
    loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var auth = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>(ct);
    auth.ShouldNotBeNull();
    return auth;
  }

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

  private void UseToken(string token)
    => _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

  [Fact]
  public async Task Admin_CanManageUsersBioDatasAndAuditLogs_WhileUsersGetForbidden()
  {
    var ct = TestContext.Current.CancellationToken;
    var admin = await SeedAndLoginAdminAsync(ct);
    var targetUser = await RegisterUserAsync("managed-user", ct);

    // 1. Target user creates a bio-data profile
    UseToken(targetUser.AccessToken);
    var createBio = await _client.PutAsJsonAsync("/api/biodata/male", new
    {
      gender = "male",
      themeKey = "royal-navy",
      personal = new PersonalInfo { FullName = "Original Name" }
    }, ct);
    createBio.StatusCode.ShouldBe(HttpStatusCode.OK);
    var createdBio = await createBio.Content.ReadFromJsonAsync<BioDataResponse>(ct);
    createdBio.ShouldNotBeNull();

    // 2. Regular user is blocked (403) from all new admin management endpoints
    (await _client.GetAsync(AdminListBioDatas.Route, ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await _client.PatchAsJsonAsync(UpdateUserStatusRequest.BuildRoute(targetUser.UserId), new { isActive = false }, ct))
      .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await _client.DeleteAsync(DeleteUserRequest.BuildRoute(targetUser.UserId), ct))
      .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    (await _client.DeleteAsync($"{PurgeAuditLogsRequest.Route}?older_than_days=30", ct))
      .StatusCode.ShouldBe(HttpStatusCode.Forbidden);

    // 3. Admin cannot deactivate or delete themselves (400)
    UseToken(admin.AccessToken);
    (await _client.PatchAsJsonAsync(UpdateUserStatusRequest.BuildRoute(admin.UserId), new { isActive = false }, ct))
      .StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    (await _client.DeleteAsync(DeleteUserRequest.BuildRoute(admin.UserId), ct))
      .StatusCode.ShouldBe(HttpStatusCode.BadRequest);

    // 4. Admin can list, read, update, and toggle share on target user's bio-data
    var adminList = await _client.GetFromJsonAsync<AdminBioDataListResponse>(
      $"{AdminListBioDatas.Route}?user_id={targetUser.UserId}", ct);
    adminList.ShouldNotBeNull();
    adminList.Items.Count.ShouldBe(1);
    adminList.Items[0].UserId.ShouldBe(targetUser.UserId);

    var adminGet = await _client.GetAsync(AdminBioDataByIdRequest.BuildRoute(createdBio.Id), ct);
    adminGet.StatusCode.ShouldBe(HttpStatusCode.OK);

    var adminUpdate = await _client.PutAsJsonAsync(AdminBioDataByIdRequest.BuildRoute(createdBio.Id), new
    {
      themeKey = "emerald-gold",
      personal = new PersonalInfo { FullName = "Updated By Admin" }
    }, ct);
    adminUpdate.StatusCode.ShouldBe(HttpStatusCode.OK);
    var updatedBio = await adminUpdate.Content.ReadFromJsonAsync<AdminBioDataResponse>(ct);
    updatedBio.ShouldNotBeNull();
    updatedBio.Personal.FullName.ShouldBe("Updated By Admin");
    updatedBio.ThemeKey.ShouldBe("emerald-gold");

    var adminShare = await _client.PatchAsJsonAsync(
      $"{AdminBioDataByIdRequest.BuildRoute(createdBio.Id)}/share",
      new { isPublic = true }, ct);
    adminShare.StatusCode.ShouldBe(HttpStatusCode.OK);

    // 5. Admin deactivates user -> user cannot login or refresh anymore
    var deactivate = await _client.PatchAsJsonAsync(
      UpdateUserStatusRequest.BuildRoute(targetUser.UserId),
      new { isActive = false }, ct);
    deactivate.StatusCode.ShouldBe(HttpStatusCode.OK);
    var deactivatedUser = await deactivate.Content.ReadFromJsonAsync<UserResponse>(ct);
    deactivatedUser.ShouldNotBeNull();
    deactivatedUser.IsActive.ShouldBeFalse();

    var blockedLogin = await _client.PostAsJsonAsync(LoginRequest.Route, new LoginRequest
    {
      Email = targetUser.Email,
      Password = "StrongPassword123!"
    }, ct);
    blockedLogin.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

    var blockedRefresh = await _client.PostAsJsonAsync(RefreshRequest.Route, new RefreshRequest
    {
      RefreshToken = targetUser.RefreshToken
    }, ct);
    blockedRefresh.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

    // 6. Admin deletes target user -> cascades bio-data
    var deleteUser = await _client.DeleteAsync(DeleteUserRequest.BuildRoute(targetUser.UserId), ct);
    deleteUser.StatusCode.ShouldBe(HttpStatusCode.NoContent);

    var deletedBioLookup = await _client.GetAsync(AdminBioDataByIdRequest.BuildRoute(createdBio.Id), ct);
    deletedBioLookup.StatusCode.ShouldBe(HttpStatusCode.NotFound);

    // 7. Admin purges old audit logs
    var purgeResponse = await _client.DeleteAsync($"{PurgeAuditLogsRequest.Route}?older_than_days=30", ct);
    purgeResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var purgeResult = await purgeResponse.Content.ReadFromJsonAsync<PurgeAuditLogsResponse>(ct);
    purgeResult.ShouldNotBeNull();
    purgeResult.OlderThanDays.ShouldBe(30);

    // Verify admin audit trail was recorded
    var logs = await _client.GetFromJsonAsync<AuditLogListResponse>($"{ListAuditLogs.Route}?page=1&per_page=50", ct);
    logs.ShouldNotBeNull();
    logs.Items.ShouldContain(a => a.Action == AuditActions.AdminBioDataUpdated);
    logs.Items.ShouldContain(a => a.Action == AuditActions.AdminBioDataShareToggled);
    logs.Items.ShouldContain(a => a.Action == AuditActions.UserStatusUpdated);
    logs.Items.ShouldContain(a => a.Action == AuditActions.UserDeleted);
    logs.Items.ShouldContain(a => a.Action == AuditActions.AuditLogsPurged);
  }

  [Fact]
  public async Task Admin_CanPerformFullCrudOnUsersAndBioDataIncludingPhotos()
  {
    var ct = TestContext.Current.CancellationToken;
    var admin = await SeedAndLoginAdminAsync(ct);
    UseToken(admin.AccessToken);

    // 1. Create a user as Admin
    var userEmail = $"created-by-admin-{Guid.NewGuid():N}@example.com";
    var createUserRes = await _client.PostAsJsonAsync(AdminCreateUserRequest.Route, new
    {
      fullName = "Admin Created User",
      email = userEmail,
      password = "InitialPassword123!",
      role = "User",
      isActive = true
    }, ct);
    createUserRes.StatusCode.ShouldBe(HttpStatusCode.Created);
    var createdUser = await createUserRes.Content.ReadFromJsonAsync<UserResponse>(ct);
    createdUser.ShouldNotBeNull();

    // 2. Read single user
    var getUserRes = await _client.GetAsync(AdminGetUserByIdRequest.BuildRoute(createdUser.Id), ct);
    getUserRes.StatusCode.ShouldBe(HttpStatusCode.OK);

    // 3. Full update user (name, role, password)
    var updatedEmail = $"updated-{Guid.NewGuid():N}@example.com";
    var updateUserRes = await _client.PutAsJsonAsync(AdminUpdateUserRequest.BuildRoute(createdUser.Id), new
    {
      fullName = "Admin Updated User",
      email = updatedEmail,
      role = "User",
      isActive = true,
      newPassword = "NewPassword123!"
    }, ct);
    updateUserRes.StatusCode.ShouldBe(HttpStatusCode.OK);
    var updatedUser = await updateUserRes.Content.ReadFromJsonAsync<UserResponse>(ct);
    updatedUser.ShouldNotBeNull();
    updatedUser.FullName.ShouldBe("Admin Updated User");
    updatedUser.Email.ShouldBe(updatedEmail);

    // 4. Create BioData for that user as Admin
    var createBioRes = await _client.PostAsJsonAsync(AdminCreateBioDataRequest.Route, new
    {
      userId = createdUser.Id,
      gender = "female",
      themeKey = "heritage-crimson",
      personal = new PersonalInfo { FullName = "Created By Admin" }
    }, ct);
    createBioRes.StatusCode.ShouldBe(HttpStatusCode.Created);
    var createdBio = await createBioRes.Content.ReadFromJsonAsync<AdminBioDataResponse>(ct);
    createdBio.ShouldNotBeNull();
    createdBio.UserId.ShouldBe(createdUser.Id);

    // Duplicate gender for same user -> 409 Conflict
    var dupBioRes = await _client.PostAsJsonAsync(AdminCreateBioDataRequest.Route, new
    {
      userId = createdUser.Id,
      gender = "female",
      personal = new PersonalInfo { FullName = "Duplicate" }
    }, ct);
    dupBioRes.StatusCode.ShouldBe(HttpStatusCode.Conflict);

    // 5. Upload & delete photo on selected BioData as Admin
    byte[] validPng = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D];
    using var pngContent = new MultipartFormDataContent();
    var pngBytes = new ByteArrayContent(validPng);
    pngBytes.Headers.ContentType = new MediaTypeHeaderValue("image/png");
    pngContent.Add(pngBytes, "file", "admin-upload.png");

    var uploadRes = await _client.PostAsync($"/admin/biodata/{createdBio.Id}/photos/passport", pngContent, ct);
    uploadRes.StatusCode.ShouldBe(HttpStatusCode.OK);
    var uploaded = await uploadRes.Content.ReadFromJsonAsync<PhotoUploadResponse>(ct);
    uploaded.ShouldNotBeNull();
    uploaded.Url.ShouldStartWith($"/images/{createdUser.Id}/");

    var delPhotoRes = await _client.DeleteAsync($"/admin/biodata/{createdBio.Id}/photos/passport", ct);
    delPhotoRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);

    // Cleanup user (cascades bio-data)
    var delUserRes = await _client.DeleteAsync(DeleteUserRequest.BuildRoute(createdUser.Id), ct);
    delUserRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);
  }
}
