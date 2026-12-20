namespace Portfolio.FunctionalTests.ApiEndpoints;

[Collection("Sequential")]
public class CorsPolicyTests(CustomWebApplicationFactory<Program> factory)
  : IClassFixture<CustomWebApplicationFactory<Program>>
{
  private readonly HttpClient _client = factory.CreateClient();

  [Fact]
  public async Task PreflightRequest_FromAllowedOrigin_ReturnsCorsHeaders()
  {
    var ct = TestContext.Current.CancellationToken;
    using var request = new HttpRequestMessage(HttpMethod.Options, "/api/biodata");
    request.Headers.Add("Origin", "https://test-client.example.com");
    request.Headers.Add("Access-Control-Request-Method", "PUT");

    var response = await _client.SendAsync(request, ct);

    response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins).ShouldBeTrue();
    origins.ShouldContain("https://test-client.example.com");
    response.Headers.TryGetValues("Access-Control-Allow-Credentials", out var creds).ShouldBeTrue();
    creds.ShouldContain("true");
  }

  [Fact]
  public async Task PreflightRequest_FromDisallowedOrigin_OmitsAllowOriginHeader()
  {
    var ct = TestContext.Current.CancellationToken;
    using var request = new HttpRequestMessage(HttpMethod.Options, "/api/biodata");
    request.Headers.Add("Origin", "https://evil.example.com");
    request.Headers.Add("Access-Control-Request-Method", "PUT");

    var response = await _client.SendAsync(request, ct);

    response.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
  }
}
