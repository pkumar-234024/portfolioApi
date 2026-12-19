using Microsoft.Extensions.Logging.Console;
using Serilog.Events;

namespace Portfolio.Web.Configurations;

public static class LoggerConfigs
{
  public static WebApplicationBuilder AddLoggerConfigs(this WebApplicationBuilder builder)
  {
    // Suppress the default built-in Console provider so Serilog owns console formatting
    // without duplicate log lines, while keeping OpenTelemetry (for Aspire) active.
    builder.Logging.AddFilter<ConsoleLoggerProvider>(null, LogLevel.None);

    // Use preserveStaticLogger: true so WebApplicationFactory hosts in tests can spin up
    // and dispose independently without racing on the static Log.Logger instance.
    builder.Services.AddSerilog((services, loggerConfig) =>
    {
      loggerConfig
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Application", builder.Environment.ApplicationName)
        .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName);
    }, preserveStaticLogger: true, writeToProviders: true);

    return builder;
  }

  public static WebApplication UseAppRequestLogging(this WebApplication app)
  {
    app.UseSerilogRequestLogging(options =>
    {
      options.Logger = app.Services.GetRequiredService<Serilog.ILogger>();
      options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms (TraceId={TraceId}, UserId={UserId})";

      options.GetLevel = (httpContext, _, ex) =>
      {
        if (ex is not null || httpContext.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
          return LogEventLevel.Error;
        }

        if (httpContext.Response.StatusCode >= StatusCodes.Status400BadRequest)
        {
          return LogEventLevel.Warning;
        }

        if (httpContext.Request.Path.StartsWithSegments("/health") ||
            httpContext.Request.Path.StartsWithSegments("/alive"))
        {
          return LogEventLevel.Verbose;
        }

        return LogEventLevel.Information;
      };

      options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
      {
        diagnosticContext.Set("TraceId", httpContext.TraceIdentifier);
        diagnosticContext.Set("RequestHost", httpContext.Request.Host.Value ?? string.Empty);
        diagnosticContext.Set("UserId", httpContext.User.FindFirst("sub")?.Value ?? "anonymous");
        diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent.ToString());
      };
    });

    return app;
  }
}
