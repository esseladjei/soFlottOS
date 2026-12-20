# soFlott Digital

Independent Next.js marketing site for `soflott.com`. English and German
pages are at `/en` and `/de`; service URLs retain the `/digital/` prefix.
It has no customer or driver portal, manifest, or service worker. Express
and its portal remain in `apps/web`.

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
