"use client";

import { ArrowRight, ChevronDown, Menu } from "lucide-react";
import Link from "next/link";
import { useEffect, useRef } from "react";
import { LanguageSwitcher } from "@/components/i18n/language-switcher";
import type { Locale } from "@/i18n/config";

type NavLink = { href: string; label: string };
const linkStyle = "rounded-lg px-3 py-3 text-sm font-semibold text-slate-700 hover:text-sky-700 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700";

export function DigitalNavigation({
  locale, languageLabel, menuLabel, navLabel, servicesLabel, services, companyLabel, companyLinks, contact, cta,
}: {
  locale: Locale;
  languageLabel: string;
  menuLabel: string;
  navLabel: string;
  servicesLabel: string;
  services: NavLink[];
  companyLabel: string;
  companyLinks: NavLink[];
  contact: NavLink;
  cta: NavLink;
}) {
  const desktop = useRef<HTMLDetailsElement>(null);
  const company = useRef<HTMLDetailsElement>(null);
  const mobile = useRef<HTMLDetailsElement>(null);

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
      <nav aria-label={navLabel} className="hidden items-center gap-1 font-[family-name:var(--font-display)] xl:flex">
        <details className="relative" ref={desktop} onToggle={(event) => { if (event.currentTarget.open) close(company.current); }} onKeyDown={(event) => { if (event.key === "Escape") { event.preventDefault(); close(desktop.current, true); } }}>
          <summary className={`${linkStyle} flex cursor-pointer list-none items-center gap-1 [&::-webkit-details-marker]:hidden`}>
            {servicesLabel}<ChevronDown aria-hidden="true" className="size-4" />
          </summary>
          <div className="absolute left-0 top-full w-[34rem] rounded-2xl border border-slate-200 bg-white p-5 shadow-xl shadow-slate-900/10">
            <p className="px-3 pb-3 text-xs font-semibold text-slate-500">{servicesLabel}</p>
            <div className="grid grid-cols-2 gap-1">
              {services.map((link) => <Link className="flex items-center justify-between gap-2 rounded-lg px-3 py-3 text-sm font-semibold text-slate-700 hover:bg-sky-50 hover:text-sky-700 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700" href={link.href} key={link.href} onClick={() => close(desktop.current)}>{link.label}<ArrowRight aria-hidden="true" className="size-4 shrink-0 text-sky-700" /></Link>)}
            </div>
          </div>
        </details>
        <details className="relative" ref={company} onToggle={(event) => { if (event.currentTarget.open) close(desktop.current); }} onKeyDown={(event) => { if (event.key === "Escape") { event.preventDefault(); close(company.current, true); } }}>
          <summary className={`${linkStyle} flex cursor-pointer list-none items-center gap-1 [&::-webkit-details-marker]:hidden`}>
            {companyLabel}<ChevronDown aria-hidden="true" className="size-4" />
          </summary>
          <div className="absolute left-0 top-full grid min-w-56 rounded-2xl border border-slate-200 bg-white p-2 shadow-xl shadow-slate-900/10">
            {companyLinks.map((link) => <Link className={`${linkStyle} hover:bg-sky-50`} href={link.href} key={link.href} onClick={() => close(company.current)}>{link.label}</Link>)}
          </div>
        </details>
        <Link className={linkStyle} href={contact.href}>{contact.label}</Link>
      </nav>
      <div className="flex items-center gap-3">
        <LanguageSwitcher className="hidden xl:flex" label={languageLabel} locale={locale} />
        <Link className="hidden min-h-11 items-center gap-2 rounded-lg bg-sky-700 px-5 text-sm font-bold text-white hover:bg-sky-800 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700 focus-visible:ring-offset-2 xl:inline-flex" href={cta.href}>{cta.label}<ArrowRight aria-hidden="true" className="size-4" /></Link>
        <details className="xl:hidden" ref={mobile} onKeyDown={(event) => { if (event.key === "Escape") { event.preventDefault(); close(mobile.current, true); } }}>
          <summary aria-label={menuLabel} className="flex size-11 cursor-pointer list-none items-center justify-center rounded-full border border-stone-300 text-stone-800 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700 [&::-webkit-details-marker]:hidden"><Menu aria-hidden="true" className="size-5" /></summary>
          <div className="absolute inset-x-0 top-full max-h-[calc(100dvh-5rem)] overflow-y-auto border-b border-stone-200 bg-white px-5 pb-6 pt-4 shadow-xl">
            <nav aria-label={navLabel}>
              <p className="px-3 text-sm font-bold text-stone-950">{servicesLabel}</p>
              <div className="mt-2 grid">
                {services.map((link) => <Link className={linkStyle} href={link.href} key={link.href} onClick={() => close(mobile.current)}>{link.label}</Link>)}
                <p className="border-t border-slate-100 px-3 pb-1 pt-4 text-sm font-bold text-stone-950">{companyLabel}</p>
                {companyLinks.map((link) => <Link className={linkStyle} href={link.href} key={link.href} onClick={() => close(mobile.current)}>{link.label}</Link>)}
                <Link className={`${linkStyle} border-t border-stone-100`} href={contact.href} onClick={() => close(mobile.current)}>{contact.label}</Link>
              </div>
            </nav>
            <div className="mt-4 flex flex-wrap items-center gap-4 px-3">
              <Link className="rounded-full bg-sky-700 px-5 py-3 text-sm font-bold text-white" href={cta.href} onClick={() => close(mobile.current)}>{cta.label}</Link>
              <LanguageSwitcher label={languageLabel} locale={locale} />
            </div>
          </div>
        </details>
      </div>
    </>
  );
}
