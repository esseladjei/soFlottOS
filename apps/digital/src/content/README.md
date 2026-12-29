# content

Much of the public website text lives here. Some specialized marketing
components also contain localized copy. Digital is a standalone marketing
site; customer and driver portals run in `apps/web`.

```
content/marketing/        public website (/de/..., /en/...)
  types.ts   the shape every translation must have (TypeScript enforces it)
  de.ts      German copy - the default language
  en.ts      English copy
  index.ts   getMarketingContent(locale) -> the right file

content/app/              shared application text retained in this deployment
```

## Reading a translation

| Where | Marketing |
| --- | --- |
| Server component | `getMarketingContent(locale)` (locale comes from the URL) |
| Client component | passed down as a prop or defined in a specialized component |

## Changing the wording

Locate the content before editing:

- Service pages and case studies: `marketing/de.ts` and `en.ts`.
- Legal pages: `marketing/legal-de.ts` and `legal-en.ts`.
- About and Careers: `marketing/about.ts` and `careers.ts`. These are mirrored
  in `apps/web`; keep both sites aligned.
- Homepage approach, engagement and pricing: `src/features/marketing/components/digital-home.tsx`;
  capabilities and testimonials have their own components in the same folder.

Keep both languages in sync. For page publication and links, see the
[marketing route guide](../app/(marketing)/README.md).

## Adding a new section

1. Add the field to `types.ts`.
2. Add the German text to `de.ts`.
3. Add the English text to `en.ts` - if you forget, `npm run typecheck` fails.
4. Render it in the matching component.

## Before going live

Keep both language versions and claims aligned. Phone number, e-mail address
and company details come from `src/lib/site.ts`.
