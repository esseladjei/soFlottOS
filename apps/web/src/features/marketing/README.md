# Marketing feature

Components that render the public website. Copy lives in
`src/content/marketing`; these files only decide the look.

| File | Purpose |
| --- | --- |
| `components/marketing-page.tsx` | Renders any page: division sub-nav, hero, blocks, closing CTA, JSON-LD |
| `components/landing-hero.tsx` | Wide corporate landing hero with localized artwork and division-specific CTAs |
| `components/express-visual.tsx` | Localized Express artwork; static image dimensions and automatic height preserve the full image without cropping or stretching |
| `components/marketing-visual.tsx` | Shared responsive image renderer with a localized AI-generated disclosure |
| `components/service-area-map.tsx` | Localized schematic of the Express focus region, without external map requests or fixed coverage boundaries |
| `components/ai-generated-label.tsx` | Branded AI-generated disclosure for public marketing artwork |
| `components/blocks.tsx` | One renderer per content block kind (`cards`, `links`, `divisions`, `steps`, `compare`, `checklist`, `text`, `notice`, `faq`, `form`, `contact`, `imprint`) |
| `components/enquiry-form.tsx` | Express quote / subcontracting, Digital proposal and contact forms |
| `components/marketing-nav.tsx`, `marketing-menu.tsx` | Corporate top navigation + mobile menu |
| `components/division-subnav.tsx` | Second nav bar inside soFlott Express / soFlott Digital |
| `components/marketing-footer.tsx` | Express footer with courier links, contact details and a small cross-link to Digital |
| `components/structured-data.tsx` | Organization, WebSite, Service, FAQPage, BreadcrumbList JSON-LD |
| `lib/theme.ts` | Colours per division (Express orange, Digital sky, corporate stone) |
| `lib/seo.ts`, `lib/links.ts` | Metadata/hreflang and link resolution |

## Search and sharing

Each localized page supplies its own title and description. The metadata helper
adds canonical URLs, language alternates and social sharing images. Set
`NEXT_PUBLIC_SITE_URL` to the public site origin in production; otherwise these
URLs default to localhost. The sitemap omits modification dates because the site
does not currently track when individual pages were last changed.

Express pages use localized Open Graph and Twitter images at
`/social/express/<locale>`. They use the existing logo and orange-700 theme
colour. Digital has its own image routes in `apps/digital`, using sky-700.
Set each application's own production origin.

The corporate overview hero displays wide, uncropped artwork below the localized
headline and action links. Static image imports provide intrinsic dimensions and
the hero image loads with priority. Corporate artwork is capped at 1240px wide;
the Express overview artwork is capped at 36rem. Original proportions are
preserved to reduce height without cropping embedded labels.
The Express overview uses its localized delivery artwork in an orange-gradient
frame. The content-and-artwork entrance is disabled for reduced-motion
preferences; there is no automatic rotation.

## Enquiry forms

Forms submit to the same-origin `POST /api/enquiries` adapter, which forwards to
the existing API using `SOFLOTT_API_BASE_URL`. The API validates fields, privacy
consent and a single-use Cloudflare Turnstile token, then sends through Resend
from `dispatch@soflott.de` to `info@soflott.de`. Subjects start with
`New business enquiry – soFlott Express`; Reply-To is the visitor's address.
All former email links now lead to a localized enquiry form, including legal
and footer links. The API owns routing; public email settings only affect
displayed contact details, not delivery.

Set `TURNSTILE_SITEKEY=0x4AAAAAAHEXYNAhuh_cx5cO` on the frontend before building;
the server root shell injects the public key into the shared security component.
There is no client fallback. Enquiries use the explicit `contact` action; B2B
login, account creation and recovery use `login`, `signup` and `password_reset`.
Configure `TURNSTILE_SECRET`, `TURNSTILE_EXPECTED_HOSTNAMES` and
`TURNSTILE_EXPECTED_ACTIONS` on the API. Verification failures return generic
403 responses. See the API's `Services/Security/README.md` for trusted visitor-IP,
manual existing-widget setup, deployment and local-test configuration.
Missing backend secrets/failed verification block submission. Each form retains
its widget ID and calls `turnstile.reset` after an attempt. The form retains details on
failure and requires a fresh challenge on retry; success is shown only after
Resend accepts the email. Enquiries are not stored in the application database.
The existing division themes, typography and layout are preserved; sending
feedback uses accessible status/alert panels and prevents duplicate clicks.
`/express/request-a-quote?type=subcontracting` preselects the subcontracting form.

## Legal pages

The imprint is filled from `siteConfig` (`NEXT_PUBLIC_LEGAL_*`,
`NEXT_PUBLIC_ADDRESS_*`); empty values show "to be completed". A draft banner
appears on `/legal/*` until `NEXT_PUBLIC_LEGAL_REVIEWED=true`.

The navigation logo is `public/logo/soFlott_arrow_nav.png`.
