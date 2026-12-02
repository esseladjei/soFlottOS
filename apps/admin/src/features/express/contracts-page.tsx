"use client";

import Link from "next/link";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useRef, useState, type FormEvent, type ReactNode } from "react";
import { toast } from "sonner";
import { ErrorState, LoadingState, PageHeader } from "@/components/layout/states";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useClients } from "@/features/admin/hooks";
import { CustomerPrice } from "@/features/pricing/components/customer-price";
import { PricingResultView } from "@/features/pricing/components/pricing-result";
import { usePricingProfiles } from "@/features/pricing/hooks";
import { useLocale } from "@/i18n/locale-provider";
import { ApiError } from "@/lib/api/client";
import type { ExpressContract, ExpressContractService, ExpressContractStatus, ExpressPricingSource, ExpressRateReview, ExpressRateReviewRequest, PricingQuantities, SaveExpressContractRequest } from "@/types/api";
import * as api from "./api";

const text = {
  en: {
    routes: "Contracted routes", sub: "Subcontracting", intro: "Manage agreements, filing references and agreed prices for this service.",
    limits: "Approved pricing is saved with the estimate. Contract jobs, reconciliation and invoicing are not yet connected.",
    partners: "Business partners", profiles: "Manage pricing profiles", add: "New contract", edit: "Edit contract", cancel: "Cancel",
    save: "Save contract", saved: "Saved", empty: "No contracts yet. Add a business partner, then create an agreement.",
    select: "Select a contract", noPartner: "Select a business partner", ref: "Contract reference", title: "Contract title",
    partner: "Business partner", agreement: "Agreement type", status: "Status", contractDate: "Contract date",
    start: "Start date", end: "End date", renewal: "Renewal conditions", notice: "Notice period", terms: "Payment terms",
    frequency: "Billing frequency", physical: "Physical file reference", location: "Cabinet, drawer and folder", notes: "Internal notes",
    rateTitle: "Agreed pricing", rateHelp: "Assign an existing pricing profile and record its agreed dates. The saved profile is a snapshot; later profile edits do not change it.",
    profile: "Pricing profile", noProfile: "Select a pricing profile", from: "Effective from", to: "Effective until",
    addRate: "Approve and assign", noRates: "No pricing assigned.", rateHint: "For planned price changes, set an end date before adding the next period.", closeRate: "Set end date",
    source: "Price source", ownPrice: "soFlott profile", customerPrice: "Partner-proposed price", scenario: "Estimated work for the profitability check",
    scenarioHelp: "Enter realistic quantities for one representative period or job. Capture partner-proposed rates in a pricing profile first. This is an estimate, not actual revenue.",
    calculate: "Review profitability", reason: "Approval reason", reasonHelp: "Required for a loss, missing costs, below-minimum margin or any calculation warning.",
    noCosts: "No costs were calculated. Profit and margin cannot be assessed reliably until the cost profile and quantities are complete.",
    reviewSaved: "Saved profitability review", legacyRate: "Assigned before pricing reviews were introduced.", approved: "Approved", quantities: { kilometres: "Kilometres", hours: "Hours", days: "Days", deliveries: "Deliveries", stops: "Stops", parcels: "Parcels", routes: "Routes", projects: "Projects", months: "Months" },
    amendmentTitle: "Amendments", amendRef: "Amendment reference", description: "Description", effective: "Effective date",
    signed: "Date signed", addAmendment: "Add amendment", noAmendments: "No amendments recorded.",
    failed: "The request failed. Please try again.", loadingFailed: "Could not load contracts, partners or pricing profiles. Refresh to try again.",
    statusNames: { Draft: "Draft", PendingSignature: "Pending signature", Active: "Active", Suspended: "Suspended", Expired: "Expired", Terminated: "Terminated" },
  },
  de: {
    routes: "Vertragstouren", sub: "Subunternehmerleistungen", intro: "Vereinbarungen, Ablage und vereinbarte Preise für diese Leistung verwalten.",
    limits: "Freigegebene Preise werden mit der Kalkulation gespeichert. Vertragsaufträge, Abstimmungen und Rechnungen sind noch nicht angebunden.",
    partners: "Geschäftspartner", profiles: "Preisprofile verwalten", add: "Neuer Vertrag", edit: "Vertrag bearbeiten", cancel: "Abbrechen",
    save: "Vertrag speichern", saved: "Gespeichert", empty: "Noch keine Verträge. Legen Sie zuerst einen Geschäftspartner und dann einen Vertrag an.",
    select: "Vertrag auswählen", noPartner: "Geschäftspartner auswählen", ref: "Vertragsreferenz", title: "Vertragstitel",
    partner: "Geschäftspartner", agreement: "Vereinbarungsart", status: "Status", contractDate: "Vertragsdatum",
    start: "Beginn", end: "Ende", renewal: "Verlängerungsbedingungen", notice: "Kündigungsfrist", terms: "Zahlungsbedingungen",
    frequency: "Abrechnungsrhythmus", physical: "Physische Aktenreferenz", location: "Schrank, Schublade und Ordner", notes: "Interne Notizen",
    rateTitle: "Vereinbarte Preise", rateHelp: "Weisen Sie ein vorhandenes Preisprofil mit Gültigkeitszeitraum zu. Das gespeicherte Profil bleibt bei späteren Änderungen unverändert.",
    profile: "Preisprofil", noProfile: "Preisprofil auswählen", from: "Gültig ab", to: "Gültig bis",
    addRate: "Freigeben und zuweisen", noRates: "Kein Preis zugewiesen.", rateHint: "Für geplante Preisänderungen zuerst ein Enddatum für den vorherigen Zeitraum setzen.", closeRate: "Enddatum festlegen",
    source: "Preisquelle", ownPrice: "soFlott-Profil", customerPrice: "Partnervorschlag", scenario: "Geschätzter Leistungsumfang für die Wirtschaftlichkeitsprüfung",
    scenarioHelp: "Geben Sie realistische Mengen für einen typischen Zeitraum oder Auftrag ein. Erfassen Sie Partnervorschläge zuerst in einem Preisprofil. Dies ist eine Schätzung, kein tatsächlicher Umsatz.",
    calculate: "Wirtschaftlichkeit prüfen", reason: "Begründung der Freigabe", reasonHelp: "Erforderlich bei Verlust, fehlenden Kosten, Unterschreitung der Mindestmarge oder einer Warnung.",
    noCosts: "Es wurden keine Kosten berechnet. Gewinn und Marge sind erst zuverlässig beurteilbar, wenn Kostenprofil und Mengen vollständig sind.",
    reviewSaved: "Gespeicherte Wirtschaftlichkeitsprüfung", legacyRate: "Vor Einführung der Preisprüfung zugewiesen.", approved: "Freigegeben", quantities: { kilometres: "Kilometer", hours: "Stunden", days: "Tage", deliveries: "Zustellungen", stops: "Stopps", parcels: "Pakete", routes: "Touren", projects: "Projekte", months: "Monate" },
    amendmentTitle: "Vertragsänderungen", amendRef: "Änderungsreferenz", description: "Beschreibung", effective: "Gültig ab",
    signed: "Unterzeichnet am", addAmendment: "Änderung hinzufügen", noAmendments: "Keine Änderungen erfasst.",
    failed: "Die Anfrage ist fehlgeschlagen. Bitte erneut versuchen.", loadingFailed: "Verträge, Geschäftspartner oder Preisprofile konnten nicht geladen werden. Bitte aktualisieren.",
    statusNames: { Draft: "Entwurf", PendingSignature: "Unterschrift ausstehend", Active: "Aktiv", Suspended: "Ausgesetzt", Expired: "Abgelaufen", Terminated: "Beendet" },
  },
} as const;

const statuses: ExpressContractStatus[] = ["Draft", "PendingSignature", "Active", "Suspended", "Expired", "Terminated"];
const quantityKeys: (keyof PricingQuantities)[] = ["kilometres", "hours", "days", "deliveries", "stops", "parcels", "routes", "projects", "months"];
const value = (data: FormData, key: string) => String(data.get(key) ?? "").trim();
const optional = (data: FormData, key: string) => value(data, key) || null;

function Field({ label, children }: { label: string; children: ReactNode }) {
  return <label className="block space-y-1 text-sm font-semibold text-stone-700"><span>{label}</span>{children}</label>;
}

export function ContractsPage({ serviceType }: { serviceType: ExpressContractService }) {
  const t = text[useLocale()];
  const queryClient = useQueryClient();
  const key = ["express", "contracts", serviceType] as const;
  const contracts = useQuery({ queryKey: key, queryFn: () => api.getContracts(serviceType) });
  const clients = useClients();
  const profiles = usePricingProfiles();
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const [editing, setEditing] = useState<ExpressContract | null | undefined>(undefined);
  const [review, setReview] = useState<{ contractId: number; request: ExpressRateReviewRequest; data: ExpressRateReview } | null>(null);
  const [approvalReason, setApprovalReason] = useState("");
  const reviewSequence = useRef(0);
  const selected = contracts.data?.find((c) => c.id === selectedId);
  const fail = (error: unknown) => toast.error(error instanceof ApiError ? error.message : t.failed);
  const refresh = async (contract: ExpressContract) => {
    await queryClient.invalidateQueries({ queryKey: key });
    setSelectedId(contract.id);
    toast.success(t.saved);
  };
  const save = useMutation({ mutationFn: ({ id, payload }: { id?: number; payload: SaveExpressContractRequest }) => api.saveContract(id, payload),
    onSuccess: async (contract) => { setEditing(undefined); await refresh(contract); }, onError: fail });
  const rate = useMutation({ mutationFn: ({ id, payload }: { id: number; payload: ExpressRateReviewRequest & { reviewToken: string; approvalReason: string | null } }) => api.addRate(id, payload),
    onSuccess: async (contract) => { setReview(null); setApprovalReason(""); await refresh(contract); }, onError: fail });
  const reviewRate = useMutation({ mutationFn: ({ id, payload }: { id: number; payload: ExpressRateReviewRequest; sequence: number }) => api.reviewRate(id, payload),
    onSuccess: (data, variables) => { if (variables.sequence === reviewSequence.current) setReview({ contractId: variables.id, request: variables.payload, data }); }, onError: fail });
  const closeRate = useMutation({ mutationFn: ({ id, rateId, date }: { id: number; rateId: number; date: string }) => api.closeRate(id, rateId, date), onSuccess: refresh, onError: fail });
  const amendment = useMutation({ mutationFn: ({ id, payload }: { id: number; payload: { reference: string; description: string; effectiveDate: string; signedDate: string | null; physicalReference: string | null } }) => api.addAmendment(id, payload), onSuccess: refresh, onError: fail });

  function submitContract(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    save.mutate({ id: editing?.id, payload: {
      reference: value(data, "reference"), title: value(data, "title"), clientId: Number(value(data, "clientId")),
      serviceType, agreementType: value(data, "agreementType"), status: value(data, "status") as ExpressContractStatus,
      contractDate: optional(data, "contractDate"), startDate: value(data, "startDate"), endDate: optional(data, "endDate"),
      renewalConditions: optional(data, "renewalConditions"), noticePeriod: optional(data, "noticePeriod"),
      paymentTerms: optional(data, "paymentTerms"), billingFrequency: optional(data, "billingFrequency"),
      physicalReference: optional(data, "physicalReference"), storageLocation: optional(data, "storageLocation"), notes: optional(data, "notes"),
    } });
  }
  const availableProfiles = profiles.data?.filter((p) => p.isActive && p.businessUnit === "Express" &&
    (p.serviceType == null || p.serviceType === serviceType) && (p.clientId == null || p.clientId === selected?.clientId)) ?? [];

  return <div className="space-y-6">
    <PageHeader title={serviceType === "ContractedRoute" ? t.routes : t.sub} description={t.intro}
      action={<Button onClick={() => setEditing(null)}>{t.add}</Button>} />
    <p className="max-w-3xl rounded-lg border-l-4 border-orange-400 bg-orange-50 p-4 text-sm text-stone-700">{t.limits}</p>
    <div className="flex flex-wrap gap-4 text-sm font-semibold text-orange-700">
      <Link href="/clients" className="underline">{t.partners}</Link>
      <Link href="/pricing/profiles" className="underline">{t.profiles}</Link>
    </div>
    {contracts.isLoading || clients.isLoading || profiles.isLoading ? <LoadingState /> : null}
    {contracts.isError || clients.isError || profiles.isError ? <ErrorState message={t.loadingFailed} /> : null}
    {editing !== undefined ? <form key={editing?.id ?? "new"} onSubmit={submitContract} className="space-y-5 rounded-xl border border-stone-200 bg-white p-5">
      <h2 className="text-xl font-bold">{editing ? t.edit : t.add}</h2>
      <div className="grid gap-4 md:grid-cols-2">
        <Field label={t.ref}><Input name="reference" maxLength={100} required defaultValue={editing?.reference} /></Field>
        <Field label={t.title}><Input name="title" maxLength={250} required defaultValue={editing?.title} /></Field>
        <Field label={t.partner}><Select name="clientId" required defaultValue={editing?.clientId ?? ""} disabled={!!editing?.rates.length}>
          <option value="">{t.noPartner}</option>{clients.data?.map((c) => <option key={c.id} value={c.id}>{c.companyName}</option>)}
        </Select>{editing?.rates.length ? <input type="hidden" name="clientId" value={editing.clientId} /> : null}</Field>
        <Field label={t.agreement}><Input name="agreementType" maxLength={150} required defaultValue={editing?.agreementType} /></Field>
        <Field label={t.status}><Select name="status" defaultValue={editing?.status ?? "Draft"}>{statuses.map((s) => <option key={s} value={s}>{t.statusNames[s]}</option>)}</Select></Field>
        <Field label={t.contractDate}><Input name="contractDate" type="date" defaultValue={editing?.contractDate ?? ""} /></Field>
        <Field label={t.start}><Input name="startDate" type="date" required defaultValue={editing?.startDate} /></Field>
        <Field label={t.end}><Input name="endDate" type="date" defaultValue={editing?.endDate ?? ""} /></Field>
        <Field label={t.renewal}><Input name="renewalConditions" maxLength={1000} defaultValue={editing?.renewalConditions ?? ""} /></Field>
        <Field label={t.notice}><Input name="noticePeriod" maxLength={250} defaultValue={editing?.noticePeriod ?? ""} /></Field>
        <Field label={t.terms}><Input name="paymentTerms" maxLength={250} defaultValue={editing?.paymentTerms ?? ""} /></Field>
        <Field label={t.frequency}><Input name="billingFrequency" maxLength={100} defaultValue={editing?.billingFrequency ?? ""} /></Field>
        <Field label={t.physical}><Input name="physicalReference" maxLength={250} defaultValue={editing?.physicalReference ?? ""} /></Field>
        <Field label={t.location}><Input name="storageLocation" maxLength={250} defaultValue={editing?.storageLocation ?? ""} /></Field>
      </div>
      <Field label={t.notes}><Textarea name="notes" maxLength={2000} defaultValue={editing?.notes ?? ""} /></Field>
      <div className="flex gap-2"><Button type="submit" disabled={save.isPending}>{t.save}</Button><Button variant="outline" onClick={() => setEditing(undefined)}>{t.cancel}</Button></div>
    </form> : null}
    <div className="grid items-start gap-6 lg:grid-cols-[minmax(14rem,1fr)_minmax(0,2fr)]">
      <section className="rounded-xl border border-stone-200 bg-white p-4">
        <h2 className="mb-3 text-lg font-bold">{t.select}</h2>
        {contracts.data?.length === 0 ? <p className="text-sm text-stone-600">{t.empty}</p> : null}
        <ul className="space-y-1">{contracts.data?.map((c) => <li key={c.id}><button type="button" onClick={() => { reviewSequence.current++; setReview(null); setApprovalReason(""); setSelectedId(c.id); }}
          className={`w-full rounded-lg px-3 py-3 text-left focus-visible:outline-2 focus-visible:outline-orange-500 ${selectedId === c.id ? "bg-orange-50 text-orange-900" : "hover:bg-stone-50"}`}>
          <span className="block font-bold">{c.reference}</span><span className="block text-sm">{c.title} · {c.clientName}</span>
        </button></li>)}</ul>
      </section>
      {selected ? <div className="space-y-6">
        <section className="space-y-4 rounded-xl border border-stone-200 bg-white p-5">
          <div className="flex flex-wrap items-start justify-between gap-3"><div><h2 className="text-xl font-bold">{selected.title}</h2>
            <p className="text-sm text-stone-600">{selected.reference} · {selected.clientName} · {t.statusNames[selected.status]}</p></div>
            <Button variant="outline" size="sm" onClick={() => setEditing(selected)}>{t.edit}</Button></div>
          <dl className="grid gap-3 text-sm sm:grid-cols-2">
            {[[t.agreement, selected.agreementType], [t.start, selected.startDate], [t.end, selected.endDate], [t.contractDate, selected.contractDate],
              [t.renewal, selected.renewalConditions], [t.notice, selected.noticePeriod], [t.terms, selected.paymentTerms],
              [t.frequency, selected.billingFrequency], [t.physical, selected.physicalReference], [t.location, selected.storageLocation], [t.notes, selected.notes]]
              .map(([label, detail]) => <div key={label}><dt className="text-stone-500">{label}</dt><dd className="whitespace-pre-wrap">{detail || "—"}</dd></div>)}
          </dl>
        </section>
        <section className="space-y-4 rounded-xl border border-stone-200 bg-white p-5">
          <h2 className="text-lg font-bold">{t.rateTitle}</h2><p className="text-sm text-stone-600">{t.rateHelp}</p>
          {selected.rates.length === 0 ? <p className="text-sm text-stone-500">{t.noRates}</p> : selected.rates.map((r) =>
            <div key={r.id} className="border-t py-3"><p className="font-semibold">{r.profile.name} · v{r.pricingProfileVersion}</p>
              <p className="text-sm text-stone-600">{r.effectiveFrom} – {r.effectiveTo ?? "…"}</p><CustomerPrice profile={r.profile} compact />
              {r.reviewResult ? <details className="mt-3"><summary className="cursor-pointer text-sm font-semibold">{t.reviewSaved}</summary>
                <p className="my-2 text-sm">{t.source}: {r.pricingSource === "CustomerProposed" ? t.customerPrice : t.ownPrice} · {t.approved}: {r.approvedAt} · #{r.approvedByUserId}</p>
                <p className="mb-2 text-sm">{quantityKeys.filter((key) => r.reviewQuantities?.[key] != null).map((key) => `${t.quantities[key]}: ${r.reviewQuantities?.[key]}`).join(" · ")}</p>
                {r.approvalReason ? <p className="mb-2 text-sm">{t.reason}: {r.approvalReason}</p> : null}
                {r.reviewResult.totalEstimatedCost <= 0 ? <p className="mb-2 rounded-lg bg-amber-50 p-3 text-sm text-amber-900">{t.noCosts}</p> : null}
                <PricingResultView result={r.reviewResult} /></details> : <p className="mt-2 text-sm text-stone-500">{t.legacyRate}</p>}
              {r.effectiveTo === null ? <form className="mt-3 flex flex-wrap items-end gap-2" onSubmit={(event) => {
                event.preventDefault(); const data = new FormData(event.currentTarget);
                closeRate.mutate({ id: selected.id, rateId: r.id, date: value(data, "end") });
              }}><Field label={t.to}><Input name="end" type="date" required /></Field><Button variant="outline" type="submit" disabled={closeRate.isPending}>{t.closeRate}</Button></form> : null}
            </div>)}
          <p className="text-sm text-stone-600">{t.rateHint}</p>
          <form key={`rate-${selected.id}-${selected.rates.length}`} className="grid gap-3 sm:grid-cols-2" onChange={() => { reviewSequence.current++; setReview(null); }} onSubmit={(event) => {
            event.preventDefault(); const data = new FormData(event.currentTarget);
            const quantities: PricingQuantities = {};
            for (const key of quantityKeys) { const input = value(data, key); if (input) quantities[key] = Number(input); }
            setReview(null); setApprovalReason("");
            reviewRate.mutate({ id: selected.id, sequence: ++reviewSequence.current, payload: { pricingProfileId: Number(value(data, "profile")), effectiveFrom: value(data, "from"), effectiveTo: optional(data, "to"), pricingSource: value(data, "source") as ExpressPricingSource, quantities } });
          }}>
            <Field label={t.profile}><Select name="profile" required defaultValue=""><option value="">{t.noProfile}</option>
              {availableProfiles.map((p) => <option key={p.id} value={p.id}>{p.name}{p.clientName ? ` (${p.clientName})` : ""}</option>)}</Select></Field>
            <Field label={t.from}><Input name="from" type="date" required /></Field>
            <Field label={t.to}><Input name="to" type="date" /></Field>
            <Field label={t.source}><Select name="source" defaultValue="SoFlottProfile"><option value="SoFlottProfile">{t.ownPrice}</option><option value="CustomerProposed">{t.customerPrice}</option></Select></Field>
            <fieldset className="space-y-3 rounded-lg border p-4 sm:col-span-2"><legend className="px-1 text-sm font-bold">{t.scenario}</legend>
              <p className="text-sm text-stone-600">{t.scenarioHelp}</p><div className="grid gap-3 sm:grid-cols-3">
                {quantityKeys.map((key) => <Field key={key} label={t.quantities[key]}><Input name={key} type="number" min="0" step="any" /></Field>)}
              </div></fieldset>
            <div><Button type="submit" disabled={reviewRate.isPending}>{t.calculate}</Button></div>
          </form>
          {review?.contractId === selected.id ? <div className="space-y-4">
            {review.data.result.totalEstimatedCost <= 0 ? <p className="rounded-lg bg-amber-50 p-3 text-sm text-amber-900">{t.noCosts}</p> : null}
            <PricingResultView result={review.data.result} />
            <p className="text-sm text-stone-600">{t.reasonHelp}</p>
            <Field label={t.reason}><Textarea value={approvalReason} maxLength={2000} onChange={(event) => setApprovalReason(event.target.value)} required={review.data.requiresReason} /></Field>
            <Button type="button" disabled={rate.isPending || (review.data.requiresReason && !approvalReason.trim())}
              onClick={() => rate.mutate({ id: selected.id, payload: { ...review.request, reviewToken: review.data.reviewToken, approvalReason: approvalReason.trim() || null } })}>{t.addRate}</Button>
          </div> : null}
        </section>
        <section className="space-y-4 rounded-xl border border-stone-200 bg-white p-5">
          <h2 className="text-lg font-bold">{t.amendmentTitle}</h2>
          {selected.amendments.length === 0 ? <p className="text-sm text-stone-500">{t.noAmendments}</p> : selected.amendments.map((a) =>
            <div key={a.id} className="border-t pt-3 text-sm"><p className="font-bold">{a.reference} · {a.effectiveDate}</p><p className="whitespace-pre-wrap">{a.description}</p>
              {a.signedDate ? <p>{t.signed}: {a.signedDate}</p> : null}{a.physicalReference ? <p>{t.physical}: {a.physicalReference}</p> : null}</div>)}
          <form key={`amendment-${selected.id}-${selected.amendments.length}`} className="grid gap-3 sm:grid-cols-2" onSubmit={(event) => {
            event.preventDefault(); const data = new FormData(event.currentTarget);
            amendment.mutate({ id: selected.id, payload: { reference: value(data, "reference"), description: value(data, "description"), effectiveDate: value(data, "effective"), signedDate: optional(data, "signed"), physicalReference: optional(data, "physical") } });
          }}>
            <Field label={t.amendRef}><Input name="reference" maxLength={100} required /></Field>
            <Field label={t.effective}><Input name="effective" type="date" required /></Field>
            <Field label={t.signed}><Input name="signed" type="date" /></Field>
            <Field label={t.physical}><Input name="physical" maxLength={250} /></Field>
            <div className="sm:col-span-2"><Field label={t.description}><Textarea name="description" maxLength={2000} required /></Field></div>
            <div><Button type="submit" disabled={amendment.isPending}>{t.addAmendment}</Button></div>
          </form>
        </section>
      </div> : null}
    </div>
  </div>;
}
