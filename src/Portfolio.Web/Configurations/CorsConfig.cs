namespace Portfolio.Web.Configurations;

public static class CorsConfig
{
  public const string PolicyName = "AppCorsPolicy";
  public const string SectionName = "Cors";

  public static IServiceCollection AddCorsPolicies(
    this IServiceCollection services,
    IConfiguration configuration,
    Microsoft.Extensions.Logging.ILogger logger)
  {
    var settings = configuration.GetSection(SectionName).Get<CorsSettings>() ?? new CorsSettings();
    var normalizedOrigins = settings.AllowedOrigins
      .Where(origin => !string.IsNullOrWhiteSpace(origin))
      .Select(origin => origin.Trim().TrimEnd('/'))
      .Distinct(StringComparer.OrdinalIgnoreCase)
      .ToArray();

    services.AddCors(options =>
    {
      options.AddPolicy(PolicyName, policy =>
      {
        if (normalizedOrigins.Length == 0)
        {
          // Deny all cross-origin requests by default when no origins are configured.
          return;
        }

        if (normalizedOrigins.Contains("*"))
        {
          // ASP.NET Core forbids combining AllowAnyOrigin() with AllowCredentials().
          policy.AllowAnyOrigin()
                .AllowAnyHeader()
                .AllowAnyMethod()
                .WithExposedHeaders("Link", "Content-Disposition");
          return;
        }

        policy.WithOrigins(normalizedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .WithExposedHeaders("Link", "Content-Disposition");

        if (settings.AllowCredentials)
        {
          policy.AllowCredentials();
        }
      });
    });

    logger.LogInformation(
      "CORS policy {PolicyName} configured with {OriginCount} allowed origin(s)",
      PolicyName,
      normalizedOrigins.Length);

    return services;
  }
}

public sealed class CorsSettings
{
  public string[] AllowedOrigins { get; init; } = [];
  public bool AllowCredentials { get; init; } = true;
}
