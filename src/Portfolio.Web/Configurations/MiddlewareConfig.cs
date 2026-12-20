using Ardalis.ListStartupServices;
using Microsoft.Extensions.FileProviders;
using Portfolio.Core.UserAggregate;
using Portfolio.Infrastructure.Data;
using Portfolio.UseCases.Auth.Interfaces;
using Portfolio.Web.Middleware;
using Portfolio.Web.Services;
using Scalar.AspNetCore;

namespace Portfolio.Web.Configurations;

public static class MiddlewareConfig
{
  public static async Task<IApplicationBuilder> UseAppMiddlewareAndSeedDatabase(this WebApplication app)
  {
    app.UseAppRequestLogging();
    app.UseExceptionHandler();

    if (app.Environment.IsDevelopment())
    {
      app.UseShowAllServicesMiddleware(); // see https://github.com/ardalis/AspNetCoreStartupServices
    }
    else
    {
      app.UseHsts();
    }

    // Place CORS before StaticFiles and Auth so preflight OPTIONS and cross-origin /images fetches succeed.
    app.UseCors(CorsConfig.PolicyName);

    app.UseStaticFiles();

    var imagesRoot = LocalBioDataPhotoService.GetImagesRootPath(app.Environment);
    Directory.CreateDirectory(imagesRoot);
    app.UseStaticFiles(new StaticFileOptions
    {
      FileProvider = new PhysicalFileProvider(imagesRoot),
      RequestPath = LocalBioDataPhotoService.RequestPathPrefix
    });

    app.UseAuthentication();
    app.UseAuthorization();
    app.UseMiddleware<AuditLoggingMiddleware>();

    app.UseFastEndpoints();

    if (app.Environment.IsDevelopment())
    {
      app.UseSwaggerGen(options =>
      {
        options.Path = "/openapi/{documentName}.json";
      },
      settings =>
      {
        settings.Path = "/swagger";
        settings.DocumentPath = "/openapi/{documentName}.json";
      });
  
      app.MapScalarApiReference(options =>
      {
        options.WithTitle("Clean Architecture API");
        options.WithOpenApiRoutePattern("/openapi/{documentName}.json");
      });
    }

    app.UseHttpsRedirection(); // Note this will drop Authorization headers

    // Run migrations and seed in Development or when explicitly requested via environment variable
    var shouldMigrate = app.Environment.IsDevelopment() || 
                        app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup");
    
    if (shouldMigrate)
    {
      await MigrateDatabaseAsync(app);
      await SeedDatabaseAsync(app);
      await SeedAdminUserAsync(app);
    }

    return app;
  }

  static async Task MigrateDatabaseAsync(WebApplication app)
  {
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    try
    {
      logger.LogInformation("Applying database migrations...");
      var context = services.GetRequiredService<AppDbContext>();
      
      // For SQLite, use EnsureCreated instead of migrations (common for dev/local scenarios)
      // For SQL Server, use migrations (production scenario)
      if (context.Database.IsSqlite())
      {
        await context.Database.EnsureCreatedAsync();
        logger.LogInformation("SQLite database created successfully");
      }
      else
      {
        await context.Database.MigrateAsync();
        logger.LogInformation("Database migrations applied successfully");
      }
    }
    catch (Exception ex)
    {
      logger.LogError(ex, "An error occurred migrating the DB. {exceptionMessage}", ex.Message);
      throw; // Re-throw to make startup fail if migrations fail
    }
  }

  static async Task SeedDatabaseAsync(WebApplication app)
  {
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    try
    {
      logger.LogInformation("Seeding database...");
      var context = services.GetRequiredService<AppDbContext>();
      await SeedData.InitializeAsync(context);
      logger.LogInformation("Database seeded successfully");
    }
    catch (Exception ex)
    {
      logger.LogError(ex, "An error occurred seeding the DB. {exceptionMessage}", ex.Message);
      // Don't re-throw for seeding errors - it's not critical
    }
  }

  static async Task SeedAdminUserAsync(WebApplication app)
  {
    var adminEmail = app.Configuration["SeedAdmin:Email"];
    var adminPassword = app.Configuration["SeedAdmin:Password"];
    if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
    {
      return;
    }

    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    try
    {
      var context = services.GetRequiredService<AppDbContext>();
      var passwordHasher = services.GetRequiredService<IPasswordHasher>();
      var normalizedEmail = User.NormalizeEmail(adminEmail);

      var exists = await context.Users.AnyAsync(u => u.Email == normalizedEmail);
      if (exists)
      {
        return;
      }

      var fullName = app.Configuration["SeedAdmin:FullName"];
      if (string.IsNullOrWhiteSpace(fullName))
      {
        fullName = "System Admin";
      }

      var adminUser = new User(fullName, normalizedEmail, passwordHasher.Hash(adminPassword), UserRole.Admin);
      context.Users.Add(adminUser);
      await context.SaveChangesAsync();
      logger.LogInformation("Seeded default admin user {Email}", normalizedEmail);
    }
    catch (Exception ex)
    {
      logger.LogError(ex, "An error occurred seeding the default admin user. {exceptionMessage}", ex.Message);
    }
  }
}
