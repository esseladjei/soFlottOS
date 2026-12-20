import { ArrowUpRight, Mail, MapPin, Phone } from "lucide-react";
import Link from "next/link";
import { LanguageSwitcher } from "@/components/i18n/language-switcher";
import { getPrivacyContent } from "@/content/privacy";
import { getAppContent } from "@/content/app";
import { PortalLink } from "@/features/auth/components/portal-link";
import type { MarketingContent } from "@/content/marketing/types";
import { PrivacyFooterLink } from "@/features/privacy/components/privacy-footer-link";
import type { Locale } from "@/i18n/config";
import { localePath, type MarketingPage } from "@/i18n/routes";
import { siteConfig, telHref } from "@/lib/site";

const legalPages: readonly MarketingPage[] = ["legal/imprint", "legal/privacy", "legal/terms"];
const linkClass = "rounded-sm text-stone-700 hover:text-orange-700 hover:underline focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-orange-700";

export function MarketingFooter({ locale, content }: { locale: Locale; content: MarketingContent }) {
  const { footer, common, pages } = content;
  const portal = getAppContent(locale).auth.portal;
  const { street, postalCode, city } = siteConfig.address;

  return (
    <footer className="border-t border-stone-200 bg-stone-50">
      <div className="mx-auto max-w-7xl px-5 pt-16 sm:px-8">
        <div className="grid gap-10 pb-14 md:grid-cols-2 lg:grid-cols-[1.3fr_1fr_1fr] lg:gap-16">
          <div>
            <div aria-hidden className="mb-5 h-1 w-12 rounded-full bg-orange-700" />
            <p className="font-[family-name:var(--font-display)] text-2xl font-extrabold tracking-tight text-stone-950">{siteConfig.brand}</p>
            <p className="mt-3 max-w-xs text-sm leading-6 text-stone-600">{common.divisionOf}</p>
            <LanguageSwitcher className="mt-6 w-fit" label={common.languageLabel} locale={locale} />
          </div>

          {footer.columns.filter((column) => column.links.includes("express")).map((column) => (
            <div key={column.title}>
              <p className="text-sm font-bold text-stone-950">{locale === "de" ? "Unsere Leistungen" : "Our services"}</p>
              <ul className="mt-5 grid gap-3 text-sm font-medium">
                {column.links.filter((page) => page === "express" || page.startsWith("express/")).map((page) => (
                  <li key={page}>
                    <Link className={linkClass} href={localePath(locale, page)}>
                      {page === "express" ? content.divisions.express.name : pages[page].label}
                    </Link>
                  </li>
                ))}
              </ul>
            </div>
          ))}

          <div>
            <p className="text-sm font-bold text-stone-950">{footer.contactTitle}</p>
            <ul className="mt-5 grid gap-3 text-sm">
              <li><a className={`${linkClass} inline-flex items-center gap-2`} href={telHref}><Phone aria-hidden className="size-4 shrink-0 text-orange-700" /><span className="sr-only">{common.phone}: </span>{siteConfig.phone}</a></li>
              <li><a className={`${linkClass} inline-flex items-center gap-2`} href={`mailto:${siteConfig.divisions.express.email}`}><Mail aria-hidden className="size-4 shrink-0 text-orange-700" /><span className="sr-only">{common.email} ({siteConfig.divisions.express.name}): </span>{siteConfig.divisions.express.email}</a></li>
              <li><a className={`${linkClass} inline-flex items-center gap-2`} href={`mailto:${siteConfig.email}`}><Mail aria-hidden className="size-4 shrink-0 text-orange-700" /><span className="sr-only">{common.email} ({siteConfig.brand}): </span>{siteConfig.email}</a></li>
              {city ? <li className="flex items-start gap-2 leading-6 text-stone-600"><MapPin aria-hidden className="mt-1 size-4 shrink-0 text-orange-700" /><span><span className="sr-only">{common.address}: </span>{street ? <>{street}<br /></> : null}{postalCode ? `${postalCode} ` : ""}{city}</span></li> : null}
            </ul>
          </div>
        </div>

        <div className="border-t border-stone-200 py-6">
          <ul className="flex flex-wrap gap-x-5 gap-y-3 text-sm font-medium">
            <li><PortalLink className={linkClass} href="/login" locale={locale}>{portal.signIn}</PortalLink></li>
            {legalPages.map((page) => <li key={page}><Link className={linkClass} href={localePath(locale, page)}>{pages[page].label}</Link></li>)}
            <li><PrivacyFooterLink className={linkClass} label={getPrivacyContent(locale).settings.open} /></li>
          </ul>
          <div className="mt-6 flex flex-col gap-3 text-xs leading-5 text-stone-600 lg:flex-row lg:items-center lg:justify-between">
            <p>{footer.copyright(new Date().getFullYear(), siteConfig.companyName)}</p>
            <p>
              {locale === "de" ? "Auch von soFlott UG: " : "Also from soFlott UG: "}
              <a className={`${linkClass} inline-flex items-center gap-1 font-semibold`} href={`https://soflott.com/${locale}`}>
                soFlott Digital – Digital Solutions &amp; IT Consulting<ArrowUpRight aria-hidden className="size-3" />
              </a>
            </p>
          </div>
        </div>
      </div>
    </footer>
  );
}
