"use client";

import Link from "next/link";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState, type FormEvent, type ReactNode } from "react";
import { toast } from "sonner";
import { ErrorState, LoadingState, PageHeader } from "@/components/layout/states";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useClients } from "@/features/admin/hooks";
import { Detail, Field, digitalLabels, translatedLabel } from "@/features/digital/ui";
import { usePricingProfiles } from "@/features/pricing/hooks";
import { useAppContent, useLocale } from "@/i18n/locale-provider";
import { apiFetch, ApiError } from "@/lib/api/client";
import type { PricingProfile, ServiceType } from "@/types/api";

type Contract = {
  id: number; reference: string; title: string; contractType: string; serviceType: ServiceType;
  clientId: number; clientName: string; intermediaryId: number | null; endClientId: number | null;
  opportunityId: number | null; frameworkId: number | null; contractDate: string | null;
  startDate: string; endDate: string | null; renewalTerms: string | null; noticePeriod: string | null;
  paymentTerms: string | null; billingMethod: string; currency: string; contractValue: number | null;
  scopeSummary: string | null; status: string; documentReference: string | null;
  rates: { id: number; pricingProfileId: number; pricingProfileVersion: number; effectiveFrom: string; effectiveTo: string | null; snapshot: { profile: PricingProfile } }[];
};
type Opportunity = { id: number; reference: string; title: string };

export default function DigitalContractsPage() {
  const locale = useLocale();
  const de = locale === "de";
  const labels = digitalLabels[locale];
  const content = useAppContent().pricing;
  const pricingLabels = content.enums;
  const pricingCopy = content.profiles.customerPrice;
  const queryClient = useQueryClient();
  const [editing, setEditing] = useState<Contract | null | undefined>(undefined);
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const formHeading = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    if (editing !== undefined) formHeading.current?.focus();
  }, [editing]);
  const contracts = useQuery({ queryKey: ["digital", "contracts"], queryFn: () => apiFetch<Contract[]>("/api/proxy/digital/contracts") });
  const opportunities = useQuery({ queryKey: ["digital", "opportunities"], queryFn: () => apiFetch<Opportunity[]>("/api/proxy/digital/opportunities") });
  const clients = useClients();
  const profiles = usePricingProfiles();
  const selected = contracts.data?.find((contract) => contract.id === selectedId);
  const partner = (id: number | null) => clients.data?.find((client) => client.id === id)?.companyName ?? (id ? `#${id}` : "—");
  const fail = (error: unknown) => toast.error(error instanceof ApiError ? error.message : (de ? "Anfrage fehlgeschlagen." : "Request failed."));
  const refresh = async (contract: Contract) => {
    await queryClient.invalidateQueries({ queryKey: ["digital", "contracts"] });
    setSelectedId(contract.id);
    toast.success(de ? "Gespeichert." : "Saved.");
  };
  const save = useMutation({ mutationFn: (payload: object) => apiFetch<Contract>(`/api/proxy/digital/contracts${editing ? `/${editing.id}` : ""}`, {
    method: editing ? "PUT" : "POST", body: JSON.stringify(payload),
  }), onSuccess: async (contract) => { setEditing(undefined); await refresh(contract); }, onError: fail });
  const assign = useMutation({ mutationFn: ({ id, payload }: { id: number; payload: object }) =>
    apiFetch<Contract>(`/api/proxy/digital/contracts/${id}/rates`, { method: "POST", body: JSON.stringify(payload) }), onSuccess: refresh, onError: fail });
  const closeRate = useMutation({ mutationFn: ({ id, rateId, effectiveTo }: { id: number; rateId: number; effectiveTo: string }) =>
    apiFetch<Contract>(`/api/proxy/digital/contracts/${id}/rates/${rateId}/end`, { method: "PUT", body: JSON.stringify({ effectiveTo }) }), onSuccess: refresh, onError: fail });
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const value = (key: string) => String(data.get(key) ?? "").trim();
    const optional = (key: string) => value(key) || null;
    const number = (key: string) => value(key) ? Number(value(key)) : null;
    save.mutate({ reference: value("reference"), title: value("title"), contractType: value("contractType"), serviceType: value("serviceType"),
      clientId: number("clientId"), intermediaryId: number("intermediaryId"), endClientId: number("endClientId"), opportunityId: number("opportunityId"),
      frameworkId: number("frameworkId"), contractDate: optional("contractDate"), startDate: value("startDate"), endDate: optional("endDate"),
      renewalTerms: optional("renewalTerms"), noticePeriod: optional("noticePeriod"), paymentTerms: optional("paymentTerms"),
      billingMethod: value("billingMethod"), currency: value("currency"), contractValue: number("contractValue"), scopeSummary: optional("scopeSummary"),
      status: value("status"), documentReference: optional("documentReference") });
  };
  const t = de
    ? { reference: "Vertragsreferenz", title: "Vertragstitel", type: "Vertragsart", service: "Dienstleistung", party: "Vertragspartner", intermediary: "Vermittler", endClient: "Endkunde", opportunity: "Verkaufschance", framework: "Rahmenvertrag", contractDate: "Vertragsdatum", start: "Beginn", end: "Ende", renewal: "Verlängerungsbedingungen", notice: "Kündigungsfrist", terms: "Zahlungsbedingungen", billing: "Abrechnungsmodell", currency: "Währung (ISO)", value: "Vertragswert", scope: "Leistungsumfang", status: "Status", document: "Dokumentreferenz" }
    : { reference: "Contract reference", title: "Contract title", type: "Contract type", service: "Service", party: "Contracting party", intermediary: "Intermediary", endClient: "End client", opportunity: "Opportunity", framework: "Framework agreement", contractDate: "Contract date", start: "Start date", end: "End date", renewal: "Renewal terms", notice: "Notice period", terms: "Payment terms", billing: "Billing model", currency: "Currency (ISO)", value: "Contract value", scope: "Scope", status: "Status", document: "Document reference" };
  const field = (name: keyof Contract, title: string, type = "text", required = false, maxLength?: number, readOnly = false) => <Field label={title}>
    <Input name={name} type={type} required={required} maxLength={maxLength} min={type === "number" ? 0 : undefined}
      readOnly={readOnly} step={type === "number" ? "0.01" : undefined} defaultValue={String(editing?.[name] ?? (name === "currency" ? "EUR" : ""))} />
  </Field>;
  const select = (name: keyof Contract, title: string, choices: { value: string | number; name: string }[], required = false, locked = false) => <Field label={title}>
    <Select name={name} required={required} defaultValue={String(editing?.[name] ?? "")} disabled={locked}>
      <option value="">—</option>{choices.map((choice) => <option key={choice.value} value={choice.value}>{choice.name}</option>)}
    </Select>{locked && <input type="hidden" name={name} value={String(editing?.[name] ?? "")} />}
  </Field>;
  const options = (values: Readonly<Record<string, string>>) => Object.entries(values).map(([value, name]) => ({ value, name }));
  const partnerChoices = clients.data?.map((c) => ({ value: c.id, name: c.companyName })) ?? [];
  const details: [string, ReactNode][] = selected ? [
    [t.type, translatedLabel(labels.contractTypes, selected.contractType)], [t.service, translatedLabel(labels.services, selected.serviceType)],
    [t.party, selected.clientName], [t.intermediary, partner(selected.intermediaryId)], [t.endClient, partner(selected.endClientId)],
    [t.opportunity, opportunities.data?.find((o) => o.id === selected.opportunityId)?.reference ?? (selected.opportunityId ? `#${selected.opportunityId}` : "—")],
    [t.framework, contracts.data?.find((c) => c.id === selected.frameworkId)?.reference ?? (selected.frameworkId ? `#${selected.frameworkId}` : "—")],
    [t.contractDate, selected.contractDate], [t.start, selected.startDate], [t.end, selected.endDate], [t.renewal, selected.renewalTerms],
    [t.notice, selected.noticePeriod], [t.terms, selected.paymentTerms], [t.billing, translatedLabel(labels.billing, selected.billingMethod)],
    [t.currency, selected.currency], [t.value, selected.contractValue], [t.scope, selected.scopeSummary], [t.document, selected.documentReference],
  ] : [];

  return <div className="space-y-6">
    <PageHeader title={de ? "Digital: Vertragsregister" : "Digital contract register"}
      description={de ? "Vereinbarungen und festgehaltene Preisprofile verwalten." : "Manage agreements and frozen pricing profiles."}
      action={<Button type="button" onClick={() => setEditing(null)}>{de ? "Neuer Vertrag" : "New contract"}</Button>} />
    <p className="max-w-3xl rounded-lg border-l-4 border-orange-400 bg-orange-50 p-4 text-sm text-stone-700">
      {de ? "Abgeschlossene Leistungen können mit der gespeicherten Vereinbarung in der Abrechnung erfasst werden." : "Record completed work in billing using the saved agreement."}
    </p>
    <div className="flex flex-wrap gap-4 text-sm font-semibold text-orange-700"><Link href="/clients" className="underline">{de ? "Geschäftspartner" : "Business partners"}</Link>
      <Link href="/pricing/profiles" className="underline">{de ? "Preisprofile verwalten" : "Manage pricing profiles"}</Link></div>
    {(contracts.isLoading || clients.isLoading || profiles.isLoading || opportunities.isLoading) && <LoadingState />}
    {(contracts.isError || clients.isError || profiles.isError || opportunities.isError) && <ErrorState message={de ? "Verträge, Geschäftspartner oder Preisprofile konnten nicht geladen werden. Bitte aktualisieren." : "Could not load contracts, business partners or pricing profiles. Refresh to try again."} />}
    {editing !== undefined && <form key={editing?.id ?? "new"} onSubmit={submit} className="space-y-5 rounded-xl border border-stone-200 bg-white p-5">
      <h2 ref={formHeading} tabIndex={-1} className="text-xl font-bold">{editing ? (de ? "Vertrag bearbeiten" : "Edit contract") : (de ? "Neuer Vertrag" : "New contract")}</h2>
      {!!editing?.rates.length && <p className="text-sm text-stone-600">{de ? "Vertragspartner, Dienstleistung und Währung können nach der Preiszuweisung nicht geändert werden." : "The contracting party, service and currency cannot change after pricing is assigned."}</p>}
      <div className="grid gap-4 md:grid-cols-2">
        {field("reference", t.reference, "text", true, 100)}{field("title", t.title, "text", true, 250)}
        {select("contractType", t.type, options(labels.contractTypes), true)}
        {select("serviceType", t.service, options(labels.services), true, !!editing?.rates.length)}
        {select("clientId", t.party, partnerChoices, true, !!editing?.rates.length)}
        {select("intermediaryId", t.intermediary, partnerChoices)}{select("endClientId", t.endClient, partnerChoices)}
        {select("opportunityId", t.opportunity, opportunities.data?.map((o) => ({ value: o.id, name: `${o.reference} - ${o.title}` })) ?? [])}
        {select("frameworkId", t.framework, contracts.data?.filter((c) => c.contractType === "FrameworkAgreement" && c.id !== editing?.id).map((c) => ({ value: c.id, name: c.reference })) ?? [])}
        {field("contractDate", t.contractDate, "date")}{field("startDate", t.start, "date", true)}{field("endDate", t.end, "date")}
        {field("renewalTerms", t.renewal, "text", false, 1000)}{field("noticePeriod", t.notice, "text", false, 250)}
        {field("paymentTerms", t.terms, "text", false, 250)}{select("billingMethod", t.billing, options(labels.billing), true)}
        {field("currency", t.currency, "text", true, 3, !!editing?.rates.length)}{field("contractValue", t.value, "number")}
        {select("status", t.status, options(labels.contractStatuses), true)}{field("documentReference", t.document, "text", false, 500)}
      </div>
      <Field label={t.scope}><Textarea name="scopeSummary" maxLength={4000} defaultValue={editing?.scopeSummary ?? ""} /></Field>
      <div className="flex gap-2"><Button type="submit" disabled={save.isPending || clients.isLoading || clients.isError}>{de ? "Speichern" : "Save"}</Button>
        <Button type="button" variant="outline" onClick={() => setEditing(undefined)}>{de ? "Abbrechen" : "Cancel"}</Button></div>
    </form>}
    <div className="grid items-start gap-6 lg:grid-cols-[minmax(14rem,1fr)_minmax(0,2fr)]">
      <Card><CardHeader><CardTitle>{de ? "Vertrag auswählen" : "Select a contract"}</CardTitle></CardHeader><CardContent>
        {contracts.data?.length === 0 && <p className="text-sm text-stone-600">{de ? "Noch keine Verträge. Erstellen Sie einen neuen Vertrag." : "No contracts yet. Create a contract to get started."}</p>}
        <ul className="space-y-1">{contracts.data?.map((contract) => <li key={contract.id}><button type="button" onClick={() => setSelectedId(contract.id)} aria-pressed={selectedId === contract.id}
          className={`w-full rounded-lg px-3 py-3 text-left focus-visible:outline-2 focus-visible:outline-orange-500 ${selectedId === contract.id ? "bg-orange-50 text-orange-900" : "hover:bg-stone-50"}`}>
          <span className="block font-bold">{contract.reference}</span><span className="block text-sm">{contract.title} · {contract.clientName}</span>
        </button></li>)}</ul>
      </CardContent></Card>
      {selected && <div className="space-y-6">
        <Link className="inline-block text-sm font-semibold text-orange-700 underline focus-visible:outline-2 focus-visible:outline-orange-500" href={`/billing/work/new?serviceType=${selected.serviceType}&contractId=${selected.id}`}>{de ? "Vertragsleistung erfassen" : "Record contract work"}</Link>
        <Card><CardHeader><div className="flex flex-wrap items-start justify-between gap-3"><div><CardTitle>{selected.title}</CardTitle>
          <p className="mt-1 text-sm text-stone-600">{selected.reference} · {selected.clientName} · {translatedLabel(labels.contractStatuses, selected.status)}</p></div>
          <Button type="button" variant="outline" size="sm" onClick={() => setEditing(selected)}>{de ? "Bearbeiten" : "Edit"}</Button></div></CardHeader>
          <CardContent><dl className="grid gap-4 text-sm sm:grid-cols-2">{details.map(([label, value]) => <Detail key={label} label={label} value={value || (value === 0 ? 0 : null)} />)}</dl></CardContent>
        </Card>
        <Card><CardHeader><CardTitle>{de ? "Vereinbarte Preise" : "Agreed pricing"}</CardTitle></CardHeader><CardContent className="space-y-5">
          <p className="text-sm text-stone-600">{de ? "Gespeicherte Preise bleiben unverändert, auch wenn das Preisprofil später geändert wird." : "Saved prices remain unchanged if the pricing profile is edited later."}</p>
          {selected.rates.length === 0 && <p className="text-sm text-stone-600">{de ? "Noch keine Preise zugewiesen." : "No pricing assigned yet."}</p>}
          {selected.rates.map((rate) => <div key={rate.id} className="space-y-3 border-t border-stone-200 pt-4 text-sm">
            <div><p className="font-bold">{rate.snapshot.profile.name} (v{rate.pricingProfileVersion})</p>
              <p className="text-stone-600">{rate.effectiveFrom} — {rate.effectiveTo ?? "…"}</p>
              {rate.snapshot.profile.fixedPrice != null && <p>{de ? "Festpreis" : "Fixed price"}: {rate.snapshot.profile.fixedPrice} {rate.snapshot.profile.currency}</p>}
              {rate.snapshot.profile.rates.map((line) => <div key={line.id}>
                <p>{line.label}: {line.rate} {rate.snapshot.profile.currency} {pricingLabels.pricingUnit[line.unit]}</p>
                {line.includedQuantity > 0 && <p className="text-stone-600">{pricingCopy.included(line.includedQuantity)}</p>}
              </div>)}
              <p>{de ? "Strategie" : "Strategy"}: {pricingLabels.strategy[rate.snapshot.profile.strategy]}</p></div>
              {rate.snapshot.profile.strategy === "CostPlus" && rate.snapshot.profile.markupPercent != null &&
                <p className="text-stone-600">{pricingCopy.costPlus(rate.snapshot.profile.markupPercent)}</p>}
              {rate.snapshot.profile.strategy === "TargetMargin" && rate.snapshot.profile.targetMarginPercent != null &&
                <p className="text-stone-600">{pricingCopy.targetMargin(rate.snapshot.profile.targetMarginPercent)}</p>}
              {rate.snapshot.profile.minimumPrice != null &&
                <p className="text-stone-600">{pricingCopy.minimum(`${rate.snapshot.profile.minimumPrice} ${rate.snapshot.profile.currency}`)}</p>}
            {!rate.effectiveTo && <form className="flex flex-wrap items-end gap-3" onSubmit={(event) => {
              event.preventDefault(); const data = new FormData(event.currentTarget);
              closeRate.mutate({ id: selected.id, rateId: rate.id, effectiveTo: String(data.get("effectiveTo")) });
            }}><Field label={de ? "Gültig bis" : "End date"}><Input name="effectiveTo" type="date" required /></Field>
              <Button type="submit" variant="outline" disabled={closeRate.isPending}>{de ? "Zeitraum beenden" : "Close period"}</Button></form>}
          </div>)}
          <form key={`${selected.id}-${selected.rates.length}`} className="grid gap-4 border-t border-stone-200 pt-4 sm:grid-cols-2" onSubmit={(event) => {
            event.preventDefault(); const data = new FormData(event.currentTarget);
            assign.mutate({ id: selected.id, payload: { pricingProfileId: Number(data.get("profile")), effectiveFrom: data.get("from"), effectiveTo: data.get("to") || null } });
          }}>
            <div className="sm:col-span-2"><Field label={de ? "Preisprofil" : "Pricing profile"}><Select name="profile" required><option value="">—</option>
              {profiles.data?.filter((p) => p.businessUnit === "Digital" && p.isActive && (!p.clientId || p.clientId === selected.clientId) && (!p.serviceType || p.serviceType === selected.serviceType) && p.currency === selected.currency)
                .map((p) => <option key={p.id} value={p.id}>{p.name} (v{p.version})</option>)}</Select></Field></div>
            <Field label={de ? "Gültig ab" : "From"}><Input name="from" type="date" required /></Field>
            <Field label={de ? "Gültig bis" : "To"}><Input name="to" type="date" /></Field>
            <div><Button type="submit" disabled={assign.isPending || profiles.isLoading || profiles.isError}>{de ? "Preis zuweisen" : "Assign price"}</Button></div>
          </form>
        </CardContent></Card>
      </div>}
    </div>
  </div>;
}
