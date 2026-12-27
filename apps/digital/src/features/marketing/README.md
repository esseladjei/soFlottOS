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

The enquiry forms currently open the visitor's email application with a
prepared message; they do not submit to a backend. Legal values continue to
come from `siteConfig`. Set `NEXT_PUBLIC_SITE_URL` to the public origin for
canonical URLs and sharing metadata.
The Digital inbox defaults to `digital@soflott.com`. Set
`NEXT_PUBLIC_DIGITAL_EMAIL` accordingly in the Digital deployment before
building, because public environment variables override the default.
