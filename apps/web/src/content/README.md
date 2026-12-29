# content

Much of the visible text lives here. The public website and the signed-in
portal use separate dictionaries; some specialized marketing components also
contain localized copy.

```
content/marketing/        public website (/de/..., /en/...)
  types.ts   the shape every translation must have (TypeScript enforces it)
  de.ts      German copy - the default language
  en.ts      English copy
  index.ts   getMarketingContent(locale) -> the right file

content/app/              login, register and the client/driver portal
  types.ts   the shape every translation must have, incl. enum and form labels
  de.ts      German copy - the default language
  en.ts      English copy
  index.ts   getAppContent(locale) -> the right file
```

## Reading a translation

| Where | Marketing | Application |
| --- | --- | --- |
| Server component | `getMarketingContent(locale)` (locale comes from the URL) | `getAppContent(await getRequestLocale())` |
| Client component | passed down as a prop | `useAppContent()` |

Dates, prices and distances come from `useFormatters()` (client) or
`lib/format.ts` (server), so they follow the same language.

## Changing the wording

Locate the content before editing:

- Express services and general page content: `marketing/de.ts` and `en.ts`.
- Legal pages: `marketing/legal-de.ts` and `legal-en.ts`.
- About and Careers: `marketing/about.ts` and `careers.ts`. These are mirrored
  in `apps/digital`; keep both sites aligned.
- Portal text: `app/de.ts` and `app/en.ts`.
- Some specialized sections keep their bilingual copy in their component;
  inspect `src/features/marketing/components` when it is not in a dictionary.

Keep both languages in sync. For page publication and links, see the
[marketing route guide](../app/(marketing)/README.md).

## Adding a new section

1. Add the field to `types.ts`.
2. Add the German text to `de.ts`.
3. Add the English text to `en.ts` - if you forget, `npm run typecheck` fails.
4. Render it in the matching component.

## Before going live

The marketing copy is tailored to the initial Augsburg, Mering and Munich
service area. Keep both language files aligned when changing regional details.
Phone number, e-mail address and company details come from `src/lib/site.ts`.
