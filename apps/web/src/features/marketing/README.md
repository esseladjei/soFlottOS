# Marketing feature

Components that render the public website. Copy lives in
`src/content/marketing`; these files only decide the look.

| File | Purpose |
| --- | --- |
| `components/marketing-page.tsx` | Renders any page: division sub-nav, hero, blocks, closing CTA, JSON-LD |
| `components/landing-hero.tsx` | Wide corporate and Digital landing heroes with localized artwork and division-specific CTAs |
| `components/express-visual.tsx` | Localized Express artwork; static image dimensions and automatic height preserve the full image without cropping or stretching |
| `components/digital-visual.ts` | Localized Digital hero and service artwork |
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

The corporate and Digital overview heroes display wide, uncropped artwork below
the localized headline and action links. The corporate hero uses
`soFlott_divisions_de-4.png` / `soFlott_divisions_en-4.png`; the Digital overview
uses `hero_digital_de_3.png` / `hero_digital_en_4.png`. Static image imports
provide intrinsic dimensions and the hero image loads with priority.
Corporate and Digital artwork is capped at 1240px wide; the Express overview
artwork is capped at 36rem. Original proportions are preserved to reduce height
without cropping embedded labels. Digital hero actions remain in one row,
with labels wrapping within their buttons on small screens.
The Express overview uses its localized delivery artwork in an orange-gradient
frame. The content-and-artwork entrance is disabled for reduced-motion
preferences; there is no automatic rotation.

## Enquiry forms (Phase 1)

There is no enquiry backend yet. Forms validate in the browser and open the
visitor's email program with a prepared message to the division inbox
(`NEXT_PUBLIC_EXPRESS_EMAIL`, `NEXT_PUBLIC_DIGITAL_EMAIL`, general enquiries use
`NEXT_PUBLIC_CONTACT_EMAIL`). Nothing is stored. To add a backend later,
replace `submitEnquiry` in `enquiry-form.tsx`.
`/express/request-a-quote?type=subcontracting` preselects the subcontracting form.

## Legal pages

The imprint is filled from `siteConfig` (`NEXT_PUBLIC_LEGAL_*`,
`NEXT_PUBLIC_ADDRESS_*`); empty values show "to be completed". A draft banner
appears on `/legal/*` until `NEXT_PUBLIC_LEGAL_REVIEWED=true`.

The navigation logo is `public/logo/soFlott_arrow_nav.png`.
