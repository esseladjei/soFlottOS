# soFlott Digital

Independent Next.js marketing site for `soflott.com`. English and German
pages are at `/en` and `/de`; service URLs retain the `/digital/` prefix.
It has no customer or driver portal, manifest, or service worker. Express
and its portal remain in `apps/web`.

The bilingual company About page is published at `/de/about` and `/en/about`
on both sites. Its content and component are mirrored in each app because the
sites deploy independently; update both copies together.
The Careers page at `/de/careers` and `/en/careers` follows the same pattern:
keep the mirrored `src/content/marketing/careers.ts` files in sync and update
the current openings message when hiring begins.

From `apps/digital`:

```sh
npm ci
test -e .env.local || cp .env.example .env.local
npm run dev
```

The local server listens on port 3002. Set `NEXT_PUBLIC_SITE_URL` to
`https://soflott.com` at build time in production. Configure the API endpoint
and privacy settings for this deployment. Optional analytics identifiers are
independent of Express and only load with consent.

The enquiry form submits to a same-origin adapter, which forwards to the API.
Success indicates email-provider acceptance, not confirmed inbox delivery.
The API, email configuration and a separate development Turnstile widget are
needed for a real local submission. Follow the [root quick start](../../README.md#getting-started)
and [enquiry setup guide](src/features/marketing/README.md).
Legal texts remain drafts and need review before deployment.

## Folder structure

- `src/app/(marketing)` — localized public routes; `src/app/api` contains
  enquiry and privacy adapters.
- `src/features/marketing` — homepage, service, contact and legal page renderers.
- `src/content/marketing` — localized page and legal content, plus shared
  About and Careers copy.
- `src/i18n` — locales, route keys and the list of pages published by this site.
- `src/components` and `src/lib` — shared UI and server-side helpers.

## Checks and documentation

Run `npm run check` from this directory for lint, type-check and build. The
[repository test guide](../../README.md#testing) lists unit and browser tests.

- [Marketing routes](src/app/(marketing)/README.md).
- [Homepage, testimonials and enquiry configuration](src/features/marketing/README.md).
- [Content and translations](src/content/README.md).
- [API setup](../api/README.md) and [repository deployment notes](../../README.md#public-website-deployments).

## International search

The English site addresses international business enquiries, including the
United States, Ireland and the UAE; the German site serves German-language
visitors. Both use language-level alternates rather than duplicate country
landing pages. International availability and commercial terms are agreed
per engagement; the site does not claim offices in its target markets.

After deployment, verify `https://soflott.com` in Google Search Console and
Bing Webmaster Tools, submit `/sitemap.xml`, and check indexing and search
performance by country and query. Review relevant AI-search prompts in each
target market periodically; rankings and citations are not guaranteed.
