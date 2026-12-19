using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Portfolio.Core.AuditLogAggregate;
using Portfolio.Core.UserAggregate;
using Portfolio.Infrastructure.Auth;
using Portfolio.UseCases.AuditLogs;
using Portfolio.UseCases.Auth.Interfaces;
using Portfolio.Web.Services;
using ProblemDetails = Microsoft.AspNetCore.Mvc.ProblemDetails;

namespace Portfolio.Web.Configurations;

public static class AuthConfig
{
  public const string AdminOnlyPolicy = "AdminOnly";
  public const string UserOrAdminPolicy = "UserOrAdmin";

  public static IServiceCollection AddJwtAuthentication(
    this IServiceCollection services,
    IConfiguration configuration,
    Microsoft.Extensions.Logging.ILogger logger)
  {
    services.AddOptions<JwtSettings>()
      .Bind(configuration.GetSection(JwtSettings.SectionName))
      .ValidateDataAnnotations()
      .ValidateOnStart();

    services.AddHttpContextAccessor();
    services.AddScoped<ICurrentUserService, CurrentUserService>();
    services.AddScoped<IAuditContextAccessor, HttpAuditContextAccessor>();

    services.AddAuthentication(options =>
      {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
      })
      .AddJwtBearer();

    services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
      .Configure<IOptions<JwtSettings>, ILoggerFactory>((options, jwtOptions, loggerFactory) =>
      {
        var settings = jwtOptions.Value;
        var authLogger = loggerFactory.CreateLogger("Portfolio.Web.Auth");

        options.MapInboundClaims = false;
        options.SaveToken = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
          ValidateIssuer = true,
          ValidIssuer = settings.Issuer,
          ValidateAudience = true,
          ValidAudience = settings.Audience,
          ValidateLifetime = true,
          ValidateIssuerSigningKey = true,
          IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.SecretKey)),
          ClockSkew = TimeSpan.Zero,
          NameClaimType = JwtRegisteredClaimNames.Sub,
          RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
          OnAuthenticationFailed = context =>
          {
            authLogger.LogWarning(
              "JWT authentication failed for {Method} {Path}: {ErrorType}",
              context.Request.Method,
              context.Request.Path,
              context.Exception.GetType().Name);
            return Task.CompletedTask;
          },
          OnChallenge = async context =>
          {
            context.HandleResponse();
            if (context.Response.HasStarted)
            {
              return;
            }

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;

            var problem = new ProblemDetails
            {
              Type = "https://tools.ietf.org/html/rfc9110#section-15.5.2",
              Title = "Unauthorized",
              Status = StatusCodes.Status401Unauthorized,
              Detail = "A valid JWT bearer token is required to access this resource.",
              Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

            await context.Response.WriteAsJsonAsync(
              problem,
              options: null,
              contentType: "application/problem+json",
              cancellationToken: context.HttpContext.RequestAborted);
          },
          OnForbidden = async context =>
          {
            try
            {
              var auditLogService = context.HttpContext.RequestServices.GetService<IAuditLogService>();
              if (auditLogService is not null)
              {
                await auditLogService.LogAsync(new AuditLogEntry(
                  Action: AuditActions.AccessDenied,
                  IsSuccess: false,
                  StatusCode: StatusCodes.Status403Forbidden,
                  Details: $"Access denied to {context.Request.Method} {context.Request.Path}."),
                  context.HttpContext.RequestAborted);
              }
            }
            catch (Exception ex)
            {
              authLogger.LogError(ex, "Failed to record access-denied audit log for {Path}", context.Request.Path);
            }

            if (context.Response.HasStarted)
            {
              return;
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;

            var problem = new ProblemDetails
            {
              Type = "https://tools.ietf.org/html/rfc9110#section-15.5.4",
              Title = "Forbidden",
              Status = StatusCodes.Status403Forbidden,
              Detail = "You do not have permission to access this resource.",
              Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

            await context.Response.WriteAsJsonAsync(
              problem,
              options: null,
              contentType: "application/problem+json",
              cancellationToken: context.HttpContext.RequestAborted);
          }
        };
      });

    services.AddAuthorization(options =>
    {
      options.AddPolicy(AdminOnlyPolicy, policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole(UserRole.Admin.Name));

      options.AddPolicy(UserOrAdminPolicy, policy =>
        policy.RequireAuthenticatedUser()
              .RequireRole(UserRole.User.Name, UserRole.Admin.Name));
    });

    logger.LogInformation("{Project} authentication and RBAC policies configured", "JWT Bearer");

    return services;
  }
}
