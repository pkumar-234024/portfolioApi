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

  public const string BioDataUpserted = "BIODATA_UPSERTED";
  public const string BioDataTempSynced = "BIODATA_TEMP_SYNCED";
  public const string BioDataDeleted = "BIODATA_DELETED";
  public const string BioDataShareToggled = "BIODATA_SHARE_TOGGLED";
  public const string BioDataPhotoUploaded = "BIODATA_PHOTO_UPLOADED";
  public const string BioDataPhotoDeleted = "BIODATA_PHOTO_DELETED";

  public const string UserStatusUpdated = "USER_STATUS_UPDATED";
  public const string UserDeleted = "USER_DELETED";
  public const string AdminUserCreated = "ADMIN_USER_CREATED";
  public const string AdminUserUpdated = "ADMIN_USER_UPDATED";
  public const string AdminBioDataCreated = "ADMIN_BIODATA_CREATED";
  public const string AdminBioDataUpdated = "ADMIN_BIODATA_UPDATED";
  public const string AdminBioDataDeleted = "ADMIN_BIODATA_DELETED";
  public const string AdminBioDataShareToggled = "ADMIN_BIODATA_SHARE_TOGGLED";
  public const string AdminBioDataPhotoUpdated = "ADMIN_BIODATA_PHOTO_UPDATED";
  public const string AuditLogsPurged = "AUDIT_LOGS_PURGED";
}
