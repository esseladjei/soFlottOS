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

### Production enquiry origin setup

On the Digital frontend deployment, configure its canonical public URL and
every origin that actually serves the form. `www` and the apex domain are
distinct:

```dotenv
NEXT_PUBLIC_SITE_URL=https://www.soflott.com
SOFLOTT_ALLOWED_ORIGINS=https://soflott.com,https://www.soflott.com
SOFLOTT_API_BASE_URL=https://api.soflott.de
```

Use the real canonical URL and remove origins that do not serve the site.
Values are comma-separated full origins, including `https://` and any
non-default port. The adapter accepts the configured `NEXT_PUBLIC_SITE_URL`
and `SOFLOTT_ALLOWED_ORIGINS`; it does not trust incoming forwarded host
headers. In production, requests with an Origin header are rejected if neither
setting contains a valid origin. Outside production, the request URL is used
as a fallback. Invalid configured URLs are logged and ignored.

On the API, `TURNSTILE_EXPECTED_HOSTNAMES` must include all actual hostnames
serving protected forms (without scheme or port), including `www` and admin
hosts where applicable. Add those serving hosts to the Cloudflare widget.
See the [security deployment guide](../../../../api/src/soFlottOS.Api/Services/Security/README.md)
for secrets, visitor-IP forwarding and rollout. Set `TURNSTILE_SITEKEY` on
the frontend and `TURNSTILE_SECRET` and `TURNSTILE_EXPECTED_ACTIONS` on the API
as described there; do not put secrets in frontend public variables.

Rebuild/redeploy the frontend after changing environment variables, restart the
API if its settings changed, refresh the page, and test a real enquiry and inbox
delivery. If `POST /api/enquiries` returns `403` with code
`ENQUIRY_ORIGIN_REJECTED`, inspect the **frontend server logs** for
`Enquiry origin rejected` and compare the received and allowed origins. This
rejection occurs before the request reaches the API. A green Turnstile widget
or a healthy API does not prove that the origin check or email delivery works.
For other 403 responses, check the API's Turnstile rejection logs. Do not log
or share tokens, secrets, or form contents while troubleshooting.

Legal values continue to
come from `siteConfig`. Set `NEXT_PUBLIC_SITE_URL` to the public origin for
canonical URLs and sharing metadata.
The Digital inbox defaults to `digital@soflott.com`. Set
`NEXT_PUBLIC_DIGITAL_EMAIL` accordingly in the Digital deployment before
building, because public environment variables override the default.
