"use client";

import Link from "next/link";
import { useMutation } from "@tanstack/react-query";
import { useRef, useState, type FormEvent, type ReactNode } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { CustomerPrice } from "@/features/pricing/components/customer-price";
import { PricingResultView } from "@/features/pricing/components/pricing-result";
import { useCostProfiles } from "@/features/pricing/hooks";
import { useAppContent, useLocale } from "@/i18n/locale-provider";
import { ApiError } from "@/lib/api/client";
import { pricingUnits, type AddExpressRateRequest, type ExpressContract, type PricingProfile, type PricingQuantities, type PricingResult, type SavePricingRateRequest } from "@/types/api";
import * as api from "./api";

const text = {
  en: {
    title: "Contract pricing", help: "Choose an existing pricing profile or enter the prices agreed with your partner. Saving does not require a profitability check.",
    source: "Pricing method", profile: "Use pricing profile", custom: "Custom agreed prices", select: "Select a pricing profile",
    create: "Create or manage pricing profiles", from: "Effective from", to: "Effective until", name: "Agreement price name",
    line: "Charge description", unit: "Charge per", amount: "Net rate (EUR)", included: "Included quantity", addLine: "Add rate", remove: "Remove rate",
    conditions: "Agreed charging conditions", conditionsHelp: "Describe when charges apply. These notes are not automatic billing rules; enter only billable quantities when calculating.",
    fixedHelp: "A fixed amount is charged once per calculation. Use route, day or month for a recurring fee. All rate lines are added together.",
    cost: "Cost profile for an optional profitability check", none: "No cost profile", costError: "Could not load cost profiles. Refresh before choosing a cost profile.",
    check: "Check profitability (optional)", calculate: "Calculate estimate", save: "Save agreed pricing",
    estimateHelp: "Use quantities for one job or period. This check is an estimate, not an invoice. Saving captures the configuration at that moment, not a quoted total from this check.",
    savedEstimateHelp: "Select the service date and enter billable quantities. The applicable saved pricing period is used, never the current reusable profile. This is an estimate, not an invoice.",
    savedHelp: "Saved prices and their cost configuration are frozen. Profile changes do not update this contract. Add a new effective-dated period to agree a price change.",
    empty: "No pricing assigned. Choose a method below.", close: "Set end date",
    legacy: "Older pricing: recorded prices are unchanged, but no complete calculation snapshot exists. Add a new period to enable calculations.",
    history: "Previously saved profitability review", reason: "Approval reason", saved: "Saved by", own: "Pricing profile",
    test: "Calculate using saved contract prices", date: "Service date", calculateSaved: "Calculate saved price",
    rateUsed: "Pricing period", noCosts: "No costs were calculated. Do not treat the displayed profit or margin as a reliable profitability assessment.",
    error: "Could not save or calculate pricing. Please try again.",
    quantities: { kilometres: "Kilometres", hours: "Hours", days: "Days", deliveries: "Billable deliveries", stops: "Stops", parcels: "Parcels", routes: "Routes", projects: "Projects", months: "Months" },
  },
  de: {
    title: "Vertragspreise", help: "Wählen Sie ein Preisprofil oder erfassen Sie die mit dem Partner vereinbarten Preise. Eine Wirtschaftlichkeitsprüfung ist zum Speichern nicht erforderlich.",
    source: "Preismethode", profile: "Preisprofil verwenden", custom: "Individuell vereinbarte Preise", select: "Preisprofil auswählen",
    create: "Preisprofile erstellen oder verwalten", from: "Gültig ab", to: "Gültig bis", name: "Name der Preisvereinbarung",
    line: "Leistungsbeschreibung", unit: "Abrechnung pro", amount: "Nettopreis (EUR)", included: "Inklusivmenge", addLine: "Preisposition hinzufügen", remove: "Preisposition entfernen",
    conditions: "Vereinbarte Abrechnungsbedingungen", conditionsHelp: "Beschreiben Sie, wann Preise gelten. Diese Hinweise sind keine automatischen Abrechnungsregeln; geben Sie bei der Kalkulation nur abrechenbare Mengen ein.",
    fixedHelp: "Ein Festbetrag fällt einmal je Kalkulation an. Für wiederkehrende Gebühren Tour, Tag oder Monat wählen. Alle Preispositionen werden addiert.",
    cost: "Kostenprofil für eine optionale Wirtschaftlichkeitsprüfung", none: "Kein Kostenprofil", costError: "Kostenprofile konnten nicht geladen werden. Vor der Auswahl bitte aktualisieren.",
    check: "Wirtschaftlichkeit prüfen (optional)", calculate: "Schätzung berechnen", save: "Vereinbarte Preise speichern",
    estimateHelp: "Verwenden Sie Mengen für einen Auftrag oder Zeitraum. Dies ist eine Schätzung, keine Rechnung. Beim Speichern wird die dann gültige Konfiguration übernommen, nicht der Gesamtbetrag dieser Prüfung.",
    savedEstimateHelp: "Wählen Sie das Leistungsdatum und geben Sie abrechenbare Mengen ein. Es gilt der gespeicherte Preiszeitraum, nicht das aktuelle wiederverwendbare Profil. Dies ist eine Schätzung, keine Rechnung.",
    savedHelp: "Gespeicherte Preise und Kostenkonfiguration bleiben unverändert. Profiländerungen ändern diesen Vertrag nicht. Für neue Preise einen weiteren Gültigkeitszeitraum anlegen.",
    empty: "Noch keine Preise zugewiesen. Wählen Sie unten eine Methode.", close: "Enddatum festlegen",
    legacy: "Älterer Preiseintrag: Die erfassten Preise bleiben unverändert, aber es fehlt eine vollständige Kalkulationskopie. Für Kalkulationen einen neuen Zeitraum anlegen.",
    history: "Früher gespeicherte Wirtschaftlichkeitsprüfung", reason: "Freigabebegründung", saved: "Gespeichert von", own: "Preisprofil",
    test: "Mit gespeicherten Vertragspreisen kalkulieren", date: "Leistungsdatum", calculateSaved: "Gespeicherten Preis berechnen",
    rateUsed: "Preiszeitraum", noCosts: "Es wurden keine Kosten berechnet. Angezeigter Gewinn und Marge sind keine zuverlässige Wirtschaftlichkeitsbewertung.",
    error: "Preise konnten nicht gespeichert oder berechnet werden. Bitte erneut versuchen.",
    quantities: { kilometres: "Kilometer", hours: "Stunden", days: "Tage", deliveries: "Abrechenbare Zustellungen", stops: "Stopps", parcels: "Pakete", routes: "Touren", projects: "Projekte", months: "Monate" },
  },
} as const;

const quantityKeys: (keyof PricingQuantities)[] = ["kilometres", "hours", "days", "deliveries", "stops", "parcels", "routes", "projects", "months"];
const fieldValue = (data: FormData, key: string) => String(data.get(key) ?? "").trim();
const quantitiesFrom = (data: FormData): PricingQuantities => Object.fromEntries(
  quantityKeys.filter((key) => fieldValue(data, key) !== "").map((key) => [key, Number(fieldValue(data, key))]),
);
const emptyRate = (): SavePricingRateRequest => ({ label: "", unit: "Route", rate: 0, includedQuantity: 0, sortOrder: 0 });

function Field({ label, children }: { label: string; children: ReactNode }) {
  return <label className="block space-y-1 text-sm font-semibold text-stone-700"><span>{label}</span>{children}</label>;
}

function Quantities() {
  const t = text[useLocale()];
  return <div className="grid gap-3 sm:grid-cols-3">{quantityKeys.map((key) =>
    <Field key={key} label={t.quantities[key]}><Input name={key} type="number" min="0" max="1000000000" step="any" /></Field>,
  )}</div>;
}

function Result({ result }: { result: PricingResult }) {
  const t = text[useLocale()];
  return <div className="space-y-3">
    {result.totalEstimatedCost <= 0 ? <p className="rounded-lg bg-amber-50 p-3 text-sm text-amber-900">{t.noCosts}</p> : null}
    <PricingResultView result={result} />
  </div>;
}

export function ContractPricing({ contract, profiles, onSaved }: {
  contract: ExpressContract; profiles: PricingProfile[]; onSaved: (contract: ExpressContract) => Promise<void>;
}) {
  const t = text[useLocale()];
  const units = useAppContent().pricing.enums.pricingUnit;
  const costs = useCostProfiles();
  const [mode, setMode] = useState<"profile" | "custom">("profile");
  const [profileId, setProfileId] = useState("");
  const [costId, setCostId] = useState("");
  const [rates, setRates] = useState<SavePricingRateRequest[]>([emptyRate()]);
  const [estimate, setEstimate] = useState<PricingResult | null>(null);
  const sequence = useRef(0);
  const fail = (error: unknown) => toast.error(error instanceof ApiError ? error.message : t.error);
  const save = useMutation({ mutationFn: (payload: AddExpressRateRequest) => api.addRate(contract.id, payload), onSuccess: onSaved, onError: fail });
  const preview = useMutation({
    mutationFn: ({ pricing, quantities }: { pricing: AddExpressRateRequest; quantities: PricingQuantities; sequence: number }) => api.reviewRate(contract.id, pricing, quantities),
    onSuccess: (result, variables) => { if (variables.sequence === sequence.current) setEstimate(result); }, onError: fail,
  });
  const close = useMutation({ mutationFn: ({ id, date }: { id: number; date: string }) => api.closeRate(contract.id, id, date), onSuccess: onSaved, onError: fail });
  const availableProfiles = profiles.filter((p) => p.isActive && p.businessUnit === "Express" &&
    (p.serviceType == null || p.serviceType === contract.serviceType) && (p.clientId == null || p.clientId === contract.clientId));
  const selectedProfile = availableProfiles.find((p) => String(p.id) === profileId);

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const pricing: AddExpressRateRequest = {
      pricingProfileId: mode === "profile" ? Number(profileId) : null,
      effectiveFrom: fieldValue(data, "from"), effectiveTo: fieldValue(data, "to") || null,
      customPricing: mode === "custom" ? { name: fieldValue(data, "name"), rates,
        costProfileId: costId ? Number(costId) : null, conditions: fieldValue(data, "conditions") || null } : null,
    };
    const submitter = event.nativeEvent instanceof SubmitEvent ? event.nativeEvent.submitter : null;
    if (submitter instanceof HTMLButtonElement && submitter.value === "preview") {
      setEstimate(null);
      preview.mutate({ pricing, quantities: quantitiesFrom(data), sequence: ++sequence.current });
    } else save.mutate(pricing);
  }

  return <section className="space-y-5 rounded-xl border border-stone-200 bg-white p-5">
    <h2 className="text-lg font-bold">{t.title}</h2>
    <p className="max-w-prose text-sm text-stone-600">{t.savedHelp}</p>
    {contract.rates.length === 0 ? <p className="text-sm text-stone-500">{t.empty}</p> : contract.rates.map((rate) =>
      <div key={rate.id} className="space-y-2 border-t pt-4">
        <p className="font-semibold">{rate.profile.name}{rate.pricingProfileVersion != null ? ` · v${rate.pricingProfileVersion}` : ""}</p>
        <p className="text-sm text-stone-600">{rate.pricingProfileId == null ? t.custom : t.own} · {rate.effectiveFrom} – {rate.effectiveTo ?? "…"}</p>
        <CustomerPrice profile={rate.profile} compact />
        {rate.profile.description ? <p className="whitespace-pre-wrap text-sm text-stone-600">{rate.profile.description}</p> : null}
        {rate.approvedAt ? <p className="text-xs text-stone-500">{t.saved} #{rate.approvedByUserId} · {rate.approvedAt}</p> : null}
        {!rate.hasCalculationSnapshot ? <p className="text-sm text-amber-800">{t.legacy}</p> : null}
        {rate.reviewResult ? <details><summary className="cursor-pointer text-sm font-semibold">{t.history}</summary>
          <p className="my-2 text-sm">{quantityKeys.filter((key) => rate.reviewQuantities?.[key] != null).map((key) => `${t.quantities[key]}: ${rate.reviewQuantities?.[key]}`).join(" · ")}</p>
          {rate.approvalReason ? <p className="my-2 text-sm">{t.reason}: {rate.approvalReason}</p> : null}
          <Result result={rate.reviewResult} />
        </details> : null}
        {rate.effectiveTo == null ? <form className="flex flex-wrap items-end gap-2" onSubmit={(event) => {
          event.preventDefault(); close.mutate({ id: rate.id, date: fieldValue(new FormData(event.currentTarget), "end") });
        }}><Field label={t.to}><Input name="end" type="date" required min={rate.effectiveFrom} /></Field>
          <Button type="submit" variant="outline" disabled={close.isPending}>{t.close}</Button></form> : null}
      </div>,
    )}
    <form className="space-y-4 border-t pt-4" onSubmit={submit} onChange={() => { sequence.current++; setEstimate(null); }}>
      <p className="max-w-prose text-sm text-stone-600">{t.help}</p>
      <Field label={t.source}><Select value={mode} onChange={(event) => setMode(event.target.value === "custom" ? "custom" : "profile")}>
        <option value="profile">{t.profile}</option><option value="custom">{t.custom}</option>
      </Select></Field>
      {mode === "profile" ? <div className="space-y-3">
        <Field label={t.own}><Select value={profileId} required onChange={(event) => setProfileId(event.target.value)}><option value="">{t.select}</option>
          {availableProfiles.map((p) => <option key={p.id} value={p.id}>{p.name} · v{p.version}</option>)}
        </Select></Field>
        <Link href="/pricing/profiles" className="text-sm font-semibold text-orange-700 underline">{t.create}</Link>
        {selectedProfile ? <><CustomerPrice profile={selectedProfile} compact /><p className="text-sm text-stone-600">{t.fixedHelp}</p></> : null}
      </div> : <div className="space-y-4">
        <Field label={t.name}><Input name="name" required maxLength={250} /></Field>
        <p className="text-sm text-stone-600">{t.fixedHelp}</p>
        {rates.map((rate, index) => <div key={index} className="grid gap-3 border-l-2 border-orange-200 pl-3 sm:grid-cols-2">
          <Field label={t.line}><Input required maxLength={250} value={rate.label} onChange={(e) => setRates(rates.map((r, i) => i === index ? { ...r, label: e.target.value } : r))} /></Field>
          <Field label={t.unit}><Select value={rate.unit} onChange={(e) => {
            const unit = pricingUnits.find((unit) => unit === e.target.value);
            if (unit) setRates(rates.map((r, i) => i === index ? { ...r, unit, includedQuantity: 0 } : r));
          }}>{pricingUnits.map((unit) => <option key={unit} value={unit}>{units[unit]}</option>)}</Select></Field>
          <Field label={t.amount}><Input type="number" min="0" max="1000000000" step="0.0001" required value={rate.rate} onChange={(e) => setRates(rates.map((r, i) => i === index ? { ...r, rate: Number(e.target.value) } : r))} /></Field>
          {rate.unit !== "Fixed" ? <Field label={t.included}><Input type="number" min="0" max="1000000000" step="any" required value={rate.includedQuantity} onChange={(e) => setRates(rates.map((r, i) => i === index ? { ...r, includedQuantity: Number(e.target.value) } : r))} /></Field> : null}
          <div><Button type="button" size="sm" variant="ghost" disabled={rates.length === 1} onClick={() => { sequence.current++; setEstimate(null); setRates(rates.filter((_, i) => i !== index)); }}>{t.remove}</Button></div>
        </div>)}
        <Button type="button" variant="outline" disabled={rates.length >= 100} onClick={() => { sequence.current++; setEstimate(null); setRates([...rates, emptyRate()]); }}>{t.addLine}</Button>
        <Field label={t.conditions}><Textarea name="conditions" maxLength={2000} /></Field>
        <p className="text-sm text-stone-600">{t.conditionsHelp}</p>
        <Field label={t.cost}><Select value={costId} onChange={(event) => setCostId(event.target.value)} disabled={costs.isLoading}><option value="">{t.none}</option>
          {costs.data?.filter((c) => c.isActive && c.businessUnit === "Express").map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
        </Select></Field>
        {costs.isError ? <p role="alert" className="text-sm text-rose-700">{t.costError}</p> : null}
      </div>}
      <div className="grid gap-3 sm:grid-cols-2">
        <Field label={t.from}><Input name="from" type="date" required /></Field>
        <Field label={t.to}><Input name="to" type="date" /></Field>
      </div>
      <Button type="submit" value="save" disabled={save.isPending || preview.isPending}>{t.save}</Button>
      <details className="space-y-3 rounded-lg border p-3">
        <summary className="cursor-pointer text-sm font-semibold">{t.check}</summary>
        <p className="text-sm text-stone-600">{t.estimateHelp}</p><Quantities />
        <Button type="submit" value="preview" variant="outline" disabled={preview.isPending || save.isPending}>{t.calculate}</Button>
        {estimate ? <Result result={estimate} /> : null}
      </details>
    </form>
    {contract.rates.some((r) => r.hasCalculationSnapshot) ? <SavedContractCalculator contract={contract} /> : null}
  </section>;
}

function SavedContractCalculator({ contract }: { contract: ExpressContract }) {
  const t = text[useLocale()];
  const [result, setResult] = useState<{ rateId: number; result: PricingResult } | null>(null);
  const sequence = useRef(0);
  const calculate = useMutation({
    mutationFn: ({ date, quantities }: { date: string; quantities: PricingQuantities; sequence: number }) => api.calculateContract(contract.id, date, quantities),
    onSuccess: (data, variables) => { if (variables.sequence === sequence.current) setResult(data); },
    onError: (error) => toast.error(error instanceof ApiError ? error.message : t.error),
  });
  const rate = contract.rates.find((r) => r.id === result?.rateId);
  return <details className="space-y-3 border-t pt-4">
    <summary className="cursor-pointer text-sm font-semibold">{t.test}</summary>
    <p className="text-sm text-stone-600">{t.savedEstimateHelp}</p>
    <form className="space-y-3" onChange={() => { sequence.current++; setResult(null); }} onSubmit={(event) => {
      event.preventDefault(); const data = new FormData(event.currentTarget); setResult(null);
      calculate.mutate({ date: fieldValue(data, "date"), quantities: quantitiesFrom(data), sequence: ++sequence.current });
    }}>
      <Field label={t.date}><Input name="date" type="date" required /></Field><Quantities />
      <Button type="submit" variant="outline" disabled={calculate.isPending}>{t.calculateSaved}</Button>
    </form>
    {result ? <><p className="text-sm">{t.rateUsed}: {rate?.profile.name} ({rate?.effectiveFrom} – {rate?.effectiveTo ?? "…"})</p><Result result={result.result} /></> : null}
  </details>;
}
