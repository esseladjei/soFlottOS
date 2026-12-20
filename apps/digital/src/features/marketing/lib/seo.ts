// ---------------------------------------------------------------------------
// Everything Google needs, in one helper.
//
// `buildPageMetadata` produces the <title>, <meta description>, keywords, the
// canonical URL, the hreflang alternates (de / en / x-default) and the Open
// Graph + Twitter cards for a single marketing page.
//
// Why hreflang matters: it tells Google that /de/express and /en/express are
// the SAME page in two languages, so they do not compete with each other.
// ---------------------------------------------------------------------------

import type { Metadata } from "next";
import type { PageMeta } from "@/content/marketing/types";
import { locales, openGraphLocales, type Locale } from "@/i18n/config";
import { localePath, type MarketingPage } from "@/i18n/routes";
import { siteConfig } from "@/lib/site";

/** Absolute URL for a marketing page, e.g. https://example.com/de/express */
export function absoluteUrl(path: string): string {
  return new URL(path, siteConfig.url).toString();
}

/** Language alternates and the English fallback for unmatched languages. */
export function languageAlternates(page: MarketingPage): Record<string, string> {
  const alternates: Record<string, string> = {};

  for (const locale of locales) {
    alternates[locale] = absoluteUrl(localePath(locale, page));
  }

  return { ...alternates, "x-default": absoluteUrl(localePath("en", page)) };
}

export function buildPageMetadata({
  locale,
  page,
  meta,
  indexable = true,
}: {
  locale: Locale;
  page: MarketingPage;
  meta: PageMeta;
  /** false -> `noindex, follow` (e.g. pages awaiting owner approval). */
  indexable?: boolean;
}): Metadata {
  const canonical = absoluteUrl(localePath(locale, page));
  const image = absoluteUrl(`/social/digital/${locale}`);
  const imageAlt = siteConfig.divisions.digital.name;

  return {
    title: meta.title.toLowerCase().includes(siteConfig.brand.toLowerCase())
      ? { absolute: meta.title }
      : meta.title,
    description: meta.description,
    keywords: meta.keywords,
    ...(indexable ? {} : { robots: { index: false, follow: true } }),
    alternates: {
      canonical,
      languages: languageAlternates(page),
    },
    openGraph: {
      type: "website",
      siteName: siteConfig.brand,
      title: meta.title,
      description: meta.description,
      url: canonical,
      images: [{ url: image, width: 1200, height: 630, alt: imageAlt }],
      locale: openGraphLocales[locale],
      alternateLocale: locales
        .filter((item) => item !== locale)
        .map((item) => openGraphLocales[item]),
    },
    twitter: {
      card: "summary_large_image",
      title: meta.title,
      description: meta.description,
      images: [{ url: image, alt: imageAlt }],
    },
  };
}
