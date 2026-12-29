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

```sh
npm install
cp .env.example .env.local
npm run dev
npm run check
```

The local server listens on port 3002. Set `NEXT_PUBLIC_SITE_URL` to
`https://soflott.com` at build time in production. Configure the API endpoint
and privacy settings for this deployment. Optional analytics identifiers are
independent of Express and only load with consent.

The existing enquiry form opens a prepared email; it does not submit to a
server or confirm delivery. Legal texts remain the existing drafts and need
review for this deployment. See `docs/division-split-audit.md` and the
deployment notes in the repository README before going live.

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
