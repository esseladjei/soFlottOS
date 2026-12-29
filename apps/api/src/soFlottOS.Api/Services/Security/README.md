# Account security

New passwords must contain at least 8 characters, uppercase `A-Z`, lowercase
`a-z`, a digit `0-9`, and an ASCII punctuation symbol (for example `!` or `@`).
Whitespace is forbidden. The maximum is **72 UTF-8 bytes**, not 72 Unicode
characters: BCrypt would otherwise truncate passwords. Registration DTOs,
services, reset DTOs, the BCrypt hash boundary and development seed configuration
all enforce the same policy, regardless of role. Admin accounts remain
non-public. Existing password hashes are not rewritten; legacy logins remain
supported within BCrypt's byte limit, and the next password reset must satisfy
the new policy.

`Seed:DefaultPassword` is validated at startup and again when active development
seeding is invoked directly. The seed creates Admin, Client and Driver accounts
through the policy-enforcing BCrypt hasher. There is no admin-account creation
API; any application-side provisioning must use `IPasswordHasher.Hash`, which
rejects weak passwords regardless of role. Direct SQL insertion of externally
generated hashes is outside application enforcement: complexity cannot be
verified from an existing password hash.

## Password recovery

| Public endpoint | Request | Success |
| --- | --- | --- |
| `POST /api/auth/forgot-password` | `{ "email": "...", "locale": "en", "turnstileToken": "..." }` (`de` is the default; only `en`/`de` supported) | Empty `204` for both known and unknown addresses |
| `POST /api/auth/reset-password` | `{ "token": "...", "password": "...", "turnstileToken": "..." }` | Empty `204`; sign in normally afterward |

Both endpoints use the existing `auth` rate limiter. Forgot-password uses a
500 ms minimum response time for normal requests and never returns account
information or a token. Delivery is asynchronous through the existing email
outbox, to the **login email**, not a CRM contact. Disabled email causes the same
explicit recovery-unavailable error for every address; it does not pretend that
an email was sent.

## Turnstile

The existing API verifies every public login, B2B account creation, recovery
and enquiry request before its existing action runs. This also protects admin
login/recovery, which use the same API. The frontend adapter checks token shape;
the API calls Siteverify exactly once with a ten-second timeout. It requires
`success`, the endpoint's action, and an exact allowlisted hostname. Missing,
malformed, oversized, rejected, wrong-action/hostname, timeout, non-200 and invalid
provider responses return the same generic `403`, without leaking provider codes.
There is no test-key, no-JS or outage bypass.

| Variable | Where | Production value |
| --- | --- | --- |
| `TURNSTILE_SITEKEY` | Frontends, server-injected at build/runtime | `0x4AAAAAAHEXYNAhuh_cx5cO` |
| `TURNSTILE_SECRET` | API secret manager only | Existing widget's matching secret |
| `TURNSTILE_EXPECTED_HOSTNAMES` | API | `soflott.de,soflott.com` plus actual `www`/admin hostnames if served |
| `TURNSTILE_EXPECTED_ACTIONS` | API | `login,signup,contact,password_reset` |
| `TURNSTILE_PROXY_SECRET` | API, frontend servers and Cloudflare origin rule only | Random edge-to-origin credential of at least 32 characters |
| `TURNSTILE_ADAPTER_SECRET` | API and frontend servers only | Different random adapter-to-API credential of at least 32 characters |
| `Proxy__KnownProxies__0`, `__1`, ... | API | Verified immediate ingress IP addresses only |

The actions are `contact` for both divisions' enquiries, `login` for all logins,
`signup` for B2B registration and `password_reset` for both recovery steps.
Production startup refuses local/loopback hostname allowlists and fails before
listening if the secret, hostname allowlist, or any of the four actions is
missing. Consequently `/healthz` cannot succeed for an unconfigured revision.
Development retains fail-closed request verification. Removed `Enquiries:*` and
`NEXT_PUBLIC_TURNSTILE_SITE_KEY` settings no longer configure verification.
Existing sessions and business actions are unchanged.

### Trusted visitor IP and rate limiting

Generate two distinct strong random credentials (minimum 32 characters); never
use the edge credential as the adapter credential. Provision the edge credential
as `TURNSTILE_PROXY_SECRET` on the API and all frontend servers, and configure
Cloudflare to overwrite `X-Soflott-Proxy-Key` with it on requests to each
frontend and to the API. Cloudflare must also overwrite `CF-Connecting-IP`.
Provision the separate `TURNSTILE_ADAPTER_SECRET` only to the API and frontend
servers, never to the edge rule or browsers. Protect both from logs and bundles.
The adapters verify the edge credential and a single valid Cloudflare IP, then
send that IP in `X-Soflott-Client-IP` with `X-Soflott-Adapter-Key`. The API
prioritizes this authenticated adapter IP, including when Cloudflare's API edge
also adds its own IP for the adapter. Otherwise, a valid edge credential permits
only `CF-Connecting-IP`, never the adapter IP header. Malformed or missing
credentials and IPs cannot assert a visitor address; the connection address
remains the fallback. Portal proxy and public privacy routes use the same flow.
Both credentials are compared in constant time; identical configured values
are rejected at API startup and disabled by the adapters.

Render's blueprint declares the configuration inputs but does not provision
these secrets, Cloudflare rules, or ingress addresses. Before enabling traffic,
obtain the **actual immediate Render ingress addresses** from the provider and
set `Proxy__KnownProxies__0`, `Proxy__KnownProxies__1`, etc. to verified IPs.
Confirm the ingress overwrites/sanitizes `X-Forwarded-For` and
`X-Forwarded-Proto`, and update the list when its addresses change. Do not
guess IPs or trust entire unverified networks. No proxies, including loopback,
are trusted by default; invalid configured IPs prevent startup. If stable,
verifiable ingress addresses or header sanitization are unavailable, leave
forwarded headers untrusted and do not roll out IP-dependent rate limits as
visitor-specific. A missing edge or adapter credential disables that leg of
visitor forwarding; monitor the startup warning and complete provisioning.

The API permits 10 enquiries/minute and 5 auth requests/minute per client IP.
Set a Cloudflare WAF rate-limiting rule for POSTs to `/api/enquiries`,
`/api/auth/login`, `/api/auth/register`, `/api/auth/register/client`,
`/api/auth/forgot-password` and `/api/auth/reset-password` on each serving zone.
Use visitor-IP counters and thresholds aligned with the API limits, subject
to the zone's supported rate-limit periods. Block direct origin access or
require authenticated origin ingress; otherwise WAF protection is bypassable.
Without authenticated forwarding, an adapter's IP is necessarily shared by
its visitors. Treat forwarding and WAF setup as deployment prerequisites.

### Existing-widget setup and rollout

Keep the supplied production widget; do not create a replacement or silently
change pre-clearance. Manual setup was selected: retrieve its matching secret
in the Cloudflare dashboard and save `TURNSTILE_SECRET` in Render's `soflott-api`
secret manager. Local ASP.NET uses the project's existing .NET user secrets
with the same key; it does not load `.env` files. Never paste secrets into chat,
commit them, or put them in command arguments. Store frontend credentials only
in ignored local env files or the deployment manager.

Automatic recovery, if later requested, requires a user-approved canonical
Wrangler 4.109+ executable outside the repository, exact version, pinned account
`0f062ddcabeec44450e90bb7f355f659`, an exact secret destination, and a confirmed
write manifest before any secret-bearing getter. Follow the
[existing-widget flow](https://developers.cloudflare.com/turnstile/spin/prompt.md).

Deploy frontend/API changes together, first to staging using a separate dev
widget. All code gates are fail-closed; do not disable verification during
rollout. Validate contact, observe rejection reasons for 24h, then validate
signup, login and recovery before production promotion. Only after live
validation remove `localhost` and `127.0.0.1` from the production widget.
Production should allow only actual production hosts. A separate `soflott-dev`
widget uses `localhost`, `127.0.0.1` and `staging.soflott.de`; its credentials
belong only in Development/dev-staging deployments. The hostname cleanup and
dev-widget creation were approved, but remain manual external operations.
Do not use the production widget for local testing or weaken its API allowlist.

### Observability and validation

Each rejection logs reason, provider error codes, returned hostname/action,
expected action and request ID, never the token or secret. The
`soFlottOS.Turnstile` meter exports `turnstile.siteverify.duration` (milliseconds,
action/outcome tags) and `turnstile.rejections` (reason/action tags).
Collect these with the deployment's .NET metrics collector. Alert on rejection
spikes, especially `hostname_not_allowed`, `action_mismatch`, provider failures
and missing credentials. Review Cloudflare Analytics' top hostnames regularly.
Collector/alert/WAF configuration is external to this repository.

Focused API tests cover the provider matrix, auth gates, replay simulation,
trusted IPs and enquiry delivery. Playwright tests exercise actual Next.js
adapters for malformed tokens and mock the widget/provider-facing submission
responses for browser lifecycle, retries and token propagation:

```bash
node scripts/dotnetw.mjs test apps/api/tests/soFlottOS.Api.Tests/soFlottOS.Api.Tests.csproj --filter 'FullyQualifiedName~TurnstileVerifierTests|FullyQualifiedName~AuthTurnstileTests|FullyQualifiedName~EnquiryTests'
node --experimental-transform-types --test apps/web/src/features/auth/*.test.mjs apps/web/src/lib/security/*.test.mjs
# Build all three frontends with TURNSTILE_SITEKEY=1x00000000000000000000AA first.
npm exec -- playwright test
```

Cloudflare test-secret successes omit action and return `example.com`.
They cannot satisfy strict action validation. CI uses the public test sitekey
with controlled provider/widget mocks, not a production bypass. Real staging
keys are required to prove hostname/action binding, one successful protected
request and rejection of the same token on its second use. Also verify real
email acceptance/inbox delivery separately. Mocked tests do not prove these
live deployment checks.

Tokens contain 32 cryptographically random bytes, encoded as 64 uppercase hex
characters. Only their SHA-256 hash and a 30-minute UTC expiry are stored on the
account. A new request invalidates the previous link. One conditional SQL update
checks the hash and strict expiry, changes the BCrypt password, clears the token,
and increments the password version. Replayed, expired and invalid links all
fail with the same `400`. Weak passwords do not consume valid tokens. EF
concurrency checks prevent stale issuance from restoring consumed tokens.

Reset email content is English or German according to the request locale.
Dynamic HTML is encoded. The link uses `/reset-password#token=...` so the secret
is not present in server URL logs or HTTP referrers. The outbox stores the
rendered reset email **encrypted with ASP.NET Data Protection**, not a plaintext
token. Other transactional email templates and storage remain unchanged.

JWTs carry a password version which is checked against the account on every
authenticated API request. Successful reset revokes all previous JWTs. Pre-change
JWTs are accepted as version zero until a password reset occurs. Reset does not
create a session; the Next.js handler clears the current browser's session cookie
and the form clears its cached session. Other browsers are rejected by the API
on their next request.

## Deployment

The existing initial EF migration includes the password-recovery fields and
`Users.PreferredLocale`; apply the repository's existing migrations before using
password recovery. Do not generate a duplicate migration for these fields. Use
the existing `Email` configuration, including a verified sender and an HTTPS
`Email:FrontendBaseUrl` in production.

Login and authenticated requests carrying `X-App-Locale: en` or `de` remember the selected
app language. The Next.js backend adapter forwards the app locale cookie for
authentication and proxy requests. Emails/SMS for linked customers and drivers
use the recipient's saved locale, not the admin/driver initiating the action.
Manual CRM contacts use the request locale, defaulting to German. Localized
outbox payloads remain immutable across retries.

Data Protection is configured to store keys in the `DataProtectionKeys` table of
the API database, so reset tokens and queued reset emails survive restarts and
are shared by every API/worker replica using the
`soFlottOS` application name. No filesystem path or disk is required. Restrict
database access and back it up: anyone who can read this table can forge
tokens, and losing it makes queued reset emails undecryptable; these are
explicitly marked failed by the worker, and users must request a new link.

`RestoreDataProtectionKeys` creates the missing table on fresh databases and
preserves an existing table with a compatible schema and its keys. An
incompatible table causes the migration to fail: inspect and reconcile it
before retrying, without deleting keys. Its rollback intentionally retains the
table and keys. Test the migration on staging and back up live data first; see
the [database configuration guide](../../../../../../README.md#separate-test-and-live-databases).

Focused checks:

```bash
node scripts/dotnetw.mjs test apps/api/tests/soFlottOS.Api.Tests/soFlottOS.Api.Tests.csproj --filter 'FullyQualifiedName~AuthServiceTests|FullyQualifiedName~PasswordPolicyTests|FullyQualifiedName~PasswordResetTests|FullyQualifiedName~EmailOutboxTests'
node --test apps/web/src/features/auth/schemas.test.mjs
```

The frontend schema tests use Node's built-in TypeScript stripping (Node 22.18+
or Node 24+) and do not require an additional test framework.
