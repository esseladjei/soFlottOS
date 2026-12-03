"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import Link from "next/link";
import type { ReactNode } from "react";
import { toast } from "sonner";
import { Button, buttonVariants } from "@/components/ui/button";
import { useLocale } from "@/i18n/locale-provider";
import { send } from "./api";

export function useBillingText() {
  const de = useLocale() === "de";
  return (en: string, german: string) => de ? german : en;
}
export function useBillingMutation() {
  const client = useQueryClient();
  const t = useBillingText();
  return useMutation({
    mutationFn: ({ path, method = "POST", payload }: { path: string; method?: "POST" | "PUT"; payload?: unknown }) => send<unknown>(path, method, payload),
    onSuccess: async (_result, variables) => {
      await client.invalidateQueries({ queryKey: ["billing"] });
      if (variables.path === "/prepare-drafts" && Array.isArray(_result)) {
        toast.success(_result.length
          ? t(`${_result.length} draft(s) created.`, `${_result.length} Entwurf/Entwürfe erstellt.`)
          : t("No eligible work through that date.", "Keine abrechenbaren Leistungen bis zu diesem Datum."));
      } else {
        toast.success(variables.path.endsWith("/send")
          ? t("Dispatch request recorded. Check its status below.", "Versandauftrag erfasst. Prüfen Sie den Status unten.")
          : t("Saved.", "Gespeichert."));
      }
    },
    onError: (error) => toast.error(error instanceof Error ? error.message : t("Request failed.", "Anfrage fehlgeschlagen.")),
  });
}
export function Heading({ title, description, actions }: { title: string; description: string; actions?: ReactNode }) {
  return <header className="flex flex-wrap items-end justify-between gap-4 border-b border-stone-200 pb-6">
    <div><h1 className="font-[family-name:var(--font-display)] text-3xl font-extrabold tracking-tight text-stone-900">{title}</h1>
      <p className="mt-2 max-w-2xl text-sm leading-6 text-stone-600">{description}</p></div>{actions}
  </header>;
}
export function Field({ label, children, hint }: { label: string; children: ReactNode; hint?: string }) {
  return <label className="block space-y-1 text-sm font-semibold text-stone-700"><span>{label}</span>{children}
    {hint && <span className="block text-xs font-normal text-stone-600">{hint}</span>}</label>;
}
export function QueryState({ loading, error, empty }: { loading: boolean; error: unknown; empty?: string }) {
  const t = useBillingText();
  if (loading) return <p role="status" className="py-6 text-sm text-stone-600">{t("Loading…", "Wird geladen…")}</p>;
  if (error) return <div role="alert" className="rounded-lg border border-rose-200 bg-rose-50 p-4 text-sm text-rose-800">
    {t("Could not load billing data.", "Abrechnungsdaten konnten nicht geladen werden.")} {error instanceof Error ? error.message : ""} <Button variant="outline" size="sm" onClick={() => window.location.reload()}>{t("Retry", "Erneut versuchen")}</Button></div>;
  return empty ? <p className="py-6 text-sm text-stone-600">{empty}</p> : null;
}
export function ActionLink({ href, children }: { href: string; children: ReactNode }) {
  return <Link className={buttonVariants({ variant: "outline", size: "sm" })} href={href}>{children}</Link>;
}
export function money(value: number, currency = "EUR", locale = "de") {
  return new Intl.NumberFormat(locale, { style: "currency", currency }).format(value);
}
const germanLabels: Record<string, string> = {
  Pending: "Ausstehend", Approved: "Freigegeben", Held: "Zurückgestellt", Allocated: "Zugeordnet", Settled: "Abgerechnet",
  Draft: "Entwurf", Sent: "Ausgestellt", Paid: "Bezahlt", Overdue: "Überfällig", Cancelled: "Verworfen",
  Delivery: "Lieferung", Route: "Tour", Assignment: "Auftrag", Timesheet: "Stundennachweis",
  Milestone: "Meilenstein", Recurring: "Wiederkehrend", Manual: "Manuell",
};
export function billingLabel(value: string, locale: string) { return locale === "de" ? germanLabels[value] ?? value : value; }
export const tableClass = "w-full min-w-[720px] text-left text-sm";
export const thClass = "border-b border-stone-300 px-3 py-3 font-semibold text-stone-600";
export const tdClass = "border-b border-stone-200 px-3 py-3 align-top";
