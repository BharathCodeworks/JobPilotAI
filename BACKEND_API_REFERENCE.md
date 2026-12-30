# JobPilotAI Backend API Reference

The API is an ASP.NET Core .NET 8 Web API. The Angular development base URL is `http://localhost:5175`; production should use HTTPS. Full action schemas and validation are available in Development Swagger at `/swagger`.

## Route inventory

| Area | Method and route | Access |
| --- | --- | --- |
| Auth | `POST /api/v1/auth/register` | Public |
| Auth | `POST /api/v1/auth/login`, `/refresh`, `/revoke` | Public (refresh token required for token operations) |
| Auth | `GET /api/v1/auth/me`, `POST /api/v1/auth/change-password` | Bearer |
| Auth | `POST /api/v1/auth/forgot-password`, `/reset-password` | Public; reset workflow uses one-time Identity tokens |
| Candidate | `GET /api/v1/candidates`, `/me`, `/{id}` | Bearer; own candidate scope |
| Candidate | `POST /api/v1/candidates`, `PUT /api/v1/candidates/{id}`, `DELETE /api/v1/candidates/{id}` | Bearer; owner only |
| Skills | `GET /api/v1/skills?search=...` | Public |
| Skills | `POST /api/v1/skills`, `PUT/DELETE /api/v1/skills/{id}` | Admin |
| Candidate skills | `GET/POST /api/v1/candidates/{candidateId}/skills`, `PUT/DELETE .../{linkId}` | Bearer; owner only |
| Companies | `GET /api/v1/companies?search=...` | Public |
| Companies | `POST /api/v1/companies`, `DELETE /api/v1/companies/{id}` | Admin |
| Jobs | `GET /api/v1/jobs`, `GET /api/v1/jobs/{id}` | Public; open jobs only in search |
| Jobs | `POST /api/v1/jobs`, `PUT /api/v1/jobs/{id}`, `DELETE /api/v1/jobs/{id}` | Admin |
| Ingestion | `GET /api/v1/jobs/sources`, `POST /api/v1/jobs/sources/{provider}/ingest` | Admin |
| Resumes | `GET/POST /api/v1/candidates/{candidateId}/resumes`, `GET .../{resumeId}/download`, `PUT .../{resumeId}/default`, `DELETE .../{resumeId}` | Bearer; owner only |
| Matching | `POST /api/v1/candidates/{candidateId}/matches/{jobId}`, `GET .../matches/recommended` | Bearer; owner only |
| Applications | `GET/POST /api/v1/candidates/{candidateId}/applications`, `PATCH .../{applicationId}/status` | Bearer; owner only |
| Interviews | `GET/POST /api/v1/candidates/{candidateId}/interviews`, `POST .../{sessionId}/answers`, `POST .../{sessionId}/answers/{answerId}/evaluate` | Bearer; owner only |
| Dashboard | `GET /api/v1/candidates/{candidateId}/dashboard` | Bearer; owner only |
| Notifications | `GET .../notifications`, `GET .../unread-count`, `PUT .../{notificationId}/read`, `PUT .../read-all` | Bearer; owner only |
| Alerts | `GET/POST /api/v1/candidates/{candidateId}/job-alerts`, `DELETE .../{alertId}` | Bearer; owner only |
| AI | `POST /api/v1/ai/{operation}` | Bearer; OpenAI key or mock required |

Compatibility aliases remain for previous authentication routes under `/api/auth`, controller-derived candidate routes under `/api/Candidate`, and resume routes under `/api/candidate/{candidateId}/resumes`.

## DTO and behavior notes

- Candidate requests cover full name, email, phone, current/preferred locations, summary, experience, title/company, expected salary, notice period, employment preferences and profile URLs. The server derives `UserId` from the authenticated principal.
- Skills use a master record plus candidate association. Candidate skill experience is stored as total months; `YearsOfExperience` and `AdditionalMonths` are converted by the service. Proficiency values are Beginner=1, Intermediate=2, Advanced=3, Expert=4.
- Job enums: WorkMode Onsite=1, Hybrid=2, Remote=3; JobStatus Open=1, Paused=2, Closed=3, Archived=4. Job upserts may link required and preferred skill IDs.
- Application status values preserve existing values and add Saved=9 and Offer=10: Pending=1, Applied=2, Assessment=3, InterviewScheduled=4, InterviewCompleted=5, Selected=6, Rejected=7, Withdrawn=8, Saved=9, Offer=10. Status changes append an audit history entry.
- Resume upload accepts PDF/DOCX, stores private files outside web root, validates file signature and text extraction, and returns extracted metadata to its owner.
- Matching score is deterministic: skills 50%, experience 20%, location 15%, salary 15%. The result includes per-factor percentages, matching/missing required skills and an explanation.
- Paged shape: `{ "items": [], "pageNumber": 1, "pageSize": 20, "totalRecords": 0, "totalPages": 0 }`.
- Error responses are ProblemDetails; unexpected server details are not returned. Typical codes: 400 validation, 401 authentication, 403 ownership/role, 404 missing record, 409 duplicate/conflict, 503 optional provider not configured.

## AI operations

Operations are `resume-analysis`, `job-description-analysis`, `matching-explanation`, `resume-improvement`, `resume-tailoring`, `cover-letter`, `interview-questions`, `answer-evaluation`, and `skill-gap-analysis`. Request `{ "content": "...", "context": "optional" }`; response `{ "operation": "...", "result": "...", "isMock": false }`. No private resume content is logged. Provider output is a text result and should be presented as assistance for user review.

## OpenAPI

Swagger/OpenAPI is enabled in Development. Authentication uses a bearer JWT security scheme accepted through the `Authorize` button. See [ANGULAR_INTEGRATION_GUIDE.md](ANGULAR_INTEGRATION_GUIDE.md) for Angular token handling, examples and file upload instructions.

## Unified recruitment inbox

All user-facing routes below require `Authorization: Bearer <accessToken>`, except the WhatsApp provider webhook and Gmail OAuth callback, which have provider-specific state/signature validation.

| Method and route | Purpose |
| --- | --- |
| `GET /api/v1/integrations` | Provider capability/configuration status; does not claim a connection. |
| `GET /api/v1/integrations/accounts` | Current user's connected accounts. |
| `POST /api/v1/integrations/gmail/connect` | Returns Google authorization URL; browser follows it for user consent. |
| `GET /api/v1/integrations/gmail/callback?code=...&state=...` | Google OAuth callback; state is one-use and short-lived. |
| `POST /api/v1/integrations/whatsapp/connect` | Explicitly connects the configured business account for its configured owner user. |
| `DELETE /api/v1/integrations/accounts/{id}` | Revokes/disconnects the owned account. |
| `POST /api/v1/integrations/accounts/{id}/sync` | Queues an owned Gmail account sync and returns 202; provider work runs in the hosted worker. |
| `GET /api/v1/integrations/accounts/{id}/status` | Owned account status. |
| `GET /api/v1/inbox` | Paged message list. Filters: `provider`, `category`, `unreadOnly`, `starredOnly`, `followUpOnly`, `includeArchived`, `search`, `pageNumber`, `pageSize`, `sort` (`newest` or `oldest`). |
| `GET /api/v1/inbox/search` | Same search contract as inbox list. |
| `GET /api/v1/inbox/conversations` | Paged conversations with provider, category, unread, follow-up and search filters. |
| `GET /api/v1/inbox/conversations/{id}` | Chronological conversation and attachment metadata. |
| `GET /api/v1/inbox/{messageId}` | Owned message details. |
| `GET /api/v1/inbox/{messageId}/attachments/{attachmentId}/download` | Owner-authorized Gmail or WhatsApp media proxy download; size limited and served as an attachment with `application/octet-stream`. |
| `PUT /api/v1/inbox/{messageId}/read`, `/unread`, `/star`, `/archive` | Set owned message state. `DELETE .../{messageId}/star` and `/archive` clear the respective flag. |
| `POST /api/v1/inbox/conversations/{id}/reply` | Explicit user-confirmed Gmail or WhatsApp text reply. WhatsApp free-form replies require the 24-hour service window. |
| `PUT /api/v1/inbox/conversations/{id}/application` | Body `{ "jobApplicationId": 123 }` to link; `null` removes the application link. |
| `PUT /api/v1/inbox/conversations/{id}/company` | Body `{ "companyId": 123 }` to correct company; `null` clears it. |
| `GET /api/v1/inbox/conversations/{id}/summary` | AI summary, only on explicit request. |
| `POST /api/v1/inbox/{messageId}/analyze`, `/suggest-reply` | Explicit AI analysis/reply draft; drafts are never sent automatically. |
| `GET/POST /api/v1/followups`, `PUT /api/v1/followups/{id}`, `PUT .../{id}/complete`, `PUT .../{id}/snooze`, `DELETE .../{id}` | Owned follow-up reminders. Snooze body `{ "remindAtUtc": "...Z" }`. DELETE cancels. |
| `GET /api/v1/webhooks/whatsapp?hub.mode=...&hub.verify_token=...&hub.challenge=...` | Meta webhook verification. |
| `POST /api/v1/webhooks/whatsapp` | Signed Cloud API events; requires `X-Hub-Signature-256`. |

Inbox list responses use the existing `PagedResult` shape. Message DTOs contain original text and attachment metadata; provider OAuth credentials are never returned. Naukri messages retain Gmail as their connected account while their message/conversation provider is `NaukriEmail` when a verified sender and notification evidence match.

### Provider behavior

- Gmail uses official Google OAuth with PKCE and `gmail.modify` plus `gmail.send`, Gmail API message/thread/history endpoints, encrypted token fields and account-scoped deduplication. Initial import is limited by `Inbox:InitialSyncLimit`; incremental sync uses Gmail history IDs. Email import is limited to job/recruitment query terms and locally checked evidence.
- WhatsApp uses only Meta Cloud API. Webhook HMAC is verified before processing. An operator configures one explicit `OwnerUserId`; that user must call the connect endpoint. Text replies are blocked after the 24-hour service window because approved templates are not implemented. Media metadata is retained but downloads are unavailable.
- LinkedIn messaging reports unavailable. No browser, scraping or private API is used. Even configured client credentials do not imply messaging approval.
- Naukri is parsed only from configured verified sender domains delivered through connected Gmail; no Naukri inbox API or website automation is claimed.
