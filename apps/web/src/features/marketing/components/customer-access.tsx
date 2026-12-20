import { Building2 } from "lucide-react";
import { getAppContent } from "@/content/app";
import { PortalLink } from "@/features/auth/components/portal-link";
import { buttonBase, divisionThemes } from "@/features/marketing/lib/theme";
import type { Locale } from "@/i18n/config";
import { cn } from "@/lib/utils";

export function CustomerAccess({ locale }: { locale: Locale }) {
  const t = getAppContent(locale).auth.portal;
  const theme = divisionThemes.express;

  return (
    <section aria-labelledby="customer-access-title" className="border-y border-orange-200 bg-orange-50">
      <div className="mx-auto flex max-w-7xl flex-col gap-5 px-4 py-6 sm:px-6 lg:flex-row lg:items-center lg:justify-between lg:px-8">
        <div className="flex items-start gap-3">
          <Building2 aria-hidden className="mt-1 size-6 shrink-0 text-orange-700" />
          <div>
            <h2 className="text-lg font-bold text-stone-950" id="customer-access-title">{t.title}</h2>
            <p className="mt-1 max-w-xl text-sm leading-6 text-stone-700">{t.description}</p>
          </div>
        </div>
        <div className="flex shrink-0 flex-col gap-3 sm:flex-row">
          <PortalLink className={cn(buttonBase, theme.button, theme.ring)} href="/login" locale={locale}>{t.signInAction}</PortalLink>
          <PortalLink className={cn(buttonBase, theme.buttonOutline, theme.ring)} href="/register" locale={locale}>{t.createAccount}</PortalLink>
        </div>
      </div>
    </section>
  );
}
