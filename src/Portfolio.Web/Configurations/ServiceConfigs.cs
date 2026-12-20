using Portfolio.Core.Interfaces;
using Portfolio.Infrastructure;
using Portfolio.Infrastructure.Email;
using Portfolio.UseCases.BioData;
using Portfolio.Web.Middleware;
using Portfolio.Web.Services;

namespace Portfolio.Web.Configurations;

public static class ServiceConfigs
{
  public static IServiceCollection AddServiceConfigs(this IServiceCollection services, Microsoft.Extensions.Logging.ILogger logger, WebApplicationBuilder builder)
  {
    services.AddProblemDetails()
            .AddExceptionHandler<GlobalExceptionHandler>()
            .AddCorsPolicies(builder.Configuration, logger)
            .AddInfrastructureServices(builder.Configuration, logger)
            .AddMediatorSourceGen(logger)
            .AddJwtAuthentication(builder.Configuration, logger)
            .AddScoped<IBioDataPhotoService, LocalBioDataPhotoService>();

    if (builder.Environment.IsDevelopment())
    {
      // Use a local test email server - configured in Aspire
      // See: https://ardalis.com/configuring-a-local-test-email-server/
      services.AddScoped<IEmailSender, MimeKitEmailSender>();

      // Otherwise use this:
      //builder.Services.AddScoped<IEmailSender, FakeEmailSender>();
    }
    else
    {
      services.AddScoped<IEmailSender, MimeKitEmailSender>();
    }

    logger.LogInformation("{Project} services registered", "Mediator Source Generator and Email Sender");

    return services;
  }


}
