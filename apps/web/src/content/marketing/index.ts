// ---------------------------------------------------------------------------
// Picks the right translation for a language.
//
// Usage inside a server component:
//   const t = getMarketingContent(locale);
//   <h1>{t.home.hero.headlineLead}</h1>
// ---------------------------------------------------------------------------

import { de } from "@/content/marketing/de";
import { en } from "@/content/marketing/en";
import type { MarketingContent } from "@/content/marketing/types";
import type { Locale } from "@/i18n/config";

const dictionaries: Record<Locale, MarketingContent> = { de, en };

export function getMarketingContent(locale: Locale): MarketingContent {
  const content = dictionaries[locale];
  const isGerman = locale === "de";
  return {
    ...content,
    pages: {
      ...content.pages,
      about: {
        label: isGerman ? "Über uns" : "About",
        meta: {
          title: isGerman ? "Über soFlott Express" : "About soFlott Express",
          description: isGerman ? "Erfahren Sie mehr über soFlott Express und unsere Kurier- und Logistikleistungen für Unternehmen." : "Learn about soFlott Express and our courier and logistics services for businesses.",
        },
        hero: {
          eyebrow: "soFlott Express",
          title: isGerman ? "Kurier und Logistik für Unternehmen." : "Courier and logistics for businesses.",
          intro: content.common.divisionOf,
          primaryCta: { label: isGerman ? "Transport anfragen" : "Request a delivery", page: "express/request-a-quote" },
        },
        blocks: [{
          kind: "text",
          title: isGerman ? "Unsere Leistungen" : "Our services",
          paragraphs: [isGerman ? "soFlott Express bietet B2B-Kurierzustellungen, vertragliche Touren und Logistik-Subunternehmerleistungen." : "soFlott Express offers B2B courier deliveries, contracted routes and logistics subcontracting."],
        }],
      },
    },
  };
}

export type { MarketingContent };
