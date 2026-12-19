namespace Portfolio.Core.AuditLogAggregate;

public static class AuditActions
{
  public const string AuthRegister = "AUTH_REGISTER";
  public const string AuthRegisterFailed = "AUTH_REGISTER_FAILED";
  public const string AuthLogin = "AUTH_LOGIN";
  public const string AuthLoginFailed = "AUTH_LOGIN_FAILED";
  public const string AuthTokenRefresh = "AUTH_TOKEN_REFRESH";
  public const string AuthTokenRefreshFailed = "AUTH_TOKEN_REFRESH_FAILED";
  public const string AuthLogout = "AUTH_LOGOUT";
  public const string UserRoleUpdated = "USER_ROLE_UPDATED";
  public const string AccessDenied = "ACCESS_DENIED";
  public const string HttpRequest = "HTTP_REQUEST";
  public const string UnhandledException = "UNHANDLED_EXCEPTION";
}
