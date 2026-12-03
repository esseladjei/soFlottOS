"use client";

import Link from "next/link";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState, type FormEvent, type ReactNode } from "react";
import { toast } from "sonner";
import { ErrorState, LoadingState, PageHeader } from "@/components/layout/states";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useClients } from "@/features/admin/hooks";
import { usePricingProfiles } from "@/features/pricing/hooks";
import { useLocale } from "@/i18n/locale-provider";
import { ApiError } from "@/lib/api/client";
import type { ExpressContract, ExpressContractService, ExpressContractStatus, SaveExpressContractRequest } from "@/types/api";
import * as api from "./api";
import { ContractPricing } from "./contract-pricing";

const text = {
  en: {
    routes: "Contracted routes", sub: "Subcontracting", intro: "Manage agreements, filing references and agreed prices for this service.",
    limits: "Contract pricing can be saved and calculated here. Contract jobs, reconciliation and invoicing are not yet connected.",
    partners: "Business partners", profiles: "Manage pricing profiles", add: "New contract", edit: "Edit contract", cancel: "Cancel",
    save: "Save contract", saved: "Saved", empty: "No contracts yet. Add a business partner, then create an agreement.",
    select: "Select a contract", noPartner: "Select a business partner", ref: "Contract reference", title: "Contract title",
    partner: "Business partner", agreement: "Agreement type", status: "Status", contractDate: "Contract date",
    start: "Start date", end: "End date", renewal: "Renewal conditions", notice: "Notice period", terms: "Payment terms",
    frequency: "Billing frequency", physical: "Physical file reference", location: "Cabinet, drawer and folder", notes: "Internal notes",
    amendmentTitle: "Amendments", amendRef: "Amendment reference", description: "Description", effective: "Effective date",
    signed: "Date signed", addAmendment: "Add amendment", noAmendments: "No amendments recorded.",
    failed: "The request failed. Please try again.", loadingFailed: "Could not load contracts, partners or pricing profiles. Refresh to try again.",
    statusNames: { Draft: "Draft", PendingSignature: "Pending signature", Active: "Active", Suspended: "Suspended", Expired: "Expired", Terminated: "Terminated" },
  },
  de: {
    routes: "Vertragstouren", sub: "Subunternehmerleistungen", intro: "Vereinbarungen, Ablage und vereinbarte Preise für diese Leistung verwalten.",
    limits: "Vertragspreise können hier gespeichert und kalkuliert werden. Vertragsaufträge, Abstimmungen und Rechnungen sind noch nicht angebunden.",
    partners: "Geschäftspartner", profiles: "Preisprofile verwalten", add: "Neuer Vertrag", edit: "Vertrag bearbeiten", cancel: "Abbrechen",
    save: "Vertrag speichern", saved: "Gespeichert", empty: "Noch keine Verträge. Legen Sie zuerst einen Geschäftspartner und dann einen Vertrag an.",
    select: "Vertrag auswählen", noPartner: "Geschäftspartner auswählen", ref: "Vertragsreferenz", title: "Vertragstitel",
    partner: "Geschäftspartner", agreement: "Vereinbarungsart", status: "Status", contractDate: "Vertragsdatum",
    start: "Beginn", end: "Ende", renewal: "Verlängerungsbedingungen", notice: "Kündigungsfrist", terms: "Zahlungsbedingungen",
    frequency: "Abrechnungsrhythmus", physical: "Physische Aktenreferenz", location: "Schrank, Schublade und Ordner", notes: "Interne Notizen",
    amendmentTitle: "Vertragsänderungen", amendRef: "Änderungsreferenz", description: "Beschreibung", effective: "Gültig ab",
    signed: "Unterzeichnet am", addAmendment: "Änderung hinzufügen", noAmendments: "Keine Änderungen erfasst.",
    failed: "Die Anfrage ist fehlgeschlagen. Bitte erneut versuchen.", loadingFailed: "Verträge, Geschäftspartner oder Preisprofile konnten nicht geladen werden. Bitte aktualisieren.",
    statusNames: { Draft: "Entwurf", PendingSignature: "Unterschrift ausstehend", Active: "Aktiv", Suspended: "Ausgesetzt", Expired: "Abgelaufen", Terminated: "Beendet" },
  },
} as const;

const statuses: ExpressContractStatus[] = ["Draft", "PendingSignature", "Active", "Suspended", "Expired", "Terminated"];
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
  const selected = contracts.data?.find((c) => c.id === selectedId);
  const fail = (error: unknown) => toast.error(error instanceof ApiError ? error.message : t.failed);
  const refresh = async (contract: ExpressContract) => {
    await queryClient.invalidateQueries({ queryKey: key });
    setSelectedId(contract.id);
    toast.success(t.saved);
  };
  const save = useMutation({ mutationFn: ({ id, payload }: { id?: number; payload: SaveExpressContractRequest }) => api.saveContract(id, payload),
    onSuccess: async (contract) => { setEditing(undefined); await refresh(contract); }, onError: fail });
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
        <ul className="space-y-1">{contracts.data?.map((c) => <li key={c.id}><button type="button" onClick={() => setSelectedId(c.id)}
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
        <ContractPricing key={`${selected.id}-${selected.rates.map((r) => `${r.id}:${r.effectiveTo}`).join(",")}`}
          contract={selected} profiles={profiles.data ?? []} onSaved={refresh} />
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
