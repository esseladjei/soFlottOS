# Digital marketing site

The localized public site is served from `/en` and `/de`. Routes, page copy,
metadata and legal content live in `src/i18n/routes.ts` and
`src/content/marketing`.

`components/digital-home.tsx` provides the Digital homepage, including localized
approach and engagement copy. The hero and service list use the localized marketing
content; the navigation and footer link to the same homepage sections.
`components/digital-capabilities.tsx` describes the localized engineering,
cloud, data and AI capabilities and provides a concise technology overview.
Public marketing artwork carries a small localized AI-generated label in the
division's accent color.
The engagement section describes the markets Digital welcomes enquiries from;
it does not imply local offices. English is the `x-default` language alternate.
`marketing-page.tsx` and `blocks.tsx` render service, contact and legal pages.
`testimonials-page.tsx` presents the client-approved endorsements in English
and identifies the German quotations as translations. It also distinguishes
the in-house soFlottOS project from client testimonials.
`marketing-nav.tsx` and `digital-navigation.tsx` provide the responsive
navigation. `structured-data.tsx` supplies the site's structured data.
The footer links to Digital content and includes a small localized cross-link
to the Express site.
The Digital navigation and browser icons are derived from the supplied blue
logo in `public/logo`; social images use `soFlott_arrow.png`.
The homepage uses a cropped, optimized copy of the supplied Digital hero
artwork; its gradient treatment and entrance animation require no animation
library and respect reduced-motion preferences. Two additional cropped Digital
images link to software development and maintenance; their hover and keyboard
focus motion is also disabled for reduced-motion preferences. The hero's
connected-systems illustration uses localized labels and existing Lucide icons.

Enquiry forms submit through the same-origin `POST /api/enquiries` adapter to
the API configured by `SOFLOTT_API_BASE_URL`. The backend validates fields,
privacy consent and Cloudflare Turnstile, then uses the existing Resend sender
from `digital@soflott.com` to `info@soflott.de` with subject
`New contract enquiry – soFlott Digital`. Reply-To is the visitor's address.
All former email links lead to a localized enquiry form. Success appears only
after provider acceptance; failures retain details and require a fresh
challenge. Enquiries are not stored in the application database.

Set `TURNSTILE_SITEKEY=0x4AAAAAAHEXYNAhuh_cx5cO` before building. The root shell
injects this public key into the shared security component; there is no
hardcoded client fallback. All enquiries use the explicit `contact` action.
Set `TURNSTILE_SECRET`, `TURNSTILE_EXPECTED_HOSTNAMES` and
`TURNSTILE_EXPECTED_ACTIONS=login,signup,contact,password_reset` on the API.
Allow the actual frontend hostname on the widget and API. See the API's
`Services/Security/README.md` for manual existing-widget setup, trusted visitor-IP
forwarding and local-test configuration. Missing backend secrets
or failed verification block submission. Each form retains its widget ID and
calls `turnstile.reset` after an attempt. Existing themes, typography and layout
are preserved, with accessible status/alert feedback and duplicate-click protection.

B2B accounts remain on the Express portal; Digital does not expose separate
login or registration routes.

Legal values continue to
come from `siteConfig`. Set `NEXT_PUBLIC_SITE_URL` to the public origin for
canonical URLs and sharing metadata.
The Digital inbox defaults to `digital@soflott.com`. Set
`NEXT_PUBLIC_DIGITAL_EMAIL` accordingly in the Digital deployment before
building, because public environment variables override the default.
