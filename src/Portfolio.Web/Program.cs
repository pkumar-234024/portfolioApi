using Portfolio.Web.Configurations;

Log.Logger = new LoggerConfiguration()
  .WriteTo.Console()
  .CreateBootstrapLogger();

try
{
  Log.Information("Starting web host");

  var builder = WebApplication.CreateBuilder(args);

  builder.AddServiceDefaults()    // This sets up OpenTelemetry logging
         .AddLoggerConfigs();     // This adds Serilog for structured console/file logging

  using var loggerFactory = LoggerFactory.Create(config => config.AddConsole());
  var startupLogger = loggerFactory.CreateLogger<Program>();

  builder.Services.AddOptionConfigs(builder.Configuration, startupLogger, builder);
  builder.Services.AddServiceConfigs(startupLogger, builder);

  builder.Services.AddFastEndpoints()
                  .SwaggerDocument(o =>
                  {
                    o.EnableJWTBearerAuth = true;
                    o.DocumentSettings = s =>
                    {
                      s.Title = "Clean Architecture API";
                      s.Version = "v1";
                      s.Description = "HTTP endpoints for the Clean Architecture sample application.";
                    };
                    o.ShortSchemaNames = true;
                  });

  var app = builder.Build();

  await app.UseAppMiddlewareAndSeedDatabase();

  app.MapDefaultEndpoints(); // Aspire health checks and metrics

  await app.RunAsync();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
  Log.Fatal(ex, "Application terminated unexpectedly");
  throw;
}
finally
{
  await Log.CloseAndFlushAsync();
}

// Make the implicit Program.cs class public, so integration tests can reference the correct assembly for host building
public partial class Program { }
