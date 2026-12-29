# soFlottOS

A sales and operations platform for soFlott Express and Digital: customers book
deliveries, admins manage contracts and prices, drivers capture delivery evidence,
and approved completed work feeds shared invoicing. It is not a bookkeeping,
annual-accounts or tax-filing application.

Four applications, one repository, one shared PostgreSQL database:

| Folder | What it is | Local URL |
|---|---|---|
| `apps/api` | ASP.NET Core 10 backend (PostgreSQL, JWT, EF Core) | `http://localhost:5235` |
| `apps/web` | public Next.js 16 site + soFlott Express customer/driver portal | `http://localhost:3000` |
| `apps/digital` | independent soFlott Digital Next.js site | `http://localhost:3002` |
| `apps/admin` | internal Next.js 16 administration console, **not public**, deployed separately | `http://localhost:3001` |
| `docs/API-CONTRACT.md` | the single contract both apps follow |
| `compose.yml` | local PostgreSQL |
| `scripts/dotnetw.mjs` | finds `dotnet` on `PATH` or in `~/.dotnet` |

## How the apps talk

```
customer/driver ──► apps/web     ──┐
admin ───────────► apps/admin   ──┼──► ASP.NET Core API ──► PostgreSQL
visitor ─────────► apps/digital ──┘
```

The applications are deliberately separate deployments. Express and admin use
the same API for portal data; Digital uses it for enquiries and privacy requests.
`apps/admin` only accepts `Admin` accounts
(session cookie `soflott_admin_session`, `noindex`, no public links) and should
live on a private hostname such as `admin.soflott.de`, ideally behind VPN/IP
allow-listing or SSO. `apps/web` rejects `Admin` logins with `403`.

The browser never sees the JWT. Logging in stores it in an **HTTP-only cookie**;
every data call goes to `/api/proxy/...` on the Next.js server, which attaches the
`Authorization` header and forwards the request to the backend. That keeps traffic
same-origin and keeps the token out of reach of JavaScript.

## Roles

| Role | App | Can do |
|---|---|---|
| `Admin` | `apps/admin` | dashboard, CRM, book for clients, add drivers, dispatch orders, invoices |
| `Client` | `apps/web` | book deliveries, track them, read and print own invoices |
| `Driver` | `apps/web` | go online/offline, see assigned jobs, start transit, capture proof of delivery |

## Getting started

### Prerequisites

- Node.js 24 and npm (the version used in CI; Next.js requires Node 20.9 or
  newer, while some TypeScript-based tests require Node 22.18+ or 24+).
- .NET 10 SDK.
- Docker with Compose for the local PostgreSQL instance; Linux API tests also
  require the system `libsqlite3` library.
- A Chromium installation managed by Playwright for browser tests. Some billing
  integration tests additionally require dedicated services and tools; see the
  [billing document guide](apps/api/src/soFlottOS.Api/Services/BillingDocuments/README.md#verification).

### Start the applications

From the repository root, start the database and install the dependencies for
the apps you need. `npm ci` uses the committed lockfiles:

```bash
npm run db:up
npm ci
npm --prefix apps/web ci
npm --prefix apps/digital ci
npm --prefix apps/admin ci
test -e apps/web/.env.local || cp apps/web/.env.example apps/web/.env.local
test -e apps/digital/.env.local || cp apps/digital/.env.example apps/digital/.env.local
test -e apps/admin/.env.local || cp apps/admin/.env.example apps/admin/.env.local
```

The copy commands leave existing local files untouched. Before starting the API,
configure `ConnectionStrings:Postgres` and a
unique `Jwt:SigningKey` of at least 32 random characters in .NET User Secrets
or environment variables. For the Docker database, use the local database name,
user, password and port from [compose.yml](compose.yml); never use those local
credentials in production.

For example, in a **Bash API terminal**, enter the connection string in Npgsql
format (`Host=localhost;Port=5432;Database=...;Username=...;Password=...`)
and the signing key at the hidden prompts:

```bash
read -r -s -p 'Local PostgreSQL connection string: ' ConnectionStrings__Postgres; printf '\n'
read -r -s -p 'Local JWT signing key: ' Jwt__SigningKey; printf '\n'
export ConnectionStrings__Postgres Jwt__SigningKey
npm run dev:api
```

These variables belong to this terminal and are inherited by the API process;
configure them again for a new terminal or use User Secrets instead. Do not paste
credentials into source files, command arguments, screenshots or shared logs.
Development uses `GeoDistance` routing by default, but address geocoding can
still call an external service. For OpenRouteService, set `Routing:Provider`
and `Routing:ApiKey` on the API.
Once started, `curl -fsS http://localhost:5235/healthz` checks the API and its
database connection; it does not verify protected forms or email delivery.

In separate terminals, start the frontends you need:

```bash
npm run dev:web       # http://localhost:3000
npm run dev:digital   # http://localhost:3002
npm run dev:admin     # http://localhost:3001
```

The marketing pages can be viewed without a login. To exercise protected login,
registration, recovery or enquiry forms, configure a **separate development
Turnstile widget** and the API's matching secret, hostnames and actions; copying
the example environment files alone is not sufficient. Verification fails
closed. Follow the [Turnstile guide](apps/api/src/soFlottOS.Api/Services/Security/README.md#turnstile)
and the app-specific enquiry guides. Email delivery also needs configured API
email services. See [development accounts](#creating-development-accounts) or
[demo data](#trying-the-application-with-local-demo-data) for portal access.

### Separate test and live databases

Use separate PostgreSQL instances or databases **and separate credentials**.
The API reads one `ConnectionStrings__Postgres` value per running process; it
does not switch databases based on a request.

| Environment | Where to configure it | Intended use |
|---|---|---|
| Local development | .NET User Secrets or `ConnectionStrings__Postgres` in the API terminal | Local Docker database and synthetic data |
| Test/staging | A separate API deployment's secret settings, pointing to its own database | Deployment checks with synthetic data |
| Live | Production API deployment's secret settings, pointing only to the live database | Real customer data |
| Automated PostgreSQL tests | `BILLING_TEST_POSTGRES` in the test process | Disposable database named `billing_test_*`; never use live data |

The existing [Render blueprint](render.yaml) connects the production API to
`soflott-db`. A staging environment needs its **own** API service, database and
secrets; changing `ASPNETCORE_ENVIRONMENT` alone does not create or select a
database. Set each deployment's `ConnectionStrings__Postgres` in its hosting
secret manager, not in source control. Keep JWT, email, Turnstile and other
service credentials separate too; test email must not reach real customers.
Restrict database access and use least-privilege accounts.

For PostgreSQL integration tests, provide `BILLING_TEST_POSTGRES` separately
from the API connection. For example, enter the connection string for an
already provisioned, **disposable local** database at this Bash prompt:

```bash
read -r -s -p 'Disposable local billing_test_* connection string: ' BILLING_TEST_POSTGRES; printf '\n'
export BILLING_TEST_POSTGRES
node ./scripts/dotnetw.mjs test apps/api/tests/soFlottOS.Api.Tests/soFlottOS.Api.Tests.csproj --filter 'FullyQualifiedName~DataProtectionMigrationTests'
unset BILLING_TEST_POSTGRES
```

These migration tests require a loopback host and create and remove isolated
schemas in the test database. Other billing tests also write to their configured
`billing_test_*` database. Never point either setting or demo seed commands at
live data. The [billing verification guide](apps/api/src/soFlottOS.Api/Services/BillingDocuments/README.md#verification)
describes the other integration-test dependencies.

Before deploying a migration, back up live data, test the same migration on a
separate staging database, and confirm the target connection. Startup applies
migrations automatically when `Database:ApplyMigrationsOnStartup` is enabled;
do not enable multiple independent migration runners without coordinating them.
See the [API migration guide](apps/api/README.md#commands).

In Rider, open `soFlottOS.sln` and select `soFlottOS.Api: http`; configure the
same API settings for that process. If Rider shows "No loaded projects", close
and reopen the solution.

### Public website deployments

Deploy `apps/web` and `apps/digital` as separate Next.js projects. Set
`NEXT_PUBLIC_SITE_URL=https://soflott.de` for Express and
`NEXT_PUBLIC_SITE_URL=https://soflott.com` for Digital at build time. Give
each project its own analytics identifiers and backend configuration; do not
copy local `.env.local` values into production. Keep the API's
`Email__FrontendBaseUrl` pointing to the Express portal.

Deploy and verify Digital before deploying Express's permanent redirects from
the old `/de/digital/*` and `/en/digital/*` URLs. The former division landing
URLs redirect directly to the respective language homepage; service URLs
retain their paths and query strings. The portal remains on Express.
Enquiries submit through each site's server-side adapter to the API, which
validates them and sends email through Resend. Production Turnstile, trusted
proxy, origin and email configuration and real inbox verification are required;
see the [Express](apps/web/src/features/marketing/README.md#enquiry-forms) and
[Digital](apps/digital/src/features/marketing/README.md) guides. Legal review,
analytics setup and production SEO/accessibility/performance checks also remain
launch work. See `docs/division-split-audit.md`.

### Google Analytics and cookie consent

Both public sites reuse the existing cookie settings and Consent Mode v2.
Google Analytics loads only after **Statistics & analytics** is accepted.
Rejecting it never loads GA; withdrawing it disables measurement, removes known
analytics cookies and reloads the page to stop the running scripts. The saved
rejection remains in effect after reload, including on later visits.

In Google Analytics, create a GA4 web data stream for each website. Find each
**Measurement ID** (`G-...`) under **Admin > Data streams > your web stream**:

| Site | Local configuration | Variable |
|---|---|---|
| Express (`soflott.de`) | `apps/web/.env.local` | `NEXT_PUBLIC_GA_MEASUREMENT_ID=G-YOUR_EXPRESS_ID` |
| Digital (`soflott.com`) | `apps/digital/.env.local` | `NEXT_PUBLIC_GA_MEASUREMENT_ID=G-YOUR_DIGITAL_ID` |

Use your actual IDs, not these placeholders. No account ID, API key or
Measurement Protocol secret is needed. Leaving the variable empty disables GA
(the existing consent-controlled Vercel Analytics remains unchanged). Set the
same variable separately in each production deployment **before building**, then
rebuild/redeploy; locally, restart the development server.

This integration sends one `page_view` when consent is accepted and on each
subsequent pathname change, without URL query strings or fragments. In each GA4
web stream, **turn off Enhanced measurement** to avoid automatic events and
duplicate history-based page views. Keep Google signals disabled, set event-data
retention to at most 14 months to match the privacy notice, and review the notice
before launch. No custom conversion tracking is added.

To verify a configured deployment, use the browser Network tab and GA4 Realtime:
before consent or after rejection, no GA script or analytics collection request
should occur; after acceptance, page views should appear once per navigation.
Withdraw analytics in Cookie settings and confirm the page reloads, `_ga*`
cookies disappear and GA requests stop, including after another reload.

### Creating development accounts

Seeding automatically creates the three accounts below when the API starts.
Before starting (or restarting) the API, run these commands from the repository
root to save the seed settings in local .NET User Secrets, outside source control:

```bash
npm run seed:password -- 'REPLACE_WITH_YOUR_OWN_PASSWORD'
npm run seed:enable
npm run dev:api
```

Replace `REPLACE_WITH_YOUR_OWN_PASSWORD` with a unique password of at least
8 characters, including uppercase and lowercase letters, a number and a symbol.
Keep the surrounding single quotes. The password command can appear in your
terminal history and npm output; do not share those logs.
PostgreSQL must be running, and `Jwt:SigningKey` and `ConnectionStrings:Postgres` must
already be configured as described above. If you run the API in Rider, restart
`soFlottOS.Api: http` instead of running `npm run dev:api`.

On successful creation, the API logs `Seeded development accounts: ...`.
Log in with one of these emails and the password you chose:

| Role | Email | Where |
|---|---|---|
| Admin | `admin@soflott.local` | `http://localhost:3001` |
| Client | `client@soflott.local` | `http://localhost:3000` |
| Driver | `driver@soflott.local` | `http://localhost:3000` |

**Seeding only runs in Development and when the database has no users.**
If any user already exists, all three accounts are skipped. Changing the seed
password does not update existing accounts. After creating them, you can run
`npm run seed:disable` to disable seeding on subsequent API starts; this does
not delete the accounts.

### Trying the application with local demo data

Open **Help** in the admin menu for the English/German end-to-end manual,
including setup, delivery, contracts, pricing, billing and a demo walkthrough.

With your local PostgreSQL and API configuration ready, run:

```bash
npm run seed:demo
```

This one-shot command migrates the configured local database, adds clearly
labelled `DEV-DEMO-*` records and exits without starting an API server or message
workers. It requires Development and a loopback PostgreSQL host with database
`soflott_db`, `soflott_demo` or `billing_test_*`; remote databases are rejected.
The wrapper sets Development for this command only and refuses an explicitly
configured non-development environment.

The command creates three **separate demo accounts**, even when other users
already exist. Login details and a generated password are saved in
`.local/demo-credentials.json` with owner-only permissions. This directory is
gitignored. Keep that file private and retain it for reruns.

| Account | Application |
|---|---|
| `admin.demo@example.test` | admin, `http://localhost:3001` |
| `customer.demo@example.test` | customer portal, `http://localhost:3000` |
| `driver.demo@example.test` | driver portal, `http://localhost:3000` |

Use the password in the credentials file. Optionally supply your own policy-valid
password through `SOFLOTT_DEMO_PASSWORD` on the **first** run. Existing accounts'
passwords are never reset; changing the password or role stops the seed.

The dataset includes German, Irish and UK customers, two Express and three Digital
agreements with frozen pricing, a cost/pricing example, a saved route simulation,
five delivery statuses with synthetic POD, approved/pending/held work, incoming
self-billing cases and a maintenance invoice draft. Repeating the command keeps
existing records and edits. It can recover an interrupted seed, but is not a reset
or a cleanup tool.

Issuer settings and booking availability are preserved. No numbered invoices,
payment entries, emails or SMS are fabricated. Use **Sync deliveries** to import
the delivered demo order. To test issuance and documents locally, configure a
complete fictional test issuer in Billing settings and the local
[document engine](apps/api/src/soFlottOS.Api/Services/BillingDocuments/README.md#deployment).
Any invoice issued against demo records is test-only. Never use demo documents
or tax evidence for real business, and never copy this database to production.

Set `SOFLOTT_DEMO_TURNSTILE_TOKENS` to three fresh comma-separated `login` Turnstile tokens (one per login).
After starting the API and admin app, `npm run check:demo` verifies the Help page,
demo logins, contract/billing reads and role restrictions without changing data.
It defaults to API port 5235 and admin port 3001. Override local addresses with
`SOFLOTT_DEMO_API_URL` and `SOFLOTT_DEMO_ADMIN_URL` if needed.

## Root scripts

| Command | Does |
|---|---|
| `npm run db:up` / `db:down` | start / stop PostgreSQL |
| `npm run dev:api` | run the backend |
| `npm run build:api` / `test:api` | build / unit-test the backend |
| `npm run tools:api` | restore the `dotnet-ef` CLI |
| `npm run seed:password -- 'YOUR_PASSWORD'` | save the development accounts' password in local User Secrets |
| `npm run seed:enable` / `seed:disable` | enable / disable development account creation on API startup |
| `npm run seed:demo` | add repeatable, development-only localhost workflow examples |
| `npm run check:demo` | check the running local demo, Help and account access without writes |
| `npm run dev:web` / `dev:admin` | run the portal / admin console |
| `npm run check:web` / `check:admin` | lint + typecheck + build the portal / admin console |
| `npm run dev:digital` / `check:digital` | run / check the Digital site |

## Testing

Run commands from the repository root. Start with the checks relevant to your
change:

```bash
npm run test:api
npm run check:web
npm run check:digital
node --test apps/web/src/features/privacy/lib/consent.test.mjs apps/digital/src/features/privacy/lib/consent.test.mjs
```

The API suite includes unit and integration tests; PostgreSQL and external
document-engine tests require explicit disposable test configuration and are
otherwise skipped. See the [billing verification guide](apps/api/src/soFlottOS.Api/Services/BillingDocuments/README.md#verification).
For frontend adapter and security unit tests, see the commands in the
[Turnstile guide](apps/api/src/soFlottOS.Api/Services/Security/README.md#observability-and-validation).

For browser tests, install root and relevant frontend dependencies, install
Chromium with `npm exec -- playwright install chromium`, and build the apps
before running the commands below. These configurations start their own
production servers and require the indicated ports to be free:

```bash
npm run build:web
npm run build:digital
npm exec -- playwright test --config tests/about/playwright.config.ts   # 3200, 3202
npm exec -- playwright test --config tests/digital/playwright.config.ts # 3212
```

The default `playwright.config.ts` runs the Turnstile tests on ports 3100–3102
and requires all three frontend builds with the public test site key. Follow the
[Turnstile test instructions](apps/api/src/soFlottOS.Api/Services/Security/README.md#observability-and-validation);
mocked checks do not replace real staging verification.

## The business flow end to end

1. **Quote** — `POST /api/orders/quote` returns distance, net price, 19% MwSt and gross price.
2. **Book** — `POST /api/orders` creates the order. The legacy default also creates
   an order invoice. Set `Invoicing:UseCompletedWorkBilling=true` once shared
   billing is configured to defer invoicing until completed work is reviewed.
3. **Dispatch** — an admin assigns an online driver; the driver becomes `Busy`. Admins can create driver accounts and review completed delivery and revenue totals.
4. **Deliver** — the driver starts transit, then submits recipient name, signature and GPS.
5. **Release** — with no active jobs left the driver automatically returns to `Online`.
6. **Bill and get paid** — with shared billing enabled, sync delivered work,
   approve it and create an invoice draft. Review and issue the validated
   invoice, then explicitly send or download it. Record payments after checking
   the bank or PayPal. Legacy invoices retain their separate paid/reminder controls.

Clients and admins can book a delivery for a client. Pickup and drop-off addresses
are entered as separate street, house number, postal code and city fields; contact
names and phone numbers are required. Coordinates remain optional until address
geocoding is available. Invoice details can be printed or saved as PDF, and all
account roles can recover a forgotten password.
Passwords must be at least 8 characters and include uppercase and lowercase
letters, a number and a symbol; reset links expire after 30 minutes and can be
used once. Signed-in UI messages and transactional email/SMS use the account's
German or English language preference.
Reset e-mails link to `Email:FrontendBaseUrl` (the portal), also for admins who
start recovery in the admin console; the new password then works in both apps.

### Customer booking availability

Admins manage **Availability** at `/availability` in the admin console: recurring weekday/time
windows (including split shifts) and a **busy** switch that pauses customer
bookings immediately. Outside enabled windows, customers see a soFlott
unavailable notice and cannot quote or book; the API also rejects both operations
with `409`. Admins can still book on behalf of clients.

All windows use **Europe/Berlin**, with automatic German daylight-saving changes,
regardless of the browser or server time zone. Start times are inclusive and end
times exclusive. Use `24:00` as an end time and split overnight windows across
two days. An enabled schedule with no windows closes all customer bookings;
disabling the schedule allows bookings anytime unless busy. Existing installations
start with the schedule disabled and busy off, preserving their booking behavior.
Settings persist in PostgreSQL through the availability migration.

Business time-zone conversion is centralized in API `Common/BusinessTime.cs`
(also used by email) and web `lib/business-time.ts` (used by shared date
formatters). Operational timestamps remain UTC; availability is evaluated against
the current Berlin wall clock, not a customer-selected future appointment.

## Transactional email (Resend)

The API includes branded German HTML/plain-text emails for customer and driver
account creation, customer onboarding, booking, dispatch/reassignment,
cancellation, transit, proof of delivery, invoices and payment updates.
Messages are persisted in a transactional outbox and sent by a background
worker; Resend outages do not fail completed business operations.

Email is **disabled by default**. Verify your sending domain in Resend, configure
`Email__Enabled=true`, `Email__ApiKey`, `Email__From`, `Email__ReplyTo`, and
`Email__FrontendBaseUrl` on the **API process**, and complete the `Invoicing`
company/address/tax/payment details. Keep credentials outside source control.
The included outbox migration is applied on API startup when migration auto-apply
is enabled. `compose.yml` runs only PostgreSQL, so email settings do not belong on that
container.

See [email configuration and extension guide](apps/api/src/soFlottOS.Api/Services/Email/README.md).

## Documentation

* [`docs/API-CONTRACT.md`](docs/API-CONTRACT.md) — every endpoint, role and enum.
* [`apps/api/README.md`](apps/api/README.md) — backend layers and configuration.
* [`apps/web/README.md`](apps/web/README.md) — portal structure and conventions.
* [`apps/digital/README.md`](apps/digital/README.md) — Digital site structure and conventions.
* [`apps/admin/README.md`](apps/admin/README.md) — admin console, access control and deployment.
