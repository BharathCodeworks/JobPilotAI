# JobPilotAI Backend Setup

## Requirements

- .NET 8 SDK
- SQL Server LocalDB (Windows) or a compatible SQL Server connection string
- NuGet access for the PDF and DOCX parsing dependencies

## Local setup

From the repository root:

```powershell
dotnet restore JobPilotAI.sln
dotnet user-secrets init --project JobPilotAI/JobPilotAI.csproj
dotnet user-secrets set "Authentication:Jwt:Issuer" "JobPilotAI" --project JobPilotAI/JobPilotAI.csproj
dotnet user-secrets set "Authentication:Jwt:Audience" "JobPilotAI.Angular" --project JobPilotAI/JobPilotAI.csproj
dotnet user-secrets set "Authentication:Jwt:SigningKey" "<random secret at least 32 UTF-8 bytes>" --project JobPilotAI/JobPilotAI.csproj
dotnet user-secrets set "Ai:UseMock" "true" --project JobPilotAI/JobPilotAI.csproj
dotnet user-secrets set "JobSources:UseDevelopmentMock" "true" --project JobPilotAI/JobPilotAI.csproj
dotnet build JobPilotAI.sln
dotnet test JobPilotAI.sln
dotnet run --project JobPilotAI/JobPilotAI.csproj
```

Development Swagger is at `https://localhost:7205/swagger` (or `http://localhost:5175/swagger`). `JobPilotAI/appsettings.example.json` lists the supported configuration shape with placeholders. Do not copy placeholders into a deployed environment. `appsettings.json` only contains non-secret defaults.

For actual AI calls, set `Ai:UseMock` to `false` and set `OpenAI:ApiKey` as a user secret or `OpenAI__ApiKey` environment variable. Set `OpenAI:Model` to the model enabled for your account. The AI endpoints return HTTP 503 when a key is missing. The mock returns an explicitly marked development response and does not claim to analyze content.

Password reset email uses SMTP when `Email:Smtp:Host` is configured. Put SMTP username/password in user secrets or protected environment variables. In Development without SMTP, a `.eml` reset message is written under the local application data `JobPilotAI/DevEmailOutbox` directory. The reset endpoint always returns the same accepted response whether an account exists.

Angular CORS defaults to `http://localhost:4200`. Configure a specific allowed origin for each deployment through `Cors:AllowedOrigins`; do not use `*` for production.

## Database and migrations

The API does not apply migrations at startup. Existing migrations are preserved. This branch adds migrations for the backend MVP and inbox; production-readiness hardening adds a nullable refresh-token family key/index and restricts deletion of application status and interview answer history. Check the migration files under `JobPilotAI.Infrastructure/Persistence/Migrations` before planning deployment.

Review and generate SQL before applying anything:

```powershell
dotnet ef migrations script --project JobPilotAI.Infrastructure/JobPilotAI.Infrastructure.csproj --startup-project JobPilotAI/JobPilotAI.csproj --output phase1-to-backend-mvp.sql
```

Before any migration is applied, run the read-only diagnostics in [`DATABASE_MIGRATION_PREFLIGHT.sql`](DATABASE_MIGRATION_PREFLIGHT.sql) and review every result set. The script does not mutate data. Legacy candidate profiles with `UserId IS NULL` need an explicit, verified Identity account association; do not infer ownership from email alone. Resolve duplicate candidate-skill, candidate-job application, job-match, active user-profile, and default-resume rows deliberately while preserving history. The schema migration may narrow legacy text columns and adds unique indexes, so inspect the reported overlength/duplicate rows first. Never delete duplicate applications or history without a reviewed data-reconciliation plan.

Legacy candidate profiles added before account ownership have a null `UserId` and are intentionally not auto-associated. After confirming the matching Identity account, associate one explicitly before the user accesses that profile:

```sql
UPDATE CandidateProfiles
SET UserId = N'<AspNetUsers.Id>'
WHERE Id = <CandidateProfileId> AND UserId IS NULL;
```

Check that the email/account and candidate record match first. The filtered unique index rejects assigning one account to multiple active candidate profiles.

When reviewed and backed up, apply the migration manually:

```powershell
dotnet ef database update --project JobPilotAI.Infrastructure/JobPilotAI.Infrastructure.csproj --startup-project JobPilotAI/JobPilotAI.csproj
```

No migration was applied as part of this implementation.

For a production deployment, first review `dotnet ef migrations list` and the generated idempotent SQL against the target migration state. Take and verify a restorable database backup. Run the preflight SQL read-only; resolve and re-run it until no unreviewed duplicate, orphan, or truncation-risk rows remain. Apply only the reviewed script in a maintenance window, then verify migration history, row counts, foreign keys, and application-history visibility. Do not apply from API startup.

## Authorization setup

Registration assigns the `Candidate` role. Job/company/skill administration and job-source ingestion require the `Admin` role. No public self-service endpoint grants administrative privileges. Provision Admin users through your controlled deployment process and protect that process as privileged access.

## Files and resumes

PDF/DOCX files are stored outside the web root in a private local application data directory by default. Set `ResumeStorage:RootPath` to a protected persistent location in production. Back it up and restrict filesystem access. Downloads require an authenticated owner. Upload limit is 10 MB.

ASP.NET Core's default data-protection key storage is used for Identity reset tokens. Keep that key ring persistent across restarts and protect its directory on the deployment host.
Identity reset tokens expire after 30 minutes, are single-use, and are invalidated after password change/reset through refresh-token revocation. The reset link carries its values in the URL fragment so browsers do not send them in the HTTP request; the Angular client must clear the fragment promptly after reading it. Delivery failure is logged without including email contents or the token, and the request endpoint keeps the same response for unknown accounts and delivery failure.

## Unified recruitment inbox configuration

All providers are optional. The API starts with provider credentials absent. Set secrets using user secrets locally or protected environment variables in deployment. Do not put actual values in `appsettings.json`.

Generate and save an inbox AES-256-GCM key (keep it stable; rotating it makes saved provider tokens unreadable until reconnected):

```powershell
$key = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
dotnet user-secrets set "Inbox:EncryptionKey" $key --project JobPilotAI/JobPilotAI.csproj
Remove-Variable key
```

For Google Gmail, configure an OAuth web application, register the exact HTTPS redirect URI `https://localhost:7205/api/v1/integrations/gmail/callback`, then set `Inbox:Google:ClientId`, `Inbox:Google:ClientSecret`, and `Inbox:Google:RedirectUri`. Requested scopes are `gmail.modify` and `gmail.send`: reading/history and read/star/archive state plus sending explicit replies. Connect from an authenticated user session. Access/refresh tokens are encrypted before database storage. Gmail import uses a bounded initial query then Gmail history checkpoints. The provider account disconnect endpoint requests token revocation and clears encrypted token fields.

For WhatsApp, configure a Meta WhatsApp Business Cloud API phone number and system-user token. Set `Inbox:WhatsApp:BusinessAccountId`, `PhoneNumberId`, `AccessToken`, `VerifyToken`, `AppSecret`, `OwnerUserId`, and `GraphApiVersion` (default `v27.0`; check Meta's [Graph API version schedule](https://developers.facebook.com/docs/graph-api/changelog/versions/) before upgrading). Connection calls verify the phone-number ID and business display details with Meta before reporting Connected. `OwnerUserId` must be the Identity ID of the one user authorized to own this business inbox. The user calls `POST /api/v1/integrations/whatsapp/connect`; webhook messages for that phone number are ignored until that explicit connection exists. Set Meta webhook callback to `https://<host>/api/v1/webhooks/whatsapp`, subscribe to messages, and use the configured verify token. Requests require Meta's `X-Hub-Signature-256` HMAC. Outbound text replies are limited to the 24-hour customer-service window; approved templates are not implemented. Do not configure a personal WhatsApp account or use WhatsApp Web.

LinkedIn inbox access remains unavailable unless LinkedIn approves a messaging product/API. Setting client credentials or scopes does not enable the inbox adapter. Naukri parsing happens only from Gmail messages matching `Inbox:NaukriVerifiedSenderDomains` and recognized recruiter/job notification evidence; adjust domains only after verifying ownership/official sender documentation.

`Inbox:BackgroundSyncEnabled` controls the hosted sync worker; `SyncIntervalMinutes` is clamped to 1–1440. `InitialSyncLimit`, `MaxAttachmentSize`, and `FollowUpDefaultHours` configure bounds/defaults. `RetentionDays` defaults to `0` (disabled); a positive value purges old message bodies and dependent analysis/attachment metadata during worker runs. Conversations remain, so follow-up history can remain associated. Review privacy/legal retention requirements before enabling it. The connected WhatsApp owner and Google account state appear in `GET /api/v1/integrations/accounts`.

The inbox migration is `UnifiedRecruitmentInbox`. It only creates/adds schema and metadata; it is not applied on startup. Generate/review SQL and apply manually only after approval and backup:

```powershell
dotnet ef migrations has-pending-model-changes --project JobPilotAI.Infrastructure/JobPilotAI.Infrastructure.csproj --startup-project JobPilotAI/JobPilotAI.csproj --context JobPilotDbContext
dotnet ef migrations script --idempotent --project JobPilotAI.Infrastructure/JobPilotAI.Infrastructure.csproj --startup-project JobPilotAI/JobPilotAI.csproj --context JobPilotDbContext --output unified-inbox-reviewed.sql
dotnet ef database update --project JobPilotAI.Infrastructure/JobPilotAI.Infrastructure.csproj --startup-project JobPilotAI/JobPilotAI.csproj --context JobPilotDbContext
```

## Local limitations

- Naukri, LinkedIn, Indeed, Foundit, and company career site providers report unavailable until a permitted API/feed and credentials are configured. There is no browser scraping or access-control bypass.
- The development job provider is synthetic and uses `example.invalid` URLs.
- Background discovery is disabled by default. When enabled, it retries provider fetches up to three times, runs in-process on the configured interval, dispatches in-app job-alert notifications, and creates a single seven-day follow-up reminder for applications still in Applied status. It is not a distributed scheduler and must not be enabled on multiple replicas without an external lock/queue.
- Interview session and AI APIs are available, but external interview scheduling and email/push notification vendors are not part of this backend.
- Existing schema data has not been inspected or changed. Review the legacy-record checks above before applying the migration.
