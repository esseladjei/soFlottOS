"use client";

import { Boxes, CalendarRange, ChevronDown, Menu, Truck } from "lucide-react";
import Link from "next/link";
import { usePathname } from "next/navigation";
import { useEffect, useRef } from "react";
import { LanguageSwitcher } from "@/components/i18n/language-switcher";
import { PortalLink } from "@/features/auth/components/portal-link";
import type { Locale } from "@/i18n/config";
import { localePath } from "@/i18n/routes";

type NavLink = { href: string; label: string };
type ServiceLink = NavLink & { description: string };
const icons = [Truck, CalendarRange, Boxes];
const navLink = "rounded-full px-4 py-3 text-sm font-semibold text-stone-700 hover:bg-stone-100 hover:text-stone-950 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700";

function ServiceCards({ services, onNavigate }: { services: ServiceLink[]; onNavigate: () => void }) {
  return services.map((service, index) => {
    const Icon = icons[index];
    return (
      <Link className="group flex gap-4 rounded-2xl p-4 hover:bg-orange-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" href={service.href} key={service.href} onClick={onNavigate}>
        <span className="flex size-11 shrink-0 items-center justify-center rounded-xl bg-orange-50 text-orange-700 group-hover:bg-white"><Icon aria-hidden="true" className="size-5" strokeWidth={1.7} /></span>
        <span className="min-w-0">
          <span className="block font-[family-name:var(--font-display)] text-sm font-bold text-stone-950">{service.label}</span>
          <span className="mt-1 block text-sm leading-5 text-stone-600">{service.description}</span>
        </span>
      </Link>
    );
  });
}

export function ExpressNavigation({
  locale, languageLabel, menuLabel, navLabel, servicesLabel, services, links, companyLabel, companyLinks, cta, signIn,
}: {
  locale: Locale;
  languageLabel: string;
  menuLabel: string;
  navLabel: string;
  servicesLabel: string;
  services: ServiceLink[];
  links: NavLink[];
  companyLabel: string;
  companyLinks: NavLink[];
  cta: NavLink;
  signIn: string;
}) {
  const desktop = useRef<HTMLDetailsElement>(null);
  const company = useRef<HTMLDetailsElement>(null);
  const mobile = useRef<HTMLDetailsElement>(null);
  const pathname = usePathname();
  const showSignIn = pathname?.replace(/\/$/, "") === localePath(locale, "express/direct-b2b-delivery");

  useEffect(() => {
    function dismiss(event: PointerEvent) {
      for (const menu of [desktop.current, company.current, mobile.current]) {
        if (menu && !menu.contains(event.target as Node)) menu.open = false;
      }
    }
    document.addEventListener("pointerdown", dismiss);
    return () => document.removeEventListener("pointerdown", dismiss);
  }, []);

  function close(menu: HTMLDetailsElement | null, restoreFocus = false) {
    if (!menu) return;
    menu.open = false;
    if (restoreFocus) menu.querySelector("summary")?.focus();
  }

  return (
    <>
      <nav aria-label={navLabel} className="hidden items-center rounded-full border border-stone-200 p-1 font-[family-name:var(--font-display)] shadow-sm xl:flex">
        <details ref={desktop} onToggle={(event) => { if (event.currentTarget.open) close(company.current); }} onKeyDown={(event) => { if (event.key === "Escape") { event.preventDefault(); close(desktop.current, true); } }}>
          <summary className={`${navLink} flex cursor-pointer list-none items-center gap-1.5 [&::-webkit-details-marker]:hidden`}>
            {servicesLabel}<ChevronDown aria-hidden="true" className="size-4" />
          </summary>
          <div className="absolute inset-x-4 top-[calc(100%-0.25rem)] rounded-3xl border border-stone-200 bg-white p-4 shadow-xl sm:inset-x-6 lg:inset-x-8">
            <div className="grid gap-1 lg:grid-cols-3"><ServiceCards services={services} onNavigate={() => close(desktop.current)} /></div>
            <div className="mt-3 flex flex-wrap gap-2 border-t border-stone-100 px-2 pt-3">
              {links.slice(0, 2).map((link) => <Link className={navLink} href={link.href} key={link.href} onClick={() => close(desktop.current)}>{link.label}</Link>)}
            </div>
          </div>
        </details>
        <details className="relative" ref={company} onToggle={(event) => { if (event.currentTarget.open) close(desktop.current); }} onKeyDown={(event) => { if (event.key === "Escape") { event.preventDefault(); close(company.current, true); } }}>
          <summary className={`${navLink} flex cursor-pointer list-none items-center gap-1.5 [&::-webkit-details-marker]:hidden`}>
            {companyLabel}<ChevronDown aria-hidden="true" className="size-4" />
          </summary>
          <div className="absolute left-0 top-full grid min-w-48 rounded-2xl border border-stone-200 bg-white p-2 shadow-xl">
            {companyLinks.map((link) => <Link className={navLink} href={link.href} key={link.href} onClick={() => close(company.current)}>{link.label}</Link>)}
          </div>
        </details>
        {links.slice(2).map((link) => <Link className={navLink} href={link.href} key={link.href}>{link.label}</Link>)}
      </nav>
      <div className="flex items-center gap-2">
        {showSignIn ? <PortalLink className="hidden rounded-full px-3 py-3 text-sm font-semibold text-stone-700 hover:bg-stone-100 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700 xl:inline-flex" href="/login" locale={locale}>{signIn}</PortalLink> : null}
        <LanguageSwitcher className="hidden xl:flex" label={languageLabel} locale={locale} />
        <Link className="hidden min-h-11 items-center rounded-full bg-orange-700 px-5 text-sm font-bold text-white hover:bg-orange-800 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700 focus-visible:ring-offset-2 xl:inline-flex" href={cta.href}>{cta.label}</Link>
        <details className="xl:hidden" ref={mobile} onKeyDown={(event) => { if (event.key === "Escape") { event.preventDefault(); close(mobile.current, true); } }}>
          <summary aria-label={menuLabel} className="flex size-11 cursor-pointer list-none items-center justify-center rounded-full border border-stone-300 text-stone-800 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700 [&::-webkit-details-marker]:hidden"><Menu aria-hidden="true" className="size-5" /></summary>
          <div className="absolute inset-x-0 top-full max-h-[calc(100dvh-5rem)] overflow-y-auto border-b border-stone-200 bg-white px-4 pb-6 pt-3 shadow-xl">
            <nav aria-label={navLabel}>
              <p className="px-4 pb-1 text-sm font-bold text-stone-900">{servicesLabel}</p>
              <div><ServiceCards services={services} onNavigate={() => close(mobile.current)} /></div>
              <div className="mt-2 grid border-t border-stone-100 pt-2">
                {links.slice(0, 2).map((link) => <Link className="rounded-xl px-4 py-3 text-sm font-semibold text-stone-800 hover:bg-stone-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" href={link.href} key={link.href} onClick={() => close(mobile.current)}>{link.label}</Link>)}
                <p className="px-4 pb-1 pt-3 text-sm font-bold text-stone-900">{companyLabel}</p>
                {companyLinks.map((link) => <Link className="rounded-xl px-4 py-3 text-sm font-semibold text-stone-800 hover:bg-stone-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" href={link.href} key={link.href} onClick={() => close(mobile.current)}>{link.label}</Link>)}
                {links.slice(2).map((link) => <Link className="rounded-xl px-4 py-3 text-sm font-semibold text-stone-800 hover:bg-stone-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" href={link.href} key={link.href} onClick={() => close(mobile.current)}>{link.label}</Link>)}
              </div>
            </nav>
            <div className="mt-3 flex flex-wrap items-center gap-3 px-4">
              <Link className="rounded-full bg-orange-700 px-5 py-3 text-sm font-bold text-white" href={cta.href} onClick={() => close(mobile.current)}>{cta.label}</Link>
              {showSignIn ? <PortalLink className="rounded-lg px-2 py-3 text-sm font-semibold text-stone-700 underline" href="/login" locale={locale}>{signIn}</PortalLink> : null}
              <LanguageSwitcher label={languageLabel} locale={locale} />
            </div>
          </div>
        </details>
      </div>
    </>
  );
}
