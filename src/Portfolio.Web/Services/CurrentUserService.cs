using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Portfolio.UseCases.Auth.Interfaces;

namespace Portfolio.Web.Services;

public sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
  private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

  public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;

  public int? UserId
  {
    get
    {
      var rawId = User?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User?.FindFirstValue(ClaimTypes.NameIdentifier);
      return int.TryParse(rawId, out var id) ? id : null;
    }
  }

  public string? Email
    => User?.FindFirstValue(JwtRegisteredClaimNames.Email)
       ?? User?.FindFirstValue(ClaimTypes.Email);

  public string? Role
    => User?.FindFirstValue(ClaimTypes.Role)
       ?? User?.FindFirstValue("role");
}
