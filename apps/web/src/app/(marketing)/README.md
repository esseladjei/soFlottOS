# Marketing routes

The Express public website, in German and English. No session is required.
Digital is deployed separately from `apps/digital`.

```
[locale]/layout.tsx          <html lang>, nav, footer, Organization JSON-LD
[locale]/[[...slug]]/page.tsx every public page (statically generated)
```

Published page keys are listed in `src/i18n/routes.ts`:

| Area | Paths |
| --- | --- |
| Express | `/de`, `/de/express/direct-b2b-delivery`, `…/logistics-subcontracting`, `…/contracted-delivery-routes`, `…/service-areas`, `…/how-it-works`, `…/request-a-quote`, `…/contact` |
| Company and legal | `/de/about`, `/de/careers`, `/de/legal/imprint`, `/de/legal/privacy`, `/de/legal/terms`, `/de/legal/cookies` |

The same paths are available under `/en`. Unpublished keys and unknown paths
return 404 unless handled by a redirect in `next.config.ts`. Old Digital URLs
redirect to the separately deployed Digital site.

To add a page:

1. Add its key to the appropriate list in `src/i18n/routes.ts` and include it
   in `publishedPages`; a typed key alone does not publish a page.
2. Add the page entries in `src/content/marketing/de.ts` and `en.ts`. If the
   page has a specialized renderer, also implement its component and content.
3. Add navigation or footer links explicitly if needed. Review breadcrumbs,
   metadata, `noindexPages`, sitemap and language links for the new page.
4. Run type-check and relevant route tests. See the [content guide](../../content/README.md)
   and [test guide](../../../../../README.md#testing).
