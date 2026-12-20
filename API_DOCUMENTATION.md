# Portfolio API — Complete API & DTO Reference

> **Architecture:** Clean Architecture + CQRS (`Mediator`) + FastEndpoints + EF Core + JWT Bearer Auth + RBAC + Audit Logging + Serilog.
> All JSON payloads use standard **camelCase** serialization.

---

## Table of Contents

1. [General Information](#1-general-information)
2. [Authentication & Roles](#2-authentication--roles)
3. [Standard Error Format (ProblemDetails)](#3-standard-error-format-problemdetails)
4. [Endpoint Summary Table](#4-endpoint-summary-table)
5. [Auth APIs](#5-auth-apis)
6. [Admin APIs (RBAC & Audit Logs)](#6-admin-apis-rbac--audit-logs)
7. [Matrimonial Bio-Data APIs](#7-matrimonial-bio-data-apis)
8. [Public Bio-Data API](#8-public-bio-data-api)
9. [Contributors APIs](#9-contributors-apis)
10. [DTO & Value Object Reference](#10-dto--value-object-reference)
11. [Audit Log Actions Reference](#11-audit-log-actions-reference)
12. [Frontend TypeScript Interfaces](#12-frontend-typescript-interfaces)

---

## 1. General Information

| Item | Value |
| :--- | :--- |
| **Local Dev Base URL** | `https://localhost:57679` (check `launchSettings.json` for your active port) |
| **OpenAPI JSON** | `/openapi/v1.json` *(Development only)* |
| **Swagger UI** | `/swagger` *(Development only, JWT Bearer enabled)* |
| **Scalar API UI** | `/scalar/v1` *(Development only)* |
| **Health Checks** | `GET /health`, `GET /alive` *(Development only)* |
| **Static Uploaded Images** | `GET /images/{userId}/{fileName}` (stored on disk at `src/Portfolio.Web/www/images/{userId}/`) |
| **Content-Type (JSON)** | `application/json` |
| **Content-Type (Upload)** | `multipart/form-data` |
| **Content-Type (Errors)** | `application/problem+json` |

---

## 2. Authentication & Roles

### Bearer Header

Protected endpoints require the JWT access token in the `Authorization` header:

```http
Authorization: Bearer <accessToken>
```

### Roles & Policies

| Role | Value | Description |
| :--- | :---: | :--- |
| `User` | `1` | Default role assigned on `/auth/register`. Can manage their own auth session and own BioData profiles. |
| `Admin` | `2` | Full access to `/admin/*` endpoints (list users, update roles, view audit logs) in addition to standard user capabilities. |

| Policy | Requirement |
| :--- | :--- |
| `AdminOnly` | Authenticated + Role `Admin` |
| `UserOrAdmin` | Authenticated + Role `User` or `Admin` |

### Environment Configuration

| Setting | Dev Default | Production Requirement |
| :--- | :--- | :--- |
| `Jwt:Issuer` | `PortfolioApi` | Set per environment |
| `Jwt:Audience` | `PortfolioApiClients` | Set per environment |
| `Jwt:SecretKey` | Dev-only placeholder | **Required** env var `Jwt__SecretKey` (min 32 chars) |
| `Jwt:AccessTokenExpirationMinutes` | `60` (`30` in Prod) | Range `1`–`1440` |
| `Jwt:RefreshTokenExpirationDays` | `7` | Range `1`–`90` |
| `Cors:AllowedOrigins` | `http://localhost:3000`, `5173`, `4200` | Set via `Cors__AllowedOrigins__0=https://app.yourdomain.com` |
| `Cors:AllowCredentials` | `true` | `true` with explicit origins (never with `"*"`) |
| `SeedAdmin:Email` / `SeedAdmin:Password` | `admin@portfolio.local` / `Admin@DevOnly123!` *(dev only)* | Optional env vars `SeedAdmin__Email`, `SeedAdmin__Password` |
| `ConnectionStrings:DefaultConnection` | LocalDB *(dev only)* | **Required** env var `ConnectionStrings__DefaultConnection` |
| `AllowedHosts` | `*` | Restrict to your API domain in `appsettings.Production.json` |

> **Note:** Production template is available at `src/Portfolio.Web/appsettings.Production.json`. When a user's role is updated via `PUT /admin/users/{userId}/role` or `PUT /admin/users/{userId}`, the new role takes effect on their **next login or token refresh**.

---

## 3. Standard Error Format (ProblemDetails)

All unhandled exceptions and JWT `401`/`403` responses return RFC 9457 `application/problem+json`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "detail": "A valid JWT bearer token is required to access this resource.",
  "instance": "/auth/me",
  "traceId": "00-abc123...-00"
}
```

In **Development**, `GlobalExceptionHandler` also includes `timestamp`, `exceptionType`, and `stackTrace`. In **Production**, internal details and stack traces are never exposed.

### Exception → HTTP Status Mapping

| Exception | HTTP Status |
| :--- | :---: |
| `ValueObjectValidationException`, `ArgumentException`, `FormatException`, `BadHttpRequestException` | `400 Bad Request` |
| `UnauthorizedAccessException`, `SecurityTokenException` | `401 Unauthorized` |
| Policy / Role failure (`OnForbidden`) | `403 Forbidden` |
| `KeyNotFoundException` | `404 Not Found` |
| Duplicate email on register (`Result.Conflict`) | `409 Conflict` |
| `OperationCanceledException` | `499 Client Closed Request` |
| Unhandled exceptions | `500 Internal Server Error` |

### Validation Error (`400 Bad Request`)

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "email": ["A valid email address is required."],
    "password": ["Password must be at least 8 characters long."]
  }
}
```

---

## 4. Endpoint Summary Table

| Group | Method | Endpoint | Auth | Success Status |
| :--- | :--- | :--- | :--- | :---: |
| **Auth** | `POST` | `/auth/register` | Public | `201 Created` |
| **Auth** | `POST` | `/auth/login` | Public | `200 OK` |
| **Auth** | `POST` | `/auth/refresh` | Public | `200 OK` |
| **Auth** | `POST` | `/auth/logout` | JWT | `204 No Content` |
| **Auth** | `GET` | `/auth/me` | JWT | `200 OK` |
| **Admin** | `GET` | `/admin/users` | JWT + `Admin` | `200 OK` |
| **Admin** | `GET` | `/admin/users/{userId}` | JWT + `Admin` | `200 OK` |
| **Admin** | `POST` | `/admin/users` | JWT + `Admin` | `201 Created` |
| **Admin** | `PUT` | `/admin/users/{userId}` | JWT + `Admin` | `200 OK` |
| **Admin** | `PUT` | `/admin/users/{userId}/role` | JWT + `Admin` | `200 OK` |
| **Admin** | `PATCH` | `/admin/users/{userId}/status` | JWT + `Admin` | `200 OK` |
| **Admin** | `DELETE` | `/admin/users/{userId}` | JWT + `Admin` | `204 No Content` |
| **Admin** | `GET` | `/admin/biodata` | JWT + `Admin` | `200 OK` |
| **Admin** | `GET` | `/admin/biodata/{bioDataId}` | JWT + `Admin` | `200 OK` |
| **Admin** | `POST` | `/admin/biodata` | JWT + `Admin` | `201 Created` |
| **Admin** | `PUT` | `/admin/biodata/{bioDataId}` | JWT + `Admin` | `200 OK` |
| **Admin** | `PATCH` | `/admin/biodata/{bioDataId}/share` | JWT + `Admin` | `200 OK` |
| **Admin** | `POST` | `/admin/biodata/{bioDataId}/photos/{slot}` | JWT + `Admin` | `200 OK` |
| **Admin** | `DELETE` | `/admin/biodata/{bioDataId}/photos/{slot}` | JWT + `Admin` | `204 No Content` |
| **Admin** | `DELETE` | `/admin/biodata/{bioDataId}` | JWT + `Admin` | `204 No Content` |
| **Admin** | `GET` | `/admin/audit-logs` | JWT + `Admin` | `200 OK` |
| **Admin** | `DELETE` | `/admin/audit-logs` | JWT + `Admin` | `200 OK` |
| **BioData** | `GET` | `/api/biodata` | JWT | `200 OK` |
| **BioData** | `GET` | `/api/biodata/{gender}` | JWT | `200 OK` |
| **BioData** | `PUT` | `/api/biodata/{gender}` | JWT | `200 OK` |
| **BioData** | `POST` | `/api/biodata/sync-temp` | JWT | `200 OK` |
| **BioData** | `DELETE` | `/api/biodata/{gender}` | JWT | `204 No Content` |
| **BioData** | `PATCH` | `/api/biodata/{gender}/share` | JWT | `200 OK` |
| **BioData** | `POST` | `/api/biodata/{gender}/photos/{slot}` | JWT | `200 OK` |
| **BioData** | `DELETE` | `/api/biodata/{gender}/photos/{slot}` | JWT | `204 No Content` |
| **Public** | `GET` | `/api/public/share/{slug}` | Public | `200 OK` |
| **Contributors** | `GET` | `/Contributors` | Public | `200 OK` |
| **Contributors** | `GET` | `/Contributors/{contributorId}` | Public | `200 OK` |
| **Contributors** | `POST` | `/Contributors` | Public | `201 Created` |
| **Contributors** | `PUT` | `/Contributors/{contributorId}` | Public | `200 OK` |
| **Contributors** | `DELETE` | `/Contributors/{contributorId}` | Public | `204 No Content` |

---

## 5. Auth APIs

### 5.1 Register User

- **Endpoint:** `POST /auth/register`
- **Auth:** Public (`AllowAnonymous`)
- **Validation:**
  - `fullName`: required, 2–100 chars
  - `email`: required, valid email format, max 256 chars (stored lowercase/trimmed)
  - `password`: required, 8–128 chars
- **Audit Log:** `AUTH_REGISTER` (success) / `AUTH_REGISTER_FAILED` (duplicate email)

**Request Body (`RegisterRequest`)**

```json
{
  "fullName": "Praveen Kumar",
  "email": "praveen@example.com",
  "password": "StrongPassword123!"
}
```

**Response `201 Created` (`AuthResponse`)** — Header `Location: /auth/me`

```json
{
  "userId": 1,
  "fullName": "Praveen Kumar",
  "email": "praveen@example.com",
  "role": "User",
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "Base64Random64Bytes==",
  "accessTokenExpiresAtUtc": "2026-12-19T14:30:00+00:00"
}
```

**Errors:** `400 Bad Request` (validation), `409 Conflict` (email already registered).

---

### 5.2 Login

- **Endpoint:** `POST /auth/login`
- **Auth:** Public (`AllowAnonymous`)
- **Validation:** `email` (required, valid email, max 256 chars), `password` (required)
- **Audit Log:** `AUTH_LOGIN` (success) / `AUTH_LOGIN_FAILED` (failure)

**Request Body (`LoginRequest`)**

```json
{
  "email": "praveen@example.com",
  "password": "StrongPassword123!"
}
```

**Response `200 OK` (`AuthResponse`)**

```json
{
  "userId": 1,
  "fullName": "Praveen Kumar",
  "email": "praveen@example.com",
  "role": "User",
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "Base64Random64Bytes==",
  "accessTokenExpiresAtUtc": "2026-12-19T14:30:00+00:00"
}
```

**Errors:** `400 Bad Request` (validation), `401 Unauthorized` (invalid email/password or inactive user).

---

### 5.3 Refresh Access Token

- **Endpoint:** `POST /auth/refresh`
- **Auth:** Public (`AllowAnonymous`)
- **Behavior:** **Token rotation** — issues a new `accessToken` AND new `refreshToken`, invalidating the previous `refreshToken`.
- **Audit Log:** `AUTH_TOKEN_REFRESH` (success) / `AUTH_TOKEN_REFRESH_FAILED` (invalid/expired)

**Request Body (`RefreshRequest`)**

```json
{
  "refreshToken": "Base64Random64Bytes=="
}
```

**Response `200 OK` (`AuthResponse`)**

```json
{
  "userId": 1,
  "fullName": "Praveen Kumar",
  "email": "praveen@example.com",
  "role": "User",
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "NewRotatedBase64Token==",
  "accessTokenExpiresAtUtc": "2026-12-19T15:30:00+00:00"
}
```

**Errors:** `400 Bad Request` (empty token), `401 Unauthorized` (invalid/expired/reused refresh token).

---

### 5.4 Logout

- **Endpoint:** `POST /auth/logout`
- **Auth:** JWT Bearer required
- **Behavior:** Revokes the authenticated user's refresh token in the database.
- **Audit Log:** `AUTH_LOGOUT`
- **Request Body:** None
- **Response:** `204 No Content`
- **Errors:** `401 Unauthorized`, `404 Not Found`.

---

### 5.5 Get Current User

- **Endpoint:** `GET /auth/me`
- **Auth:** JWT Bearer required
- **Request Body:** None

**Response `200 OK` (`UserResponse`)**

```json
{
  "id": 1,
  "fullName": "Praveen Kumar",
  "email": "praveen@example.com",
  "role": "User",
  "isActive": true,
  "createdAtUtc": "2026-12-19T13:00:00+00:00"
}
```

**Errors:** `401 Unauthorized`, `404 Not Found`.

---

## 6. Admin APIs (RBAC & Audit Logs)

> All `/admin/*` endpoints require policy **`AdminOnly`** (valid JWT with `role = "Admin"`). Standard `User` tokens receive `403 Forbidden` and automatically log `ACCESS_DENIED` to `AuditLogs`.

### 6.1 List Users

- **Endpoint:** `GET /admin/users`
- **Auth:** JWT + `Admin` role
- **Query Params:**
  - `page` (int, default `1`, min `1`)
  - `per_page` (int, default `10`, min `1`, max `100`)

**Response `200 OK` (`UserListResponse`)**

```json
{
  "items": [
    {
      "id": 1,
      "fullName": "Dev Admin",
      "email": "admin@portfolio.local",
      "role": "Admin",
      "isActive": true,
      "createdAtUtc": "2026-12-19T12:00:00+00:00"
    },
    {
      "id": 2,
      "fullName": "Praveen Kumar",
      "email": "praveen@example.com",
      "role": "User",
      "isActive": true,
      "createdAtUtc": "2026-12-19T13:00:00+00:00"
    }
  ],
  "page": 1,
  "perPage": 10,
  "totalCount": 2,
  "totalPages": 1
}
```

**Errors:** `400`, `401`, `403`.

---

### 6.2 Update User Role

- **Endpoint:** `PUT /admin/users/{userId}/role`
- **Auth:** JWT + `Admin` role
- **Route Param:** `userId` (positive int)
- **Validation:** `role` must be `"User"` or `"Admin"` (case-insensitive)
- **Audit Log:** `USER_ROLE_UPDATED` (`Details`: `Role changed for user {email}: {old} -> {new}`)

**Request Body (`UpdateUserRoleRequest`)**

```json
{
  "role": "Admin"
}
```

**Response `200 OK` (`UserResponse`)**

```json
{
  "id": 2,
  "fullName": "Praveen Kumar",
  "email": "praveen@example.com",
  "role": "Admin",
  "isActive": true,
  "createdAtUtc": "2026-12-19T13:00:00+00:00"
}
```

**Errors:** `400` (invalid role/userId), `401`, `403`, `404` (user not found).

---

### 6.3 List Audit Logs

- **Endpoint:** `GET /admin/audit-logs`
- **Auth:** JWT + `Admin` role
- **Query Params (all optional):**
  - `page` (int, default `1`, min `1`)
  - `per_page` (int, default `10`, range `1`–`100`)
  - `action` (string — e.g. `AUTH_LOGIN`, `ACCESS_DENIED`, `BIODATA_UPSERTED`)
  - `user_id` (int, > 0)
  - `is_success` (bool — `true` / `false`)
  - `from_utc` (ISO-8601 `DateTimeOffset`, inclusive)
  - `to_utc` (ISO-8601 `DateTimeOffset`, inclusive)

**Example:** `GET /admin/audit-logs?page=1&per_page=20&action=AUTH_LOGIN&is_success=true`

**Response `200 OK` (`AuditLogListResponse`)**

```json
{
  "items": [
    {
      "id": 15,
      "userId": 2,
      "userEmail": "praveen@example.com",
      "userRole": "User",
      "action": "AUTH_LOGIN",
      "entityName": "User",
      "entityId": "2",
      "httpMethod": "POST",
      "path": "/auth/login",
      "statusCode": 200,
      "ipAddress": "::1",
      "userAgent": "Mozilla/5.0...",
      "traceId": "0HN...",
      "isSuccess": true,
      "details": "User logged in successfully.",
      "createdAtUtc": "2026-12-19T13:05:12.345+00:00"
    }
  ],
  "page": 1,
  "perPage": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

**Errors:** `400`, `401`, `403`.

---

### 6.4 Get User by ID

- **Endpoint:** `GET /admin/users/{userId}`
- **Auth:** JWT + `Admin` role
- **Response `200 OK`:** `UserResponse`
- **Errors:** `401`, `403`, `404`.

---

### 6.5 Create User (Admin)

- **Endpoint:** `POST /admin/users`
- **Auth:** JWT + `Admin` role
- **Validation:** `fullName` (2–100 chars), `email` (valid email), `password` (8–128 chars), `role` (`"User"` | `"Admin"`)
- **Audit Log:** `ADMIN_USER_CREATED`

**Request Body (`AdminCreateUserRequest`)**

```json
{
  "fullName": "Jane Doe",
  "email": "jane@example.com",
  "password": "StrongPassword123!",
  "role": "User",
  "isActive": true
}
```

**Response `201 Created`:** `UserResponse` (Header `Location: /admin/users/{id}`)
**Errors:** `400`, `401`, `403`, `409 Conflict` (duplicate email).

---

### 6.6 Update User (Full Update)

- **Endpoint:** `PUT /admin/users/{userId}`
- **Auth:** JWT + `Admin` role
- **Behavior:** Updates `fullName`, `email`, `role`, `isActive`, and optionally resets password when `newPassword` is provided. Admins cannot deactivate their own account (`400`).
- **Audit Log:** `ADMIN_USER_UPDATED`

**Request Body (`AdminUpdateUserRequest`)**

```json
{
  "fullName": "Jane Smith",
  "email": "jane.smith@example.com",
  "role": "Admin",
  "isActive": true,
  "newPassword": "OptionalNewPassword123!"
}
```

**Response `200 OK`:** `UserResponse`
**Errors:** `400`, `401`, `403`, `404`, `409 Conflict` (email already used by another user).

---

### 6.7 Activate / Deactivate User

- **Endpoint:** `PATCH /admin/users/{userId}/status`
- **Auth:** JWT + `Admin` role
- **Behavior:** Deactivating a user also revokes their refresh token. Admins cannot deactivate their own account (`400`).
- **Audit Log:** `USER_STATUS_UPDATED`

**Request Body**

```json
{
  "isActive": false
}
```

**Response `200 OK`:** `UserResponse`

---

### 6.8 Delete User

- **Endpoint:** `DELETE /admin/users/{userId}`
- **Auth:** JWT + `Admin` role
- **Behavior:** Deletes the user, cascades their `BioDatas`/`EducationItems`, and deletes their stored images from `www/images/{userId}/`. Admins cannot delete their own account (`400`).
- **Audit Log:** `USER_DELETED`
- **Response:** `204 No Content`

---

### 6.9 List All Bio-Data Profiles

- **Endpoint:** `GET /admin/biodata`
- **Auth:** JWT + `Admin` role
- **Query Params (optional):** `page` (default `1`), `per_page` (default `10`, max `100`), `gender` (`male`/`female`), `user_id` (int), `is_public` (bool)
- **Response `200 OK`:** `AdminBioDataListResponse` (paginated list of `AdminBioDataResponse`, which includes `userId`)

---

### 6.10 Get Bio-Data by ID

- **Endpoint:** `GET /admin/biodata/{bioDataId}`
- **Auth:** JWT + `Admin` role
- **Response `200 OK`:** `AdminBioDataResponse`

---

### 6.11 Create Bio-Data for Any User

- **Endpoint:** `POST /admin/biodata`
- **Auth:** JWT + `Admin` role
- **Audit Log:** `ADMIN_BIODATA_CREATED`

**Request Body (`AdminCreateBioDataRequest`)**

```json
{
  "userId": 2,
  "gender": "female",
  "themeKey": "heritage-crimson",
  "personal": { "fullName": "Sample Bride" },
  "career": { "designation": "Product Designer" },
  "education": [],
  "family": { "siblings": [] },
  "contact": {},
  "partnerPreferences": ""
}
```

**Response `201 Created`:** `AdminBioDataResponse` (Header `Location: /admin/biodata/{id}`)
**Errors:** `400`, `401`, `403`, `404` (owner user not found), `409 Conflict` (gender profile already exists for user).

---

### 6.12 Update Any Bio-Data

- **Endpoint:** `PUT /admin/biodata/{bioDataId}`
- **Auth:** JWT + `Admin` role
- **Audit Log:** `ADMIN_BIODATA_UPDATED`
- **Request Body:** Same fields as `PUT /api/biodata/{gender}` (excluding `gender`)
- **Response `200 OK`:** `AdminBioDataResponse`

---

### 6.13 Toggle Public Share for Any Bio-Data

- **Endpoint:** `PATCH /admin/biodata/{bioDataId}/share`
- **Auth:** JWT + `Admin` role
- **Audit Log:** `ADMIN_BIODATA_SHARE_TOGGLED`
- **Request Body:** `{ "isPublic": true }`
- **Response `200 OK`:** `ShareToggleResponse`

---

### 6.14 Upload / Replace Photo on Any Bio-Data

- **Endpoint:** `POST /admin/biodata/{bioDataId}/photos/{slot}`
- **Auth:** JWT + `Admin` role
- **Route Params:** `bioDataId` (int), `slot` (`passport` | `full-length`)
- **Content-Type:** `multipart/form-data` (`file`: JPG/PNG/WEBP, max 5 MB, magic bytes verified)
- **Storage:** Saved to `src/Portfolio.Web/www/images/{ownerUserId}/{gender}_{slot}_{guid}.{ext}`
- **Audit Log:** `ADMIN_BIODATA_PHOTO_UPDATED`
- **Response `200 OK`:** `PhotoUploadResponse`

---

### 6.15 Delete Photo from Any Bio-Data

- **Endpoint:** `DELETE /admin/biodata/{bioDataId}/photos/{slot}`
- **Auth:** JWT + `Admin` role
- **Audit Log:** `ADMIN_BIODATA_PHOTO_UPDATED`
- **Response:** `204 No Content`
- **Errors:** `400`, `401`, `403`, `404`.

---

### 6.16 Delete Any Bio-Data

- **Endpoint:** `DELETE /admin/biodata/{bioDataId}`
- **Auth:** JWT + `Admin` role
- **Audit Log:** `ADMIN_BIODATA_DELETED`
- **Behavior:** Deletes record and removes stored photos from `www/images/`.
- **Response:** `204 No Content`

---

### 6.17 Purge Old Audit Logs

- **Endpoint:** `DELETE /admin/audit-logs?older_than_days=90`
- **Auth:** JWT + `Admin` role
- **Query Param:** `older_than_days` (int, default `90`, min `1`)
- **Audit Log:** `AUDIT_LOGS_PURGED`

**Response `200 OK`**

```json
{
  "deletedCount": 42,
  "olderThanDays": 90
}
```

---

## 7. Matrimonial Bio-Data APIs

> **Isolation Rule:** Every `/api/biodata` endpoint is scoped strictly to the authenticated user's `UserId` from the JWT token (prevents IDOR). Each user can store **1 Groom (`male`) + 1 Bride (`female`)** profile.
>
> **Guest Mode:** Non-logged-in users keep temporary drafts in browser `localStorage` (`temp_biodata_male`, `temp_biodata_female`) and call `POST /api/biodata/sync-temp` right after login.
>
> **Photo Storage Rule:** Image bytes are **never** stored in the database. Files are stored on disk at `src/Portfolio.Web/www/images/{userId}/{gender}_{slot}_{guid}.{ext}` and served at `/images/{userId}/{fileName}`. Only the relative URL string is stored in the DB. Inline `data:` Base64 URIs sent in `PUT` or `sync-temp` are ignored.

### Valid Values

- `gender`: `"male"` | `"female"`
- `themeKey`: `"royal-navy"` *(default)* | `"heritage-crimson"` | `"emerald-gold"`
- `slot`: `"passport"` | `"full-length"`
- Photo constraints: max **5 MB**, allowed extensions `.jpg`, `.jpeg`, `.png`, `.webp`, matching MIME types, **magic-byte signature verified**

---

### 7.1 Get All Bio-Data Profiles (Current User)

- **Endpoint:** `GET /api/biodata`
- **Auth:** JWT Bearer required

**Response `200 OK` (`BioDataResponse[]`)**

```json
[
  {
    "id": 1,
    "gender": "male",
    "themeKey": "royal-navy",
    "photoUrl": "/images/2/male_passport_9f3c...png",
    "secondaryPhotoUrl": "",
    "personal": {
      "fullName": "Praveen Kumar",
      "dob": "10th December 1999",
      "birthTime": "06:45 AM",
      "birthPlace": "Jhansi / Lucknow, Uttar Pradesh",
      "height": "5 ft 9 in (175 cm)",
      "complexion": "Fair",
      "religion": "Hindu",
      "caste": "Hindu (Open to suitable matches)",
      "gotra": "Kashyap (Self Gotra)",
      "manglikStatus": "Non-Manglik",
      "motherTongue": "Hindi",
      "diet": "Strictly Vegetarian",
      "habits": "Non-Smoker, Non-Drinker (Teetotaler)"
    },
    "career": {
      "designation": "Software Development Engineer I (SDE I)",
      "currentOrganization": "Momentum Pvt. Ltd.",
      "currentLocation": "Noida, Uttar Pradesh (Delhi NCR)"
    },
    "education": [
      {
        "degree": "B.Tech in Computer Science & Engineering",
        "institution": "Bundelkhand University",
        "year": "2017 - 2021",
        "score": "CGPA: 7.5 / 10.0"
      }
    ],
    "family": {
      "fatherName": "VP Singh",
      "fatherOccupation": "Business Executive",
      "motherName": "",
      "motherOccupation": "Homemaker",
      "siblings": ["1 Elder Brother - Married, Software Engineer"],
      "familyType": "Close-knit Family",
      "values": "Deeply rooted in cultural traditions with a modern outlook",
      "nativePlace": "Uttar Pradesh"
    },
    "contact": {
      "currentResidence": "Noida, Uttar Pradesh",
      "permanentAddress": "Noida, Uttar Pradesh",
      "selfPhone": "+91 800-524-1110",
      "familyPhone": "+91 800-524-1110",
      "email": "praveen991210@gmail.com"
    },
    "partnerPreferences": "Looking for an educated, understanding, and family-oriented partner.",
    "isPublic": false,
    "shareSlug": null,
    "updatedAtUtc": "2026-12-19T13:20:00+00:00"
  }
]
```

**Errors:** `401 Unauthorized`.

---

### 7.2 Get Bio-Data by Gender

- **Endpoint:** `GET /api/biodata/{gender}`
- **Auth:** JWT Bearer required
- **Route Param:** `gender` (`male` | `female`)
- **Response `200 OK`:** Single `BioDataResponse` object (same shape as item in 7.1)
- **Errors:** `400` (invalid gender), `401`, `404` (profile not created yet).

---

### 7.3 Create or Update (Upsert) Bio-Data

- **Endpoint:** `PUT /api/biodata/{gender}`
- **Auth:** JWT Bearer required
- **Route Param:** `gender` (`male` | `female`)
- **Audit Log:** `BIODATA_UPSERTED`
- **Behavior:**
  - Replaces the `education` array (ignoring entries where both `degree` and `institution` are blank).
  - Ignores `photoUrl` / `secondaryPhotoUrl` if they start with `data:` (Base64).
  - Invalid/unknown `themeKey` falls back to `"royal-navy"`.

**Request Body (`BioDataUpsertEndpointRequest`)**

```json
{
  "gender": "male",
  "themeKey": "royal-navy",
  "photoUrl": "/images/2/male_passport_9f3c...png",
  "secondaryPhotoUrl": "",
  "personal": {
    "fullName": "Praveen Kumar",
    "dob": "10th December 1999",
    "birthTime": "06:45 AM",
    "birthPlace": "Jhansi / Lucknow, Uttar Pradesh",
    "height": "5 ft 9 in (175 cm)",
    "complexion": "Fair",
    "religion": "Hindu",
    "caste": "Hindu (Open to suitable matches)",
    "gotra": "Kashyap (Self Gotra)",
    "manglikStatus": "Non-Manglik",
    "motherTongue": "Hindi",
    "diet": "Strictly Vegetarian",
    "habits": "Non-Smoker, Non-Drinker (Teetotaler)"
  },
  "career": {
    "designation": "Software Development Engineer I (SDE I)",
    "currentOrganization": "Momentum Pvt. Ltd.",
    "currentLocation": "Noida, Uttar Pradesh (Delhi NCR)"
  },
  "education": [
    {
      "degree": "B.Tech in Computer Science & Engineering",
      "institution": "Bundelkhand University",
      "year": "2017 - 2021",
      "score": "CGPA: 7.5 / 10.0"
    }
  ],
  "family": {
    "fatherName": "VP Singh",
    "fatherOccupation": "Business Executive",
    "motherName": "",
    "motherOccupation": "Homemaker",
    "siblings": ["1 Elder Brother - Married, Software Engineer"],
    "familyType": "Close-knit Family",
    "values": "Deeply rooted in cultural traditions with a modern outlook",
    "nativePlace": "Uttar Pradesh"
  },
  "contact": {
    "currentResidence": "Noida, Uttar Pradesh",
    "permanentAddress": "Noida, Uttar Pradesh",
    "selfPhone": "+91 800-524-1110",
    "familyPhone": "+91 800-524-1110",
    "email": "praveen991210@gmail.com"
  },
  "partnerPreferences": "Looking for an educated, understanding, and family-oriented partner."
}
```

**Response `200 OK`:** Updated `BioDataResponse`.
**Errors:** `400` (invalid gender), `401`.

---

### 7.4 Sync Guest `localStorage` Drafts After Login

- **Endpoint:** `POST /api/biodata/sync-temp`
- **Auth:** JWT Bearer required
- **Audit Log:** `BIODATA_TEMP_SYNCED` (when at least one draft is imported/updated)
- **Behavior:**
  - `overwriteExisting: false` → only inserts missing genders; existing saved DB profiles are untouched.
  - `overwriteExisting: true` → replaces existing saved DB profile(s) with the submitted draft(s).

**Request Body (`SyncTempBioDataRequest`)**

```json
{
  "male": {
    "themeKey": "royal-navy",
    "personal": { "fullName": "Guest Groom Draft" },
    "career": { "designation": "Engineer" },
    "education": [],
    "family": { "siblings": [] },
    "contact": {},
    "partnerPreferences": ""
  },
  "female": null,
  "overwriteExisting": false
}
```

**Response `200 OK`:** `BioDataResponse[]` (all saved profiles for the current user).
**Errors:** `401`.

---

### 7.5 Delete Bio-Data Profile

- **Endpoint:** `DELETE /api/biodata/{gender}`
- **Auth:** JWT Bearer required
- **Route Param:** `gender` (`male` | `female`)
- **Behavior:** Deletes the DB record, cascades `EducationItems`, and deletes associated image files from `www/images/{userId}/`.
- **Audit Log:** `BIODATA_DELETED`
- **Response:** `204 No Content`
- **Errors:** `400` (invalid gender), `401`, `404` (not found).

---

### 7.6 Toggle Public Share Link

- **Endpoint:** `PATCH /api/biodata/{gender}/share`
- **Auth:** JWT Bearer required
- **Route Param:** `gender` (`male` | `female`)
- **Behavior:** Generates a unique `shareSlug` (e.g. `male-a1b2c3d4e5`) the first time `isPublic` is set to `true`. Setting `isPublic: false` hides the public link while preserving the slug for re-enabling.
- **Audit Log:** `BIODATA_SHARE_TOGGLED`

**Request Body (`ShareToggleRequest`)**

```json
{
  "isPublic": true
}
```

**Response `200 OK` (`ShareToggleResponse`)**

```json
{
  "isPublic": true,
  "shareSlug": "male-a1b2c3d4e5"
}
```

**Errors:** `400` (invalid gender), `401`, `404`.

---

### 7.7 Upload Bio-Data Photo

- **Endpoint:** `POST /api/biodata/{gender}/photos/{slot}`
- **Auth:** JWT Bearer required
- **Route Params:**
  - `gender`: `male` | `female`
  - `slot`: `passport` | `full-length`
- **Content-Type:** `multipart/form-data`
- **Form Field:** `file` (JPG, PNG, or WEBP; max **5 MB**; verified via magic bytes)
- **Behavior:**
  - Saves file to `src/Portfolio.Web/www/images/{userId}/{gender}_{slot}_{guid}.{ext}`.
  - Creates the `BioData` row automatically if it does not exist yet.
  - Updates `photoUrl` (`passport`) or `secondaryPhotoUrl` (`full-length`).
  - Deletes the previously stored image file for that slot (if any).
- **Audit Log:** `BIODATA_PHOTO_UPLOADED`

**Response `200 OK` (`PhotoUploadResponse`)**

```json
{
  "slot": "passport",
  "url": "/images/2/male_passport_9f3c1e7a2b4d4a6ea123456789abcdef.png"
}
```

**Errors:** `400` (missing file, > 5 MB, invalid extension/MIME/magic bytes, invalid gender/slot), `401`.

---

### 7.8 Delete Bio-Data Photo

- **Endpoint:** `DELETE /api/biodata/{gender}/photos/{slot}`
- **Auth:** JWT Bearer required
- **Route Params:** `gender` (`male` | `female`), `slot` (`passport` | `full-length`)
- **Behavior:** Deletes the image file from `www/images/{userId}/` and clears `photoUrl` / `secondaryPhotoUrl` in DB.
- **Audit Log:** `BIODATA_PHOTO_DELETED`
- **Response:** `204 No Content`
- **Errors:** `400`, `401`, `404`.

---

## 8. Public Bio-Data API

### 8.1 View Shared Bio-Data (Read-Only)

- **Endpoint:** `GET /api/public/share/{slug}`
- **Auth:** Public (`AllowAnonymous`)
- **Behavior:** Returns the profile **only if** `isPublic == true`. Never exposes `userId`.
- **Response `200 OK`:** `BioDataResponse`
- **Errors:** `404 Not Found` (slug does not exist or `isPublic == false`).

---

## 9. Contributors APIs

> Existing sample Clean Architecture endpoints. All mutating calls (`POST`, `PUT`, `DELETE`) are automatically audited as `HTTP_REQUEST` in `AuditLogs`.

### 9.1 List Contributors

- **Endpoint:** `GET /Contributors`
- **Auth:** Public
- **Query Params:** `page` (default `1`), `per_page` (default `10`, max `100`)
- **Response Headers:** `Link` header with pagination links (`first`, `prev`, `next`, `last`) when applicable.

**Response `200 OK` (`ContributorListResponse`)**

```json
{
  "items": [
    {
      "id": 1,
      "name": "Ardalis",
      "phoneNumber": "Unknown"
    }
  ],
  "page": 1,
  "perPage": 10,
  "totalCount": 27,
  "totalPages": 3
}
```

---

### 9.2 Get Contributor by ID

- **Endpoint:** `GET /Contributors/{contributorId}`
- **Auth:** Public
- **Response `200 OK` (`ContributorRecord`)**

```json
{
  "id": 1,
  "name": "Ardalis",
  "phoneNumber": "Unknown"
}
```

- **Errors:** `400`, `404`.

---

### 9.3 Create Contributor

- **Endpoint:** `POST /Contributors`
- **Auth:** Public
- **Validation:** `name` required, 2–100 chars; `phoneNumber` optional

**Request Body (`CreateContributorRequest`)**

```json
{
  "name": "John Doe",
  "phoneNumber": "1234567890"
}
```

**Response `201 Created` (`CreateContributorResponse`)** — Header `Location: /Contributors/28`

```json
{
  "id": 28,
  "name": "John Doe"
}
```

---

### 9.4 Update Contributor

- **Endpoint:** `PUT /Contributors/{contributorId}`
- **Auth:** Public

**Request Body (`UpdateContributorRequest`)**

```json
{
  "id": 3,
  "name": "Updated Name"
}
```

**Response `200 OK` (`UpdateContributorResponse`)**

```json
{
  "contributor": {
    "id": 3,
    "name": "Updated Name",
    "phoneNumber": ""
  }
}
```

- **Errors:** `400`, `404`.

---

### 9.5 Delete Contributor

- **Endpoint:** `DELETE /Contributors/{contributorId}`
- **Auth:** Public
- **Response:** `204 No Content`
- **Errors:** `400`, `404`.

---

## 10. DTO & Value Object Reference

| DTO Name | Namespace | Fields |
| :--- | :--- | :--- |
| `RegisterRequest` | `Portfolio.Web.Auth` | `fullName`, `email`, `password` |
| `LoginRequest` | `Portfolio.Web.Auth` | `email`, `password` |
| `RefreshRequest` | `Portfolio.Web.Auth` | `refreshToken` |
| `AuthResponse` | `Portfolio.Web.Auth` | `userId`, `fullName`, `email`, `role`, `accessToken`, `refreshToken`, `accessTokenExpiresAtUtc` |
| `UserResponse` | `Portfolio.Web.Auth` | `id`, `fullName`, `email`, `role`, `isActive`, `createdAtUtc` |
| `UserListResponse` | `Portfolio.Web.Admin` | `items: UserResponse[]`, `page`, `perPage`, `totalCount`, `totalPages` |
| `AdminCreateUserRequest` | `Portfolio.Web.Admin` | `fullName`, `email`, `password`, `role`, `isActive` |
| `AdminUpdateUserRequest` | `Portfolio.Web.Admin` | `userId` (route), `fullName`, `email`, `role`, `isActive`, `newPassword` |
| `UpdateUserRoleRequest` | `Portfolio.Web.Admin` | `userId` (route), `role` |
| `UpdateUserStatusRequest` | `Portfolio.Web.Admin` | `userId` (route), `isActive` |
| `AdminBioDataResponse` | `Portfolio.Web.Admin` | `id`, `userId`, `gender`, `themeKey`, `photoUrl`, `secondaryPhotoUrl`, `personal`, `career`, `education[]`, `family`, `contact`, `partnerPreferences`, `isPublic`, `shareSlug`, `updatedAtUtc` |
| `AdminBioDataListResponse` | `Portfolio.Web.Admin` | `items: AdminBioDataResponse[]`, `page`, `perPage`, `totalCount`, `totalPages` |
| `AdminCreateBioDataRequest` | `Portfolio.Web.Admin` | `userId`, `gender`, `themeKey`, `photoUrl`, `secondaryPhotoUrl`, `personal`, `career`, `education[]`, `family`, `contact`, `partnerPreferences` |
| `AdminUpdateBioDataRequest` | `Portfolio.Web.Admin` | `bioDataId` (route), `themeKey`, `photoUrl`, `secondaryPhotoUrl`, `personal`, `career`, `education[]`, `family`, `contact`, `partnerPreferences` |
| `PurgeAuditLogsResponse` | `Portfolio.Web.Admin` | `deletedCount`, `olderThanDays` |
| `AuditLogResponse` | `Portfolio.Web.Admin` | `id`, `userId`, `userEmail`, `userRole`, `action`, `entityName`, `entityId`, `httpMethod`, `path`, `statusCode`, `ipAddress`, `userAgent`, `traceId`, `isSuccess`, `details`, `createdAtUtc` |
| `AuditLogListResponse` | `Portfolio.Web.Admin` | `items: AuditLogResponse[]`, `page`, `perPage`, `totalCount`, `totalPages` |
| `BioDataUpsertRequest` | `Portfolio.Web.BioData` | `gender`, `themeKey`, `photoUrl`, `secondaryPhotoUrl`, `personal`, `career`, `education[]`, `family`, `contact`, `partnerPreferences` |
| `SyncTempBioDataRequest` | `Portfolio.Web.BioData` | `male`, `female`, `overwriteExisting` |
| `ShareToggleRequest` | `Portfolio.Web.BioData` | `isPublic` |
| `ShareToggleResponse` | `Portfolio.Web.BioData` | `isPublic`, `shareSlug` |
| `PhotoUploadResponse` | `Portfolio.Web.BioData` | `slot`, `url` |
| `BioDataResponse` | `Portfolio.Web.BioData` | `id`, `gender`, `themeKey`, `photoUrl`, `secondaryPhotoUrl`, `personal`, `career`, `education[]`, `family`, `contact`, `partnerPreferences`, `isPublic`, `shareSlug`, `updatedAtUtc` |
| `EducationItemDto` | `Portfolio.UseCases.BioData` | `degree`, `institution`, `year`, `score` |
| `PersonalInfo` | `Portfolio.Core.BioDataAggregate` | `fullName`, `dob`, `birthTime`, `birthPlace`, `height`, `complexion`, `religion`, `caste`, `gotra`, `manglikStatus`, `motherTongue`, `diet`, `habits` |
| `CareerInfo` | `Portfolio.Core.BioDataAggregate` | `designation`, `currentOrganization`, `currentLocation` |
| `FamilyInfo` | `Portfolio.Core.BioDataAggregate` | `fatherName`, `fatherOccupation`, `motherName`, `motherOccupation`, `siblings[]`, `familyType`, `values`, `nativePlace` |
| `ContactInfo` | `Portfolio.Core.BioDataAggregate` | `currentResidence`, `permanentAddress`, `selfPhone`, `familyPhone`, `email` |
| `ContributorRecord` | `Portfolio.Web.Contributors` | `id`, `name`, `phoneNumber` |
| `ContributorListResponse` | `Portfolio.Web.Contributors` | `items: ContributorRecord[]`, `page`, `perPage`, `totalCount`, `totalPages` |

---

## 11. Audit Log Actions Reference

| Action Constant | Trigger |
| :--- | :--- |
| `AUTH_REGISTER` | New user registered |
| `AUTH_REGISTER_FAILED` | Duplicate email registration attempt |
| `AUTH_LOGIN` | Successful login |
| `AUTH_LOGIN_FAILED` | Invalid password / unknown or inactive user |
| `AUTH_TOKEN_REFRESH` | Refresh token rotated successfully |
| `AUTH_TOKEN_REFRESH_FAILED` | Invalid / expired / reused refresh token |
| `AUTH_LOGOUT` | Refresh token revoked |
| `USER_ROLE_UPDATED` | Admin changed a user's role |
| `ACCESS_DENIED` | Authenticated user hit a forbidden resource (`403`) |
| `HTTP_REQUEST` | Other mutating requests (`POST`/`PUT`/`PATCH`/`DELETE`) outside `/auth`, `/api/biodata`, and `/admin` |
| `UNHANDLED_EXCEPTION` | Exception caught by `GlobalExceptionHandler` |
| `BIODATA_UPSERTED` | Bio-data profile created or updated |
| `BIODATA_TEMP_SYNCED` | Guest `localStorage` draft(s) imported after login |
| `BIODATA_DELETED` | Bio-data profile and photos deleted |
| `BIODATA_SHARE_TOGGLED` | Public share link toggled on/off |
| `BIODATA_PHOTO_UPLOADED` | Photo uploaded to `www/images/{userId}/` |
| `BIODATA_PHOTO_DELETED` | Photo deleted from `www/images/{userId}/` |
| `USER_STATUS_UPDATED` | Admin activated or deactivated a user |
| `USER_DELETED` | Admin deleted a user and their bio-data/photos |
| `ADMIN_USER_CREATED` | Admin created a new user |
| `ADMIN_USER_UPDATED` | Admin updated a user's details, role, status, or password |
| `ADMIN_BIODATA_CREATED` | Admin created a bio-data profile for a user |
| `ADMIN_BIODATA_UPDATED` | Admin updated another user's bio-data profile |
| `ADMIN_BIODATA_DELETED` | Admin deleted another user's bio-data profile |
| `ADMIN_BIODATA_SHARE_TOGGLED` | Admin toggled public share for a bio-data profile |
| `ADMIN_BIODATA_PHOTO_UPDATED` | Admin uploaded or deleted a photo on any bio-data profile |
| `AUDIT_LOGS_PURGED` | Admin purged audit logs older than retention days |

*(Plaintext passwords, password hashes, JWT access tokens, and refresh tokens are never logged.)*

---

## 12. Frontend TypeScript Interfaces

```ts
export type Gender = 'male' | 'female';
export type ThemeKey = 'royal-navy' | 'heritage-crimson' | 'emerald-gold';
export type PhotoSlot = 'passport' | 'full-length';
export type UserRole = 'User' | 'Admin';

export interface PagedResult<T> {
  items: T[];
  page: number;
  perPage: number;
  totalCount: number;
  totalPages: number;
}

export interface AuthResponse {
  userId: number;
  fullName: string;
  email: string;
  role: UserRole;
  accessToken: string;
  refreshToken: string;
  accessTokenExpiresAtUtc: string;
}

export interface UserResponse {
  id: number;
  fullName: string;
  email: string;
  role: UserRole;
  isActive: boolean;
  createdAtUtc: string;
}

export interface AuditLogResponse {
  id: number;
  userId: number | null;
  userEmail: string | null;
  userRole: string | null;
  action: string;
  entityName: string | null;
  entityId: string | null;
  httpMethod: string | null;
  path: string | null;
  statusCode: number | null;
  ipAddress: string | null;
  userAgent: string | null;
  traceId: string | null;
  isSuccess: boolean;
  details: string | null;
  createdAtUtc: string;
}

export interface PersonalInfo {
  fullName: string;
  dob: string;
  birthTime: string;
  birthPlace: string;
  height: string;
  complexion: string;
  religion: string;
  caste: string;
  gotra: string;
  manglikStatus: string;
  motherTongue: string;
  diet: string;
  habits: string;
}

export interface CareerInfo {
  designation: string;
  currentOrganization: string;
  currentLocation: string;
}

export interface EducationItemDto {
  degree: string;
  institution: string;
  year: string;
  score: string;
}

export interface FamilyInfo {
  fatherName: string;
  fatherOccupation: string;
  motherName: string;
  motherOccupation: string;
  siblings: string[];
  familyType: string;
  values: string;
  nativePlace: string;
}

export interface ContactInfo {
  currentResidence: string;
  permanentAddress: string;
  selfPhone: string;
  familyPhone: string;
  email: string;
}

export interface BioDataUpsertRequest {
  gender?: Gender;
  themeKey?: ThemeKey;
  photoUrl?: string;
  secondaryPhotoUrl?: string;
  personal?: PersonalInfo;
  career?: CareerInfo;
  education?: EducationItemDto[];
  family?: FamilyInfo;
  contact?: ContactInfo;
  partnerPreferences?: string;
}

export interface BioDataResponse {
  id: number;
  gender: Gender;
  themeKey: ThemeKey;
  photoUrl: string;
  secondaryPhotoUrl: string;
  personal: PersonalInfo;
  career: CareerInfo;
  education: EducationItemDto[];
  family: FamilyInfo;
  contact: ContactInfo;
  partnerPreferences: string;
  isPublic: boolean;
  shareSlug: string | null;
  updatedAtUtc: string;
}

export interface SyncTempBioDataRequest {
  male: BioDataUpsertRequest | null;
  female: BioDataUpsertRequest | null;
  overwriteExisting?: boolean;
}

export interface ShareToggleResponse {
  isPublic: boolean;
  shareSlug: string | null;
}

export interface PhotoUploadResponse {
  slot: PhotoSlot;
  url: string;
}

export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

export interface AdminCreateUserRequest {
  fullName: string;
  email: string;
  password: string;
  role: UserRole;
  isActive?: boolean;
}

export interface AdminUpdateUserRequest {
  fullName: string;
  email: string;
  role: UserRole;
  isActive: boolean;
  newPassword?: string | null;
}

export interface AdminBioDataResponse extends BioDataResponse {
  userId: number;
}

export interface AdminCreateBioDataRequest extends BioDataUpsertRequest {
  userId: number;
  gender: Gender;
}

export interface PurgeAuditLogsResponse {
  deletedCount: number;
  olderThanDays: number;
}
```
