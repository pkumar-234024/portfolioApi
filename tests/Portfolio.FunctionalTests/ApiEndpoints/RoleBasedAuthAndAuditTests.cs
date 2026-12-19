using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.Infrastructure.Data;
using Portfolio.UseCases.Auth.Interfaces;
using Portfolio.Web.Admin;
using Portfolio.Web.Auth;

namespace Portfolio.FunctionalTests.ApiEndpoints;

[Collection("Sequential")]
public class RoleBasedAuthAndAuditTests(CustomWebApplicationFactory<Program> factory)
  : IClassFixture<CustomWebApplicationFactory<Program>>
{
  private readonly HttpClient _client = factory.CreateClient();

  private async Task<string> SeedAdminAndGetEmailAsync(string password, CancellationToken ct)
  {
    var email = $"admin-{Guid.NewGuid():N}@example.com";
    using var scope = factory.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

    db.Users.Add(new User("Test Admin", email, hasher.Hash(password), UserRole.Admin));
    await db.SaveChangesAsync(ct);

    return email;
  }

  [Fact]
  public async Task RbacPolicies_AndAuditLogs_WorkEndToEnd()
  {
    var ct = TestContext.Current.CancellationToken;
    const string password = "StrongPassword123!";
    var userEmail = $"rbac-user-{Guid.NewGuid():N}@example.com";
    var adminEmail = await SeedAdminAndGetEmailAsync(password, ct);

    // 1. Register a standard User
    var registerResponse = await _client.PostAsJsonAsync(RegisterRequest.Route, new RegisterRequest
    {
      FullName = "Regular User",
      Email = userEmail,
      Password = password
    }, ct);
    registerResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
    var userAuth = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>(ct);
    userAuth.ShouldNotBeNull();
    userAuth.Role.ShouldBe(UserRole.User.Name);

    // 2. Standard User gets 403 ProblemDetails on Admin endpoints
    _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userAuth.AccessToken);

    var userListForbidden = await _client.GetAsync(ListUsers.Route, ct);
    userListForbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    userListForbidden.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");

    var auditForbidden = await _client.GetAsync(ListAuditLogs.Route, ct);
    auditForbidden.StatusCode.ShouldBe(HttpStatusCode.Forbidden);

    // 3. Login as Admin
    var adminLoginResponse = await _client.PostAsJsonAsync(LoginRequest.Route, new LoginRequest
    {
      Email = adminEmail,
      Password = password
    }, ct);
    adminLoginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var adminAuth = await adminLoginResponse.Content.ReadFromJsonAsync<AuthResponse>(ct);
    adminAuth.ShouldNotBeNull();
    adminAuth.Role.ShouldBe(UserRole.Admin.Name);

    // 4. Admin can list users
    _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminAuth.AccessToken);
    var usersResponse = await _client.GetAsync($"{ListUsers.Route}?page=1&per_page=20", ct);
    usersResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var usersPage = await usersResponse.Content.ReadFromJsonAsync<UserListResponse>(ct);
    usersPage.ShouldNotBeNull();
    usersPage.Items.ShouldContain(u => u.Email == userEmail);

    // 5. Admin promotes standard User -> Admin
    var promoteResponse = await _client.PutAsJsonAsync(
      UpdateUserRoleRequest.BuildRoute(userAuth.UserId),
      new { role = UserRole.Admin.Name },
      ct);
    promoteResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var promoted = await promoteResponse.Content.ReadFromJsonAsync<UserResponse>(ct);
    promoted.ShouldNotBeNull();
    promoted.Role.ShouldBe(UserRole.Admin.Name);

    // 6. Promoted user logs in again and now gets 200 on Admin endpoint
    var promotedLoginResponse = await _client.PostAsJsonAsync(LoginRequest.Route, new LoginRequest
    {
      Email = userEmail,
      Password = password
    }, ct);
    promotedLoginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var promotedAuth = await promotedLoginResponse.Content.ReadFromJsonAsync<AuthResponse>(ct);
    promotedAuth.ShouldNotBeNull();
    promotedAuth.Role.ShouldBe(UserRole.Admin.Name);

    _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", promotedAuth.AccessToken);
    var promotedAccessResponse = await _client.GetAsync(ListAuditLogs.Route, ct);
    promotedAccessResponse.StatusCode.ShouldBe(HttpStatusCode.OK);

    // 7. Verify AuditLogs table contains expected events and no plaintext secrets
    var auditPage = await promotedAccessResponse.Content.ReadFromJsonAsync<AuditLogListResponse>(ct);
    auditPage.ShouldNotBeNull();
    auditPage.Items.ShouldContain(a => a.Action == AuditActions.AuthRegister && a.UserEmail == userEmail);
    auditPage.Items.ShouldContain(a => a.Action == AuditActions.AccessDenied && !a.IsSuccess);
    auditPage.Items.ShouldContain(a => a.Action == AuditActions.AuthLogin && a.UserEmail == adminEmail);
    auditPage.Items.ShouldContain(a => a.Action == AuditActions.UserRoleUpdated && a.EntityId == userAuth.UserId.ToString());
    auditPage.Items.ShouldAllBe(a => a.Details == null || !a.Details.Contains(password));

    // 8. Verify action filter works cleanly
    var filteredResponse = await _client.GetAsync(
      $"{ListAuditLogs.Route}?action={AuditActions.UserRoleUpdated}",
      ct);
    filteredResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var filteredPage = await filteredResponse.Content.ReadFromJsonAsync<AuditLogListResponse>(ct);
    filteredPage.ShouldNotBeNull();
    filteredPage.Items.ShouldNotBeEmpty();
    filteredPage.Items.ShouldAllBe(a => a.Action == AuditActions.UserRoleUpdated);
  }
}
