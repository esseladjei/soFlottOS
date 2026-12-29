// ---------------------------------------------------------------------------
// Picks the right translation for a language.
//
// Usage inside a server component:
//   const t = getMarketingContent(locale);
//   <h1>{t.home.hero.headlineLead}</h1>
// ---------------------------------------------------------------------------

import { de } from "@/content/marketing/de";
import { en } from "@/content/marketing/en";
import { aboutContent } from "@/content/marketing/about";
import type { MarketingContent } from "@/content/marketing/types";
import type { Locale } from "@/i18n/config";

const dictionaries: Record<Locale, MarketingContent> = { de, en };

export function getMarketingContent(locale: Locale): MarketingContent {
  const content = dictionaries[locale];
  return {
    ...content,
    pages: {
      ...content.pages,
      about: {
        label: aboutContent[locale].label,
        meta: aboutContent[locale].meta,
        hero: {
          eyebrow: aboutContent[locale].label,
          title: aboutContent[locale].title,
          intro: aboutContent[locale].intro,
        },
        blocks: [],
      },
    },
  };
}

export type { MarketingContent };
