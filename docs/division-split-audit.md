# Division split: pre-implementation audit

Baseline: `develop` at `0e1dffc`. The specification is
`FeatureSpecs/soFlottDivision_Split.txt`. Legal information remains as
currently configured until the owner completes it.

## Architecture and functionality

- `apps/web` is a Next.js 16 App Router application using npm, React 19,
  TypeScript and Tailwind CSS. Its public pages are statically generated from
  `src/i18n/routes.ts` and the German and English content files in
  `src/content/marketing`. The same application hosts authentication, client
  and driver routes, PWA assets, privacy request handlers and an API proxy.
- `/` selects a language in middleware. `/de` and `/en` are corporate
  landing pages; division pages are under their respective locale and
  `/express` or `/digital` prefix. The portal routes are not locale-prefixed.
  `next.config.ts` also contains redirects from earlier routes.
- The public shell uses the corporate navigation, a division sub-navigation
  and a footer linking to both divisions. Each division has separate hero
  artwork, content, service pages and contact/quote pages. Shared legal and
  corporate content also describes both divisions.
- Metadata, canonical URLs, hreflang, social images, JSON-LD, sitemap and
  robots are generated in the web app. Their single origin comes from
  `NEXT_PUBLIC_SITE_URL`. The sitemap excludes Digital case studies, which
  are noindex pending real examples. The owner confirmed Augsburg, Mering and
  Munich as the default Express service areas.
- Optional GA4 and advertising scripts are gated by cookie consent; Vercel
  Analytics is also consent-gated. Consent evidence and data-subject requests
  use the existing API. The public enquiry forms do **not** submit to a
  server: they open a prepared `mailto:` message and cannot verify delivery.
  There is no server-side enquiry validation or spam protection.
- Legal pages are drafts until reviewed. The imprint and `siteConfig` contain
  a mix of defaults and fields awaiting confirmation; the privacy notice
  describes the current portal, mailto forms, hosting and tracking. It cannot
  automatically describe two changed deployments or a new form backend.
- `apps/admin` and `apps/api` are separate applications. The web portal depends
  on the API and must remain usable during the migration. Existing security
  headers, authentication, cookies, PWA, privacy controls and portal links must
  not be dropped simply to split the public site.

## Confirmed portal ownership

The customer portal, booking, orders, invoices and driver portal belong to
**soFlott Express**. The Express deployment on `soflott.de` must retain the
existing portal, its authentication and password recovery, `/api/*` handlers,
service worker and manifest. Digital must not expose a duplicate portal or
depend on an Express deployment to render its public pages. The installable
PWA is an Express feature for customers booking on their phones and for
drivers; Digital does not need a manifest or service worker.

The API currently has one `Email:FrontendBaseUrl` for transactional links,
password reset links (including admin password recovery) and email branding.
It must continue to point to the Express portal origin, not `soflott.com`;
verify the admin recovery flow as well as customer and driver links when
deploying. The API's CORS allowlist and server-side `SOFLOTT_API_BASE_URL`
must be checked against the actual deployment and integrations rather than
assuming that moving marketing pages moves the API.

Retain the existing first-party portal URL and cookie behavior on `soflott.de`;
changing hosts would require explicit session, password reset and PWA migration
testing. Digital needs its own appropriate privacy and consent implementation,
without copying portal-specific claims blindly.

## Image migration

The owner confirmed that the `soFlott_divisions_de-*` and
`soFlott_divisions_en-*` artwork is common to both divisions. Preserve all
variants in both projects, even if a particular image is not currently used.
Preserve all of `apps/web/public/images/express/` for Express and all of
`apps/web/public/images/digital/`, together with `soFlott_digital_app1.png`
and `soFlott_digital_app2.png`, for Digital. Keep the existing `soFlott_image1`
through `soFlott_image4` files until their ownership is established rather than
discarding them.

The current image maps are `express-visual.tsx` and `digital-visual.ts`.
`landing-hero.tsx` imports the German `soFlott_divisions_de-5.png` and
English `soFlott_divisions_en-3.png` shared images. Preserve relative paths or
update the static imports when moving files. Both applications must carry their
own public assets and build without depending on the other's deployment.
The Digital assets and all shared division images have been copied to
`apps/digital`; the original Express and shared assets remain in `apps/web`.

## URL inventory and proposed destinations

The table applies to both `/de` and `/en`. Destinations are proposed migration
targets. The redirects are implemented in source but are not yet deployed.
Retaining existing localized paths on the destination minimizes URL churn.

| Existing path after locale | Proposed destination |
| --- | --- |
| `/` | Express homepage on `soflott.de`; Digital homepage must be published independently on `soflott.com` |
| `/express` | Localized Express homepage on `soflott.de` |
| `/express/direct-b2b-delivery`, `/express/logistics-subcontracting`, `/express/contracted-delivery-routes`, `/express/service-areas`, `/express/how-it-works`, `/express/request-a-quote`, `/express/contact` | Same localized path on `soflott.de` |
| `/digital` | Localized Digital homepage on `soflott.com` |
| `/digital/it-consulting`, `/digital/software-development`, `/digital/api-integration`, `/digital/application-modernisation`, `/digital/contract-software-engineering`, `/digital/support-and-maintenance`, `/digital/request-a-proposal`, `/digital/contact` | Same localized path on `soflott.com`; redirect directly from `soflott.de` |
| `/digital/case-studies` | Same localized path on `soflott.com`, remaining noindex until real approved material exists |
| `/about`, `/contact` | Express-specific about page and a redirect to Express contact on `soflott.de` |
| `/legal/imprint`, `/legal/privacy`, `/legal/terms`, `/legal/cookies` | Domain-specific reviewed versions on both domains; retain paths on `soflott.de` |

Existing non-localized `/platform`, `/operations`, `/security`,
`/datenschutz`, `/impressum`, `/agb` and `/cookie-einstellungen` redirects,
and localized `/services`, `/industries`, `/pricing`, `/platform` and
`/security` redirects, must be preserved or updated to point directly to the
appropriate final destination. `/login`, `/register`, password recovery,
`/client/*`, `/driver/*`, `/offline` and `/api/*` must continue to work on
the portal's existing origin. Query strings on enquiry URLs must be preserved.

## Content and launch decisions

- The corporate homepage, top navigation, footer, legal text and social image
  mix the divisions. They need division-specific replacements, not merely
  different domains pointing at the same pages.
- Existing service copy can be reused after reviewing its claims. Avoid
  publishing new industry, location, technology or case-study pages until
  their factual basis is confirmed. Do not retain unsupported area claims in
  metadata or structured data.
- The owner will complete the outstanding legal details later. Preserve the
  existing legal information in the meantime. Confirm domain ownership,
  hosting, email recipients and Search Console/analytics access.
- A production enquiry system needs an approved delivery provider, monitored
  recipients, abuse controls, retention policy and updated privacy notice.
  A `mailto:` handoff is not a confirmed enquiry submission.
- The Digital privacy notice must be reviewed against its own hosting,
  analytics, forms and integrations. Separate analytics identifiers, consent
  behavior and domain-specific search properties must be configured and
  verified. Conversion events must only fire on confirmed server acceptance
  and must not include personal data.

The existing service-area content and fallback are retained as requested.

## Verification still required before launch

Independently build both applications; exercise all public routes, portal
flows, enquiry validation and delivery, old redirects and query strings.
Inspect rendered metadata, canonical and reciprocal language URLs, JSON-LD,
sitemaps and robots on both domains. Test keyboard and mobile behavior,
consent and event delivery. Run accessibility and production Lighthouse/Core
Web Vitals measurements, and validate structured data with external validators.
The existing files and successful builds alone do not establish any of these
production outcomes.
