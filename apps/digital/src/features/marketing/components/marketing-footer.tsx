import { ArrowUpRight } from "lucide-react";
import Link from "next/link";
import { LanguageSwitcher } from "@/components/i18n/language-switcher";
import { getPrivacyContent } from "@/content/privacy";
import type { MarketingContent } from "@/content/marketing/types";
import { PrivacyFooterLink } from "@/features/privacy/components/privacy-footer-link";
import type { Locale } from "@/i18n/config";
import { localePath, type MarketingPage } from "@/i18n/routes";
import { siteConfig } from "@/lib/site";
import { enquiryHref } from "@/features/marketing/lib/links";

const legal: readonly MarketingPage[] = ["legal/imprint", "legal/privacy", "legal/terms", "legal/cookies"];
const linkClass = "rounded-sm text-slate-700 hover:text-sky-700 hover:underline focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-sky-700";

export function MarketingFooter({ locale, content }: { locale: Locale; content: MarketingContent }) {
  return (
    <footer className="border-t border-slate-200 bg-slate-50">
      <div className="mx-auto max-w-7xl px-5 pt-16 sm:px-8">
        <div className="grid gap-10 pb-14 md:grid-cols-2 lg:grid-cols-[1.3fr_1fr_1fr] lg:gap-16">
          <div>
            <div aria-hidden className="mb-5 h-1 w-12 rounded-full bg-sky-700" />
            <p className="font-[family-name:var(--font-display)] text-2xl font-bold tracking-tight text-slate-950">soFlott Digital</p>
            <p className="mt-3 max-w-xs text-sm leading-6 text-slate-600">{content.common.divisionOf}</p>
            <Link className={`${linkClass} mt-5 inline-block text-sm font-semibold`} href={enquiryHref(locale)}>{siteConfig.divisions.digital.email}</Link>
            <LanguageSwitcher className="mt-6 w-fit" label={content.common.languageLabel} locale={locale} />
          </div>
          <div>
            <p className="text-sm font-bold text-slate-950">{locale === "de" ? "Entdecken" : "Explore"}</p>
            <ul className="mt-5 grid gap-3 text-sm font-medium">
              <li><Link className={linkClass} href={`${localePath(locale)}#services`}>{locale === "de" ? "Leistungen" : "Services"}</Link></li>
              <li><Link className={linkClass} href={`${localePath(locale)}#capabilities`}>{locale === "de" ? "Technologien" : "Technology"}</Link></li>
              <li><Link className={linkClass} href={`${localePath(locale)}#approach`}>{locale === "de" ? "Arbeitsweise" : "Our approach"}</Link></li>
              <li><Link className={linkClass} href={`${localePath(locale)}#engagement`}>{locale === "de" ? "Zusammenarbeit" : "Work with us"}</Link></li>
              <li><Link className={linkClass} href={localePath(locale, "digital/testimonials")}>{content.pages["digital/testimonials"].label}</Link></li>
              <li><Link className={linkClass} href={localePath(locale, "about")}>{content.pages.about.label}</Link></li>
              <li><Link className={linkClass} href={localePath(locale, "careers")}>{content.pages.careers.label}</Link></li>
              <li><Link className={linkClass} href={localePath(locale, "digital/contact")}>{content.pages["digital/contact"].label}</Link></li>
            </ul>
          </div>
          <div>
            <p className="text-sm font-bold text-slate-950">{locale === "de" ? "Rechtliches" : "Legal"}</p>
            <ul className="mt-5 grid gap-3 text-sm font-medium">
              {legal.map((page) => <li key={page}><Link className={linkClass} href={localePath(locale, page)}>{page === "legal/cookies" ? (locale === "de" ? "Cookie-Einstellungen (Seite)" : "Cookie settings page") : content.pages[page].label}</Link></li>)}
              <li><PrivacyFooterLink className={linkClass} label={getPrivacyContent(locale).settings.open} /></li>
            </ul>
          </div>
        </div>
        <div className="flex flex-col gap-3 border-t border-slate-200 py-6 text-xs leading-5 text-slate-600 lg:flex-row lg:items-center lg:justify-between">
          <p>{content.footer.copyright(new Date().getFullYear(), siteConfig.companyName)}</p>
          <p>
            {locale === "de" ? "Auch von soFlott UG: " : "Also from soFlott UG: "}
            <a className={`${linkClass} inline-flex items-center gap-1 font-semibold`} href={`https://soflott.de/${locale}`}>
              {locale === "de" ? "soFlott Express – Express-Kurier" : "soFlott Express – Express courier"}<ArrowUpRight aria-hidden className="size-3" />
            </a>
          </p>
        </div>
      </div>
    </footer>
  );
}
