# soFlottOS API (ASP.NET Core)

One ASP.NET Core project organized into folders. A typical request flows through
an endpoint or controller, then a service and the data layer:

```
HTTP request
   |
   v
Endpoints/     Minimal API routes             Controllers/ MVC routes
   |
   v
Services/      the business rules (pricing, VAT, dispatch, invoicing)
   |
   v
Data/          EF Core repositories + AppDbContext
   |
   v
Domain/        plain entities = the PostgreSQL tables
```

`Dtos/` holds the JSON shapes that cross the wire; `Common/` holds configuration,
errors and role constants. Some services use `AppDbContext` directly rather than
a repository. Folder boundaries are conventions, not compiler-enforced layers.

## Why one project instead of four?

A single assembly keeps deployment and project management simple while folders
group related responsibilities. Reviews and tests enforce the intended boundaries.

## Layout

| Path | Purpose |
|---|---|
| `src/soFlottOS.Api/Program.cs` | startup: configuration, DI, HTTP pipeline, migrate + seed |
| `src/soFlottOS.Api/Endpoints/` | Minimal API route groups for auth, clients, orders, driver, invoices, admin, pricing and privacy |
| `src/soFlottOS.Api/Controllers/` | MVC controllers, currently including Express contracts |
| `src/soFlottOS.Api/Services/` | business rules, pricing/VAT, routing, security, notifications |
| `src/soFlottOS.Api/Data/` | `AppDbContext`, repositories, seeder, EF migrations |
| `src/soFlottOS.Api/Domain/` | entities and enums |
| `src/soFlottOS.Api/Dtos/` | request/response records (the public contract) |
| `src/soFlottOS.Api/Common/` | options, exceptions, problem-details handler, roles |
| `tests/soFlottOS.Api.Tests/` | unit and integration tests for API behavior, including auth, billing, enquiries, pricing and persistence |
| `.config/dotnet-tools.json` | local `dotnet-ef` CLI manifest |

## Commands

From the repository root:

```bash
npm run db:up        # start PostgreSQL
npm run dev:api      # run the API on http://localhost:5235
npm run build:api
npm run test:api
```

Follow the [root quick start](../../README.md#getting-started) for prerequisites,
database and API settings. Local protected forms additionally need a separate
development Turnstile widget; see the [security guide](src/soFlottOS.Api/Services/Security/README.md#turnstile).
Some integration tests use SQLite; PostgreSQL and external document-engine
tests require dedicated configuration. See the [test guide](../../README.md#testing).

For VS Code debugging, open the repository root, install the .NET 10 SDK and
the C# Dev Kit extension, start PostgreSQL with `npm run db:up`, and select
**C#: soFlottOS.Api [http]** in Run and Debug. This uses the `http` launch
profile and listens on `http://localhost:5235`. Configure the required settings
below before starting.

From `apps/api` (EF Core CLI needs this working directory):

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/soFlottOS.Api --output-dir Data/Migrations
dotnet ef database update --project src/soFlottOS.Api
```

Migrations are applied automatically at startup when `Database:ApplyMigrationsOnStartup` is `true`.
Before running a migration, confirm which database the API process or EF tool
will use, test against staging and back up live data. The new
`RestoreDataProtectionKeys` migration creates the missing key table or preserves
an existing compatible table. It fails on an incompatible table rather than
changing it; rollback deliberately leaves existing keys in place. See the
[security guide](src/soFlottOS.Api/Services/Security/README.md#deployment).
For separate local, test and live connections, see
[database configuration](../../README.md#separate-test-and-live-databases).

## Configuration (`src/soFlottOS.Api/appsettings.json`)

| Section | What it controls |
|---|---|
| `ConnectionStrings:Postgres` | database connection |
| `Jwt` | token issuer, audience, signing key, lifetime |
| `Pricing` | base fee, rate per km, minimum charge, `VatRate` (0.19) |
| `Routing` | distance + geocoding: `OpenRouteService` (base default; real `driving-car` distance, needs `ApiKey`) or `GeoDistance` (development default; offline Haversine distance underestimates road distance). Address geocoding uses ORS Pelias when an `ApiKey` is set, otherwise key-less Nominatim (`GeocodingUrl`, `CountryCode`, `UserAgent`). |
| `Notifications` | `None` (log only) or `Twilio` |
| `Email` | Resend sender, frontend links, delivery retries and background polling; disabled by default |
| `Invoicing` | invoice number prefix, payment terms, and the seller details printed on every German invoice |
| `Privacy` | consent-evidence and privacy-request retention, internal notification inbox, sweep interval |
| `Database` | apply migrations on startup |
| `Seed` | demo accounts, development only |
| `Cors` | which frontend origins may call the API |

Never commit real secrets. Configure `Jwt__SigningKey` (at least 32 random
characters) and `ConnectionStrings__Postgres` with environment variables or .NET
User Secrets. OpenRouteService routing requires `Routing__ApiKey`; local
development defaults to offline `GeoDistance`. To seed development accounts,
run `npm run seed:password -- 'YOUR_PASSWORD'` and `npm run seed:enable` from the
repository root, then start or restart the API. These scripts save
`Seed:DefaultPassword` and `Seed:Enabled` in local User Secrets. Seeding runs only
in Development when the database has no users; it does not update existing
passwords. See [development account setup](../../README.md#creating-development-accounts)
for password requirements and login emails. Environment variables
`Seed__Enabled=true` and `Seed__DefaultPassword` are an alternative.

Transactional emails are staged in the same EF context as the business change.
Booking uses a transaction across order, invoice and outbox saves. Delivery uses
Resend's HTTP API with durable retries and idempotency keys, independently of the
existing SMS notifications. Invoice and delivery-certificate attachments are
printable HTML, not PDF. Account-creation messages acknowledge registration;
they do not introduce email verification or change login behavior.

See [`src/soFlottOS.Api/Services/Email/README.md`](src/soFlottOS.Api/Services/Email/README.md)
for required configuration, recipient policy, supported events, and extension points.
Tests use the operating system SQLite library (no bundled native SQLite dependency);
Linux test runners need `libsqlite3`.

## Documentation index

- [API contract](../../docs/API-CONTRACT.md) and development OpenAPI at
  `http://localhost:5235/openapi/v1.json`.
- [Services](src/soFlottOS.Api/Services/README.md) and
  [data and migrations](src/soFlottOS.Api/Data/README.md).
- [Security and Turnstile](src/soFlottOS.Api/Services/Security/README.md),
  [email](src/soFlottOS.Api/Services/Email/README.md), and
  [billing documents and integration tests](src/soFlottOS.Api/Services/BillingDocuments/README.md).

## Shared billing

`Invoicing:UseCompletedWorkBilling` defaults to `false`: existing bookings continue
to create legacy order invoices. Enable it only when the shared billing workflow
and document service are configured. New bookings then wait for completed work.
`POST /api/billing/sync-deliveries` imports delivered orders with proof of delivery,
excluding orders already invoiced. Admins record other completed work with
`POST /api/billing/work`, approve it with evidence, and create drafts from approved
work. Drafts reserve work; voiding a draft releases it. Self-billed work instead
requires a matching incoming settlement and cannot enter an outgoing draft.

Contract work uses an approved, effective-dated EUR snapshot. Optional actual
quantities feed the frozen pricing calculation, including multiple rate-card
components, allowances and minimum charges. Selling components are itemized;
internal cost details are not included. Other commercial structures must be reviewed
and configured before billing. A digital payer must be the contract client;
intermediaries and end clients are not automatically substituted. Work dates
cannot be in the future. Advance invoices, final settlement invoices and automatic
recurring generation are not supported. `POST /api/billing/prepare-drafts` is an
explicit, bounded operation grouping approved outgoing work through a chosen
date by payer and tax treatment. It never issues invoices. Set each generated
draft's buyer reference with `PUT /api/billing/invoices/{id}/buyer-reference`
before issuing it.

Billing decisions are explicit. Reverse-charge work requires an EU-format buyer
VAT ID and recorded verification evidence; the API does not perform a live VIES
check. Third-country work also requires tax-decision evidence. Administrators
must verify the applicable treatment and VIES status independently. Drafts group
one payer and tax treatment, and require a buyer reference. Issuance validates
issuer and buyer details, freezes both snapshots, assigns a transactional number,
and requires successful document generation. The `Sent` status means issued; it
does not confirm email delivery. Payments are recorded separately and full
corrections produce linked credit drafts. Client reads expose only their own
issued invoices. Historical order-only endpoints remain separate.

## Privacy / consent

The frontend keeps the visitor's cookie choice in a first-party cookie. The API
stores only minimal **consent evidence** and manages GDPR data-subject requests
(Art. 12(3): answer within one month).

**Data minimisation:** consent evidence is a random record id (generated by the
browser), the previous record id, the policy version, the action, three
category flags and a server UTC timestamp. **No IP address, user agent or other
personal identifier is stored or logged.** "Necessary" cookies are implicitly
always on and are not stored. The `privacy` rate limiter uses the client IP only
as an in-memory counter key.

| Endpoint | Access | Result |
|---|---|---|
| `POST /api/privacy/consent` | anonymous, rate limited | `204`; recording the same `id` again is a no-op; `400` if invalid |
| `GET /api/privacy/consent/history?consentId={guid}&take=50` | Admin | chain of decisions ending at `consentId`, newest first (max 100); `404` if unknown |
| `POST /api/privacy/data-request` | anonymous, rate limited | `201` `{id, status, createdAt, dueAt}` |
| `GET /api/privacy/data-request/{id}` | anonymous, rate limited | `{id, type, status, createdAt, dueAt, completedAt}` only (the GUID is the access capability); `404` if unknown |
| `GET /api/privacy/data-requests?status=Received` | Admin | newest first (max 200), including email, name, message, locale and handler note |
| `PUT /api/privacy/data-requests/{id}/status` | Admin | `200` with the admin view; `Completed`/`Rejected` set `completedAt` |

Request `type` is `Access`, `Deletion`, `Correction`, `Export`, `Restriction` or
`Objection`; `status` is `Received`, `InProgress`, `Completed` or `Rejected`;
`locale` is `de` or `en` (anything else becomes `de`). Creating a request queues
two emails through the existing outbox: a localized acknowledgement to the
requester (reference id and due date, the free-text message is not echoed) and an
internal notice to `Privacy:NotificationEmail` that carries no requester data.
Email delivery needs `Email:Enabled=true`.

| Key | Default | Meaning |
|---|---|---|
| `Privacy:ConsentEvidenceRetentionDays` | `1095` | consent records older than this are deleted |
| `Privacy:CompletedRequestRetentionDays` | `1095` | `Completed`/`Rejected` requests are deleted this long after completion |
| `Privacy:NotificationEmail` | `info@soflott.de` | internal inbox told about new requests |
| `Privacy:RetentionSweepIntervalHours` | `24` | how often `DataRetentionService` runs (also once at startup) |

The sweep logs only counts. Open requests are never purged. The tables are
`ConsentRecords` and `PrivacyRequests` (migration `AddPrivacyConsentAndRequests`).

## Error format

Services throw `NotFoundException`, `ValidationException`, `ConflictException`,
`UnauthorizedException`, `ForbiddenException` or `ExternalServiceException`.
`ApiExceptionHandler` turns them into RFC 7807 JSON, which the frontend displays.

## Cost & pricing engine

`Services/Pricing/` holds the centralised cost & pricing engine (`PricingCalculator`,
`TaxTreatmentResolver`, admin services) exposed under `/api/admin/pricing`. Admins maintain
cost categories/items, vehicle and labour cost profiles, bundle them into service cost
profiles and attach pricing profiles (strategy, margin, overhead, risk, minimum charge) per
service type and optionally per client. `PricingSeeder` creates a default cost base and one
profile per service type on first run. Invoice numbers embed the service code
(`SOFLOTT-DLV-2026-0007`) and VAT follows the client's billing country: Germany 19 %, EU reverse
charge, UK/UAE non-taxable. See `docs/API-CONTRACT.md` for details.

For overlapping effective-dated customer profiles at the same scope, automatic
selection uses the latest effective start date; an undated profile is less
specific. General profiles still prefer the configured default. Stored
calculation snapshots retain the price and breakdown used at booking. Profiles
are not contract records, and editing a profile does not create an immutable
rate-card history; use separate profiles for scheduled customer price changes.

### Express contract register

The admin console has separate B2B delivery, contracted-route and subcontracting
menus. B2B deliveries use the existing customer or admin booking flow and do not
require a contract. The contract register is for contracted routes and
subcontracting. Each contract references an existing client (business partner), stores its
terms and physical filing location, and supports append-only amendments. Assign
an active pricing profile for the same service and partner, or enter custom
agreed rates directly on the contract. Custom prices use the existing rate-card
calculator without creating a reusable pricing profile. A single fixed line is
a fixed amount per calculation; route/day/month lines multiply the agreed rate
by the relevant quantity. Multiple lines are additive. Custom prices have no
inherited minimum charge or cost-based markup. An optional Express cost profile
shows estimated profitability without changing those prices.

The profitability check is optional and never blocks saving. No review token or
approval reason is required. Existing review history remains readable.
On assignment, the price/formula, rate lines, cost items, vehicle, labour and risk
configuration are frozen. Later reusable profile or cost edits, including
deactivation, cannot change the saved agreement. An admin can calculate against
the saved configuration using a service date and billable quantities; the
effective-dated period is selected without consulting live profiles. These are
estimates, not actual revenue or invoices. VAT uses the partner's current tax
information and the configured VAT rate; the frozen agreement defines net prices.

Periods may not overlap; an open period can be closed today or in the future
before adding another. Agreed prices cannot be overwritten in place. Changes are
recorded in the pricing change log. Older periods without a complete calculation
snapshot remain readable but cannot be calculated: the system never backfills
historical costs from today's profile. Add a new period to enable calculations.
Charging-condition notes are documentation, not executable rules; attempt fees,
waiting-time rounding and automatic billable-event detection are not implemented.
Contract pricing is not yet wired to jobs or invoices. Routes, schedules,
manifests and reconciliation remain unimplemented.

Apply the migrations through `FreezeContractPricing` (`npm run migrate:api`)
before using this version. Downgrading is blocked while custom price periods
exist, since older schemas require a reusable pricing profile.
Any B2B contract records created by the earlier implementation are retained and
can be read through the API, but new B2B contracts and additions to existing ones
are rejected.

#### Specification coverage

The Express implementation is a commercial foundation, not the complete
`FeatureSpecs/soFlottExpress-Workflow.txt` workflow. Later follow-ups simplify
pricing and keep direct B2B deliveries in the existing booking flow; they do not
implement or remove the operational requirements.

| Specification area | Coverage |
| --- | --- |
| Contract register, physical filing references, amendments and service menus | Implemented for contracted routes and subcontracting. Pricing is assigned after saving/selecting a contract, not inside the new-contract form. |
| Profile or custom agreed prices, optional profitability check, effective dates | Implemented. All lines are additive; custom prices do not inherit reusable minimums. |
| Protection against reusable profile edits | Implemented for new periods: price/formula and complete cost inputs are snapshotted. Older incomplete snapshots are never reconstructed from live profiles. |
| Business partner management | Existing CRM records are reused without requiring portal registration. Dedicated partner references, categories, status and separate billing addresses are not implemented. |
| Advanced charging conditions | Notes only. Delivery-attempt events, waiting-time blocks/rounding, weekly units and automatic fuel/weekend/holiday rules are not implemented. |
| Routes and schedules (phase 2) | Not implemented: contract routes/stops, recurrence, exceptions and duplicate-safe job generation. |
| Shipments and manifests (phase 3) | Not implemented: contract shipment records, import, validation, release, discrepancy and completion workflows. |
| Driver/vehicle operations (phase 4) | Existing B2B driver assignment and POD remain. Contract assignments, fleet records, configurable evidence, failed-delivery/incident workflows and related history are not implemented. Costing vehicle profiles are not fleet records. |
| Reconciliation and finance (phase 5) | Not implemented for contracts: verified billable work, partner statements, adjustments, approval, grouped invoices and payment linkage. Existing order invoices are not contract billing. |
| Reporting (phase 6) | Contract operational dashboards, partner profitability reporting, expiry reminders and outstanding-reconciliation reports are not implemented. |
| Permissions and documents | Contracts are admin-only and commercial changes are audited. The specification's expanded operational/finance roles, MFA and optional contract attachments are not implemented by this feature. |

In the admin's **Pricing profiles** page, **Customer pays** shows the fixed net
price (including any minimum), customer unit rates, or the cost-based pricing rule.
The same indicator updates as the profile is edited. Save changes, then use
**Calculate customer total** on the saved profile to open the simulator with that
profile, service and client selected. Enter the job quantities to calculate the
net price, applicable VAT, gross customer total and estimated profit. Unit rates
and profit percentages alone are not a final job quote.

Admins can open **Help > Costing & pricing guide** (`/help`) for the English or
German setup workflow, definitions, allocation rules, margin formulas, worked B2B
delivery and API integration examples, warning explanations and current workflow
limitations. The guide links directly to the relevant configuration pages.

## Endpoints

See [`../../docs/API-CONTRACT.md`](../../docs/API-CONTRACT.md), or open
`http://localhost:5235/openapi/v1.json` while the API runs in development.
