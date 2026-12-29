# soFlottOS Web

Next.js frontend for the soFlott Express B2B courier platform. The customer,
booking, order, invoice and driver portals belong to Express and must remain
available on its deployment during the public-site split. It uses the App
Router, TypeScript, Tailwind CSS, TanStack Query, React Hook Form, Zod, sonner
toasts, and a small PWA shell.

The bilingual company About page is published at `/de/about` and `/en/about`
on both sites. Its content and component are mirrored in each app because the
sites deploy independently; update both copies together.
The Careers page at `/de/careers` and `/en/careers` follows the same pattern:
keep the mirrored `src/content/marketing/careers.ts` files in sync and update
the current openings message when hiring begins.

## Folder structure

- `src/app` — routes. Route groups keep public marketing pages, auth pages, and the client/driver workspaces separate:
  - `(marketing)` for localized Express pages at `/de` and `/en`, About, Careers and legal pages
  - `(app)/(auth)` for login, registration and recovery
  - `(app)/(client)` for booking, orders and invoices
  - `(app)/(driver)` for mobile-first driver PWA jobs and proof of delivery
  - `api` for auth, session, proxy, enquiry and privacy route handlers
- `src/features/<area>` — area-specific API calls, React Query hooks, Zod schemas, and components.
- `src/components/ui` — small reusable UI primitives.
- `src/components/layout` — role shells, page headers, and loading/empty/error states.
- `src/lib/api` — backend fetch/proxy helpers and browser `apiFetch` error handling.
- `src/lib/auth` — HTTP-only `soflott_session` cookie encoding and public session helpers.
- `src/lib/format.ts` — German date and EUR formatting.
- `src/types/api.ts` — frozen frontend copy of the backend contract. Do not edit casually.

Some feature and route folders have their own READMEs. Start with the index below.

## Auth, session, and proxy flow

1. The browser posts credentials to `/api/auth/login` or registration data to `/api/auth/register`.
2. That Next.js route calls the ASP.NET backend server-side (`/api/auth/login` or `/api/auth/register/client`). Driver accounts are created in the admin console.
3. The backend returns an `AuthResponse` with a JWT. Next.js stores it in an HTTP-only base64url cookie named `soflott_session`.
4. The browser only receives the safe public `Session` (`userId`, `email`, `fullName`, `role`, optional `clientId`, `expiresAtUtc`).
5. Client components call `/api/proxy/<backend-path>` through React Query hooks. The proxy reads the cookie and forwards the JWT to the backend.
6. `middleware.ts` protects `/client` and `/driver`, redirects anonymous users to `/login?redirectTo=...`, redirects signed-in users away from auth pages, and enforces role boundaries.
7. Administrators use the separate internal console in `apps/admin`. This portal's `/api/auth/login` answers `403` for `Admin` accounts, and `getSession()`/middleware/proxy treat an Admin cookie as signed out.

## Environment variables

Copy `.env.example` to `.env.local` if you need local overrides.

| Variable | Purpose | Default |
| --- | --- | --- |
| `NEXT_PUBLIC_SITE_URL` | Public site origin used by metadata and SEO routes | `http://localhost:3000` |
| `SOFLOTT_API_BASE_URL` | ASP.NET backend base URL used only by Next.js server route handlers | `http://localhost:5235` |
| `TURNSTILE_SITEKEY` | Public widget key injected by the frontend server | Set a separate development widget key locally |
| `TURNSTILE_PROXY_SECRET`, `TURNSTILE_ADAPTER_SECRET` | Server-only trusted forwarding credentials | unset |
| `SOFLOTT_ALLOWED_ORIGINS` | Additional accepted frontend origins for enquiry submissions | unset |
| `NEXT_PUBLIC_GA_MEASUREMENT_ID` | GA4 ID; loaded only after Analytics consent | unset (off) |
| `NEXT_PUBLIC_GOOGLE_ADS_ID` | Google Ads ID; loaded only after Marketing consent | unset (off) |
| `NEXT_PUBLIC_META_PIXEL_ID` | Meta pixel ID; loaded only after Marketing consent | unset (off) |
| `NEXT_PUBLIC_LINKEDIN_PARTNER_ID` | LinkedIn Insight Tag ID; loaded only after Marketing consent | unset (off) |
| `NEXT_PUBLIC_CONSENT_EVIDENCE` | Set to `false` to stop sending consent decisions to the API | on |

## Cookie consent and privacy

`src/features/privacy` implements the GDPR/TDDDG consent system from
`FeatureSpecs/Cookie_PrivacySpec.txt` on the public marketing site.

- **Categories:** Necessary (always on), Analytics, Ads & Marketing, Preferences.
  The decision is stored in the first-party `soflott_consent` cookie (180 days,
  `SameSite=Lax`, notice version `1.0`). A missing, malformed, expired or
  other-version cookie counts as "no consent" and shows the banner again;
  raise `CONSENT_VERSION` in `lib/consent-model.ts` to force fresh consent.
- **Nothing optional runs before consent.** `ConsentScripts` mounts Google
  Consent Mode v2 with every signal `denied`, and loads GA4, Google Ads, Meta,
  LinkedIn and Vercel Analytics only when the visitor allows the category *and*
  the ID is configured. Withdrawing consent deletes the category's cookies and reloads.
- **UI:** `CookieBanner` (equal-weight Accept all / Reject optional / Settings),
  `CookieSettingsDialog`, the `/legal/cookies` page and a footer link that
  reopen the settings at any time. Texts live in `src/content/privacy`.
- **Evidence and requests:** each decision is posted best-effort to
  `/api/privacy/consent`; the privacy page hosts a data-subject request form and
  status lookup (`/api/privacy/data-request`). See `docs/API-CONTRACT.md`.
- **Legal pages:** `src/content/marketing/legal-de.ts` / `legal-en.ts` hold the
  20-section privacy policy, an AGB draft and the cookie page. They show a
  "draft" banner until `NEXT_PUBLIC_LEGAL_REVIEWED=true`.
- **Portal locale cookie:** `soflott_locale` is a Preferences cookie. Without
  Preferences consent it is session-only, and the consent enforcer deletes it.
- Only the marketing layout mounts the banner; the client/driver portal and the
  admin console set no optional cookies.

Run the consent tests with `node --test src/features/privacy/lib/consent.test.mjs`.

## Running locally

From `apps/web`:

```bash
npm ci
test -e .env.local || cp .env.example .env.local
npm run dev
```

Open `http://localhost:3000`. The backend should run separately for interactive
data, but `npm run build` does not fetch backend data. Follow the
[root quick start](../../README.md#getting-started) for API configuration and
the [security guide](../api/src/soFlottOS.Api/Services/Security/README.md#turnstile)
for the separate development widget needed for login and enquiries.

## Client booking

Get quote validates pickup and drop-off street, house number, postal code and
city, then sends the composed addresses to the API for geocoding and pricing.
Booking requires a successful quote for the current addresses and the remaining
shipment and contact details. Changing an address requires a new quote; booking
availability is checked before quoting and again before submission. The UI
shows validation and API errors.

## Checks

```bash
npm run lint
npm run typecheck
npm run build
```

See the [repository test guide](../../README.md#testing) for frontend unit and
browser tests.

## Documentation index

- [Marketing routes](src/app/(marketing)/README.md) and
  [marketing components and enquiry setup](src/features/marketing/README.md).
- [Content and translations](src/content/README.md),
  [client feature](src/features/client/README.md), and
  [driver feature](src/features/driver/README.md).
- [API contract](../../docs/API-CONTRACT.md) and [API setup](../api/README.md).
