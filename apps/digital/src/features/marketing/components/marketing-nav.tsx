import Image from "next/image";
import Link from "next/link";
import { brandTaglines } from "@/content/brand";
import type { MarketingContent } from "@/content/marketing/types";
import { DigitalNavigation } from "@/features/marketing/components/digital-navigation";
import type { Locale } from "@/i18n/config";
import { localePath, type MarketingPage } from "@/i18n/routes";

export function navLabel(content: MarketingContent, page: MarketingPage): string {
  return page === "digital" ? content.divisions.digital.name : content.pages[page].label;
}

export function MarketingNav({ locale, content }: { locale: Locale; content: MarketingContent }) {
  const servicePages = [
    "digital/it-consulting",
    "digital/software-development",
    "digital/api-integration",
    "digital/application-modernisation",
    "digital/contract-software-engineering",
    "digital/support-and-maintenance",
  ] as const;
  return (
    <header className="sticky top-0 z-40 border-b border-slate-200 bg-white/95 backdrop-blur">
      <div className="relative mx-auto flex min-h-20 max-w-7xl items-center justify-between gap-4 px-5 sm:px-8">
        <div className="flex shrink-0 items-center gap-2">
          <Link aria-label="soFlott Digital" className="rounded-lg focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700 focus-visible:ring-offset-4" href={localePath(locale)}>
            <Image alt="" className="h-auto w-20" height={217} width={320} src="/logo/soFlott-digital-nav.png" priority sizes="80px" />
          </Link>
          <div className="border-l border-stone-200 pl-3">
            <span className="block bg-gradient-to-r from-sky-800 to-sky-700 bg-clip-text font-[family-name:var(--font-display)] text-xl font-extrabold leading-tight text-transparent motion-safe:animate-[landing-hero-content-reveal_600ms_ease-out_both]">Digital</span>
            <p className="mt-0.5 whitespace-nowrap text-[11px] font-semibold leading-tight text-stone-700">{brandTaglines[locale]}</p>
          </div>
        </div>
        <DigitalNavigation
          locale={locale}
          languageLabel={content.common.languageLabel}
          menuLabel={content.nav.menuLabel}
          navLabel={content.nav.ariaLabel}
          servicesLabel={locale === "de" ? "Leistungen" : "Services"}
          services={servicePages.map((page) => ({ href: localePath(locale, page), label: content.pages[page].label }))}
          companyLabel={locale === "de" ? "Unternehmen" : "Company"}
          companyLinks={[
            { href: `${localePath(locale)}#approach`, label: locale === "de" ? "Arbeitsweise" : "Our approach" },
            { href: `${localePath(locale)}#engagement`, label: locale === "de" ? "Zusammenarbeit" : "Work with us" },
            { href: localePath(locale, "digital/testimonials"), label: content.pages["digital/testimonials"].label },
            { href: localePath(locale, "about"), label: content.pages.about.label },
            { href: localePath(locale, "careers"), label: content.pages.careers.label },
          ]}
          contact={{ href: localePath(locale, "digital/contact"), label: content.pages["digital/contact"].label }}
          cta={{ href: localePath(locale, "digital/request-a-proposal"), label: locale === "de" ? "Projekt besprechen" : "Discuss your project" }}
        />
      </div>
    </header>
  );
}
