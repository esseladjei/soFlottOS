import Image from "next/image";
import Link from "next/link";
import { getAppContent } from "@/content/app";
import { brandTaglines } from "@/content/brand";
import type { MarketingContent } from "@/content/marketing/types";
import { ExpressNavigation } from "@/features/marketing/components/express-navigation";
import type { Locale } from "@/i18n/config";
import { localePath, type MarketingPage } from "@/i18n/routes";

export function navLabel(content: MarketingContent, page: MarketingPage): string {
  if (page === "express" || page === "digital") return content.divisions[page].name;
  return content.pages[page].label;
}

export function MarketingNav({ locale, content }: { locale: Locale; content: MarketingContent }) {
  const servicePages = [
    "express/direct-b2b-delivery",
    "express/contracted-delivery-routes",
    "express/logistics-subcontracting",
  ] as const;
  const descriptions = locale === "de"
    ? ["Sendungen direkt von Unternehmen zu Unternehmen.", "Regelmäßige Zustellungen nach vereinbartem Plan.", "Unterstützung für Logistikunternehmen und Paketdienste."]
    : ["Direct deliveries between businesses.", "Recurring deliveries on an agreed schedule.", "Support for logistics companies and parcel services."];

  return (
    <header className="sticky top-0 z-40 border-b border-stone-200 bg-white/95 backdrop-blur">
      <div className="relative mx-auto flex min-h-20 max-w-7xl items-center justify-between gap-4 px-4 sm:px-6 lg:px-8">
        <div className="flex shrink-0 items-center gap-2">
          <Link
            aria-label={`soFlott Express: ${content.pages.home.label}`}
            className="rounded-lg focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700 focus-visible:ring-offset-4"
            href={localePath(locale)}
          >
            <Image alt="" className="h-auto w-20" height={147} priority sizes="80px" src="/logo/soFlott_nav_sm.png" width={240} />
          </Link>
          <div className="border-l border-stone-200 pl-3">
            <span className="block bg-gradient-to-r from-orange-800 to-orange-700 bg-clip-text font-[family-name:var(--font-display)] text-xl font-extrabold leading-tight text-transparent motion-safe:animate-[landing-hero-content-reveal_600ms_ease-out_both]">Express</span>
            <p className="mt-0.5 whitespace-nowrap text-[11px] font-semibold leading-tight text-stone-700">{brandTaglines[locale]}</p>
          </div>
        </div>
        <ExpressNavigation
          locale={locale}
          languageLabel={content.common.languageLabel}
          menuLabel={content.nav.menuLabel}
          navLabel={content.nav.ariaLabel}
          servicesLabel={locale === "de" ? "Leistungen" : "Services"}
          services={servicePages.map((page, index) => ({
            href: localePath(locale, page),
            label: content.pages[page].label,
            description: descriptions[index],
          }))}
          links={(["express/service-areas", "express/how-it-works", "express/contact"] as const).map((page) => ({
            href: localePath(locale, page),
            label: content.pages[page].label,
          }))}
          companyLabel={locale === "de" ? "Unternehmen" : "Company"}
          companyLinks={(["about", "careers"] as const).map((page) => ({
            href: localePath(locale, page),
            label: content.pages[page].label,
          }))}
          cta={{ href: localePath(locale, "express/request-a-quote"), label: locale === "de" ? "Transport anfragen" : "Request transport" }}
          signIn={getAppContent(locale).auth.portal.signIn}
        />
      </div>
    </header>
  );
}
