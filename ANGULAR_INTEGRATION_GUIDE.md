# Angular Integration Guide

## API origin and transport

Development API origins: `http://localhost:5175` and `https://localhost:7205`. Swagger is served at `/swagger` in Development. Configure Angular's environment `apiBaseUrl` to the origin, without `/api` appended. The API allows only configured `Cors:AllowedOrigins`; default is `http://localhost:4200`.

## Authentication flow

1. `POST /api/v1/auth/register` with `{ "email": "person@example.com", "password": "..." }`.
2. `POST /api/v1/auth/login` with the same shape.
3. Store the access token only in the Angular app's chosen protected token mechanism. Keep the refresh token protected; never log either token.
4. Send `Authorization: Bearer <accessToken>` for protected calls.
5. On an access-token 401, call `POST /api/v1/auth/refresh` with `{ "refreshToken": "..." }`. Replace both tokens with the response because refresh tokens rotate. Do not retry the same refresh token.
6. Call `POST /api/v1/auth/revoke` on logout, then clear local tokens. `GET /api/v1/auth/me` returns current identity and roles.

Authentication response shape:

```json
{
  "accessToken": "<opaque-to-client JWT>",
  "accessTokenExpiresAtUtc": "2026-12-30T12:00:00Z",
  "refreshToken": "<store securely>",
  "refreshTokenExpiresAtUtc": "2027-01-13T11:45:00Z",
  "userId": "<identity id>",
  "email": "person@example.com"
}
```

Access and refresh tokens must never be put in URLs. Password reset uses `POST /api/v1/auth/forgot-password` and `POST /api/v1/auth/reset-password`; both reset-request outcomes have the same response to avoid account discovery. The emailed reset link places the short-lived, single-use Identity token and email in the URL fragment (`#email=...&token=...`), which browsers do not send to the web server. Read the fragment, POST it over HTTPS, then clear it immediately with `history.replaceState`; do not persist it in storage or analytics.

## Candidate profile and ownership

Candidate profile endpoints are authenticated and use the JWT user ID for ownership. Create a profile with `POST /api/v1/candidates`; retrieve your profile with `GET /api/v1/candidates/me`. The returned profile `id` is `candidateId` for skills, resumes, matches, applications, interviews, dashboard, notifications and alerts. Supplying a different user's candidate ID returns 403 (or 404 for a missing resource).

Profile operations: `GET /api/v1/candidates` supports search/location/experience/salary and pagination; `GET /api/v1/candidates/{id}`, `PUT /api/v1/candidates/{id}`, and `DELETE /api/v1/candidates/{id}`. Delete is soft; normal profile/matching queries hide the profile while history remains in the database.

## Endpoint index

### Authentication

- `POST /api/v1/auth/register`, `/login`, `/refresh`, `/revoke`
- `GET /api/v1/auth/me` (bearer)
- `POST /api/v1/auth/change-password` (bearer), `/forgot-password`, `/reset-password`

### Candidates, skills and resumes

- Candidate routes above.
- `GET /api/v1/skills?search=...` (public). Admin: `POST/PUT/DELETE /api/v1/skills[/{id}]`.
- Owner skills: `GET/POST /api/v1/candidates/{candidateId}/skills`, `PUT/DELETE /api/v1/candidates/{candidateId}/skills/{linkId}`.
- Resumes: `GET/POST /api/v1/candidates/{candidateId}/resumes`; `GET .../{resumeId}/download`; `PUT .../{resumeId}/default`; `DELETE .../{resumeId}`. Upload uses `multipart/form-data`, field `file`, optional query `makeDefault=true`. Only PDF and DOCX, maximum 10 MB.

### Jobs and matching

- Public: `GET /api/v1/jobs` (filters: `search`, `companyId`, `location`, `maximumExperience`, `minimumSalary`, `maximumSalary`, `workMode`, `skill`, `pageNumber`, `pageSize`), `GET /api/v1/jobs/{id}`, `GET /api/v1/companies`.
- Admin: `POST/PUT /api/v1/jobs[/{id}]`, `DELETE /api/v1/jobs/{id}` (archive), company create/deactivate, `GET /api/v1/jobs/sources`, `POST /api/v1/jobs/sources/{provider}/ingest`.
- Owner matching: `POST /api/v1/candidates/{candidateId}/matches/{jobId}` and `GET /api/v1/candidates/{candidateId}/matches/recommended?pageNumber=1&pageSize=20`.

### Applications, interviews, dashboard and notifications

- Applications: `GET/POST /api/v1/candidates/{candidateId}/applications?status=Applied`; `PATCH .../{applicationId}/status`.
- Interview sessions: `GET/POST /api/v1/candidates/{candidateId}/interviews`; `POST .../{sessionId}/answers`; `POST .../{sessionId}/answers/{answerId}/evaluate` (stores AI feedback on that answer).
- Dashboard: `GET /api/v1/candidates/{candidateId}/dashboard`.
- Notifications: `GET .../notifications?unreadOnly=true`, `GET .../notifications/unread-count`, `PUT .../{notificationId}/read`, `PUT .../notifications/read-all`.
- Job alerts: `GET/POST /api/v1/candidates/{candidateId}/job-alerts`; `DELETE .../{alertId}`.

### AI assistance

Authenticated `POST /api/v1/ai/{operation}` where operation is one of `resume-analysis`, `job-description-analysis`, `matching-explanation`, `resume-improvement`, `resume-tailoring`, `cover-letter`, `interview-questions`, `answer-evaluation`, or `skill-gap-analysis`.

Request: `{ "content": "...", "context": "optional job or candidate context" }`. Response: `{ "operation": "...", "result": "...", "isMock": false }`. AI uses a configured OpenAI model or returns 503 if no API key is available. The local mock returns `isMock: true`. Avoid sending resume content unless the user explicitly initiates that feature.

## Pagination, validation and errors

Paged candidate/job/match endpoints use `{ "items": [], "pageNumber": 1, "pageSize": 20, "totalRecords": 0, "totalPages": 0 }`.

Validation errors use ASP.NET Core ProblemDetails, commonly HTTP 400. Other expected statuses include 401 unauthenticated, 403 ownership/role denied, 404 missing resource, 409 duplicate/conflict and 503 unavailable external provider. Example:

```json
{
  "type": "about:blank",
  "title": "Conflict",
  "status": 409,
  "detail": "An application already exists for this job.",
  "instance": "/api/v1/candidates/12/applications"
}
```

## Request examples

```http
POST /api/v1/auth/login
Content-Type: application/json

{ "email": "person@example.com", "password": "<password>" }
```

```http
POST /api/v1/candidates/12/applications
Authorization: Bearer <accessToken>
Content-Type: application/json

{ "jobId": 42, "status": 2, "source": "Platform", "resumeId": 8, "notes": "Applied through company site" }
```

Use Swagger for the authoritative request DTO constraints and enum values. Do not assume a successful response means external job portal submission occurred; application tracking records user-entered/platform-supported events only.

## Unified recruitment inbox

Use the routes and filters in the “Unified recruitment inbox” section of [BACKEND_API_REFERENCE.md](BACKEND_API_REFERENCE.md). First call `GET /api/v1/integrations` and `GET /api/v1/integrations/accounts`. Show a provider as connected only when the user's account response says `Connected`. Gmail connect returns an authorization URL; navigate the browser to it and let the registered callback complete OAuth. The callback does not return provider tokens.

Inbox rows expose provider, company name/verified logo URL when available, recruiter, subject, preview, received time, read/star/archive flags, category, linked job/application IDs and a pending-follow-up indicator. Use `GET /api/v1/inbox/conversations/{id}` for the chronological thread and attachment metadata. Gmail and WhatsApp media download through the owner-authorized API proxy; Angular never receives provider tokens or temporary media URLs.

Filters include provider (`Gmail`, `WhatsApp`, `LinkedIn`, `NaukriEmail`), category (`InterviewInvitation`, `InterviewConfirmation`, `Assessment`, `RecruiterContact`, `JobOpportunity`, `ApplicationUpdate`, `Offer`, `Rejection`, `FollowUpRequired`, `General`), unread, starred, follow-up, archived, search, page and sort. Standard conversation state-changing calls are `PUT`; follow-up cancellation uses `DELETE` and is a soft state change. Replies require a user action; AI suggestions are drafts only. An unavailable LinkedIn capability must render as unavailable, not connected.

Only the explicitly configured WhatsApp business-owner identity can connect the configured Cloud API number. The browser never receives the system-user access token. Naukri is a Gmail-derived category after sender-domain and message evidence checks.

Company corrections use `PUT /api/v1/inbox/conversations/{id}/company` with `{ "companyId": 123 }`; send `null` to clear the association. Application association is a separate operation. Manual Gmail sync returns 202 once queued; refresh account status and inbox data while the worker processes it.
