using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Portfolio.Web.Auth;

namespace Portfolio.FunctionalTests.ApiEndpoints;

[Collection("Sequential")]
public class AuthFlowTests(CustomWebApplicationFactory<Program> factory) : IClassFixture<CustomWebApplicationFactory<Program>>
{
  private readonly HttpClient _client = factory.CreateClient();

  [Fact]
  public async Task Me_WithoutToken_ReturnsUnauthorizedProblemDetails()
  {
    var ct = TestContext.Current.CancellationToken;
    var response = await _client.GetAsync("/auth/me", ct);

    response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
  }

  [Fact]
  public async Task FullJwtAuthFlow_SucceedsEndToEnd()
  {
    var ct = TestContext.Current.CancellationToken;
    var email = $"auth-test-{Guid.NewGuid():N}@example.com";
    const string password = "StrongPassword123!";

    // 1. Register
    var registerResponse = await _client.PostAsJsonAsync(RegisterRequest.Route, new RegisterRequest
    {
      FullName = "Auth Tester",
      Email = email,
      Password = password
    }, ct);

    registerResponse.StatusCode.ShouldBe(HttpStatusCode.Created);
    var registered = await registerResponse.Content.ReadFromJsonAsync<AuthResponse>(ct);
    registered.ShouldNotBeNull();
    registered.AccessToken.ShouldNotBeNullOrWhiteSpace();
    registered.RefreshToken.ShouldNotBeNullOrWhiteSpace();
    registered.Email.ShouldBe(email);

    // 2. Duplicate register -> 409 Conflict
    var duplicateResponse = await _client.PostAsJsonAsync(RegisterRequest.Route, new RegisterRequest
    {
      FullName = "Auth Tester",
      Email = email,
      Password = password
    }, ct);
    duplicateResponse.StatusCode.ShouldBe(HttpStatusCode.Conflict);

    // 3. Access protected /auth/me with Bearer token
    _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", registered.AccessToken);
    var meResponse = await _client.GetAsync(Me.Route, ct);
    meResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var me = await meResponse.Content.ReadFromJsonAsync<UserResponse>(ct);
    me.ShouldNotBeNull();
    me.Email.ShouldBe(email);

    // 4. Login with wrong password -> 401
    var badLoginResponse = await _client.PostAsJsonAsync(LoginRequest.Route, new LoginRequest
    {
      Email = email,
      Password = "WrongPassword!"
    }, ct);
    badLoginResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

    // 5. Login with valid password -> 200
    var loginResponse = await _client.PostAsJsonAsync(LoginRequest.Route, new LoginRequest
    {
      Email = email,
      Password = password
    }, ct);
    loginResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var loggedIn = await loginResponse.Content.ReadFromJsonAsync<AuthResponse>(ct);
    loggedIn.ShouldNotBeNull();
    loggedIn.RefreshToken.ShouldNotBeNullOrWhiteSpace();

    // 6. Refresh token rotation -> 200
    var refreshResponse = await _client.PostAsJsonAsync(RefreshRequest.Route, new RefreshRequest
    {
      RefreshToken = loggedIn.RefreshToken
    }, ct);
    refreshResponse.StatusCode.ShouldBe(HttpStatusCode.OK);
    var refreshed = await refreshResponse.Content.ReadFromJsonAsync<AuthResponse>(ct);
    refreshed.ShouldNotBeNull();
    refreshed.RefreshToken.ShouldNotBe(loggedIn.RefreshToken);

    // 7. Reusing old refresh token -> 401
    var reusedRefreshResponse = await _client.PostAsJsonAsync(RefreshRequest.Route, new RefreshRequest
    {
      RefreshToken = loggedIn.RefreshToken
    }, ct);
    reusedRefreshResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

    // 8. Logout -> 204
    _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.AccessToken);
    var logoutResponse = await _client.PostAsync(Logout.Route, null, ct);
    logoutResponse.StatusCode.ShouldBe(HttpStatusCode.NoContent);

    // 9. Refresh after logout -> 401
    var postLogoutRefreshResponse = await _client.PostAsJsonAsync(RefreshRequest.Route, new RefreshRequest
    {
      RefreshToken = refreshed.RefreshToken
    }, ct);
    postLogoutRefreshResponse.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
  }
}
