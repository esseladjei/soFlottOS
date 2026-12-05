// Top navigation of the public website (corporate level).
//
// Links to the two divisions, About and Contact, plus the language switcher
// and a discreet Direct B2B login link. Every label comes
// from the content files, so the bar switches language automatically.

import { BrandTagline } from "@/components/ui/brand-tagline";
import { getAppContent } from "@/content/app";
import { PortalLink } from "@/features/auth/components/portal-link";
import Image from "next/image";
import Link from "next/link";
import { LanguageSwitcher } from "@/components/i18n/language-switcher";
import type { MarketingContent } from "@/content/marketing/types";
import { MarketingMenu, type MenuLink } from "@/features/marketing/components/marketing-menu";
import { resolveHref } from "@/features/marketing/lib/links";
import { buttonBase, divisionThemes } from "@/features/marketing/lib/theme";
import type { Locale } from "@/i18n/config";
import { localePath, type MarketingPage } from "@/i18n/routes";
import { siteConfig } from "@/lib/site";
import { cn } from "@/lib/utils";

/** Label for a top-level nav entry: division name for divisions, page label otherwise. */
export function navLabel(content: MarketingContent, page: MarketingPage): string {
  if (page === "express" || page === "digital") return content.divisions[page].name;
  return content.pages[page].label;
}

export function MarketingNav({ locale, content }: { locale: Locale; content: MarketingContent }) {
  const { nav, common } = content;
  const portal = getAppContent(locale).auth.portal;
  const links: MenuLink[] = nav.items.map((page) => ({
    href: localePath(locale, page),
    label: navLabel(content, page),
  }));
  const cta = { href: resolveHref(locale, nav.cta), label: nav.cta.label };
  const theme = divisionThemes.corporate;

  return (
    <header className="sticky top-0 z-40 border-b border-stone-200 bg-white/95 backdrop-blur">
      <div className="relative mx-auto flex min-h-16 w-full max-w-7xl items-center justify-between gap-4 px-4 py-2 sm:px-6 lg:px-8">
        <Link
          aria-label={`${siteConfig.brand}: ${content.pages.home.label}`}
          className="flex w-fit shrink-0 flex-col rounded-lg focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-stone-900 focus-visible:ring-offset-4"
          href={localePath(locale)}
        >
          <Image
            alt=""
            className="h-auto w-16 shrink-0 sm:w-20"
            height={147}
            priority
            sizes="(min-width: 640px) 80px, 64px"
            src="/logo/soFlott_nav_sm.png"
            width={240}
          />
          <BrandTagline className="mt-2 hidden whitespace-nowrap text-xs leading-none text-orange-600 sm:block" locale={locale} />
        </Link>

        <nav aria-label={nav.ariaLabel} className="hidden items-center gap-1 xl:flex">
          {links.map((link) => (
            <Link
              className="whitespace-nowrap rounded-lg px-3 py-2.5 text-sm font-semibold text-stone-700 transition hover:bg-stone-100 hover:text-stone-950 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-stone-900"
              href={link.href}
              key={link.href}
            >
              {link.label}
            </Link>
          ))}
        </nav>

        <div className="flex shrink-0 items-center gap-2 sm:gap-3">
          <PortalLink className="inline-flex min-h-11 items-center rounded-lg px-1 text-sm font-semibold text-stone-600 underline-offset-4 hover:text-stone-950 hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700 sm:px-2" href="/login" locale={locale}>
            {portal.signIn}
          </PortalLink>
          <LanguageSwitcher className="hidden sm:flex" label={common.languageLabel} locale={locale} />
          <Link className={cn(buttonBase, theme.button, theme.ring, "hidden sm:inline-flex")} href={cta.href}>
            {cta.label}
          </Link>
          <MarketingMenu cta={cta} label={nav.menuLabel} links={links} locale={locale} navLabel={nav.ariaLabel} />
        </div>
      </div>
    </header>
  );
}
