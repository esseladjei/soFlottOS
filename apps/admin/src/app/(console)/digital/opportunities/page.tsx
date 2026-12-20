"use client";

import Link from "next/link";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState, type FormEvent } from "react";
import { toast } from "sonner";
import { ErrorState, LoadingState, PageHeader } from "@/components/layout/states";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useClients } from "@/features/admin/hooks";
import { Detail, Field, digitalLabels, translatedLabel } from "@/features/digital/ui";
import { useLocale } from "@/i18n/locale-provider";
import { ApiError, apiFetch } from "@/lib/api/client";

type Opportunity = {
  id: number; reference: string; title: string; serviceCategory: string; source: string; status: string;
  clientId: number | null; intermediaryId: number | null; endClientId: number | null;
  description: string | null; requirements: string | null; requiredSkills: string | null;
  estimatedValue: number | null; proposedRate: number | null; expectedDuration: string | null;
  expectedStartDate: string | null; probability: number | null; ownerId: number | null; notes: string | null;
};
type OpportunityForm = Omit<Opportunity, "id">;
const blank: OpportunityForm = {
  reference: "", title: "", serviceCategory: "", source: "DirectProspecting", status: "New",
  clientId: null, intermediaryId: null, endClientId: null, description: null, requirements: null,
  requiredSkills: null, estimatedValue: null, proposedRate: null, expectedDuration: null,
  expectedStartDate: null, probability: null, ownerId: null, notes: null,
};

export default function DigitalOpportunitiesPage() {
  const locale = useLocale();
  const de = locale === "de";
  const labels = digitalLabels[locale];
  const queryClient = useQueryClient();
  const [form, setForm] = useState<OpportunityForm>(blank);
  const [editing, setEditing] = useState<number | null | undefined>(undefined);
  const [selectedId, setSelectedId] = useState<number | null>(null);
  const formHeading = useRef<HTMLHeadingElement>(null);
  useEffect(() => {
    if (editing !== undefined) formHeading.current?.focus();
  }, [editing]);
  const opportunities = useQuery({
    queryKey: ["digital", "opportunities"],
    queryFn: () => apiFetch<Opportunity[]>("/api/proxy/digital/opportunities"),
  });
  const clients = useClients();
  const selected = opportunities.data?.find((item) => item.id === selectedId);
  const partner = (id: number | null) => clients.data?.find((client) => client.id === id)?.companyName ?? (id ? `#${id}` : "—");
  const save = useMutation({
    mutationFn: () => apiFetch<Opportunity>(`/api/proxy/digital/opportunities${editing == null ? "" : `/${editing}`}`, {
      method: editing == null ? "POST" : "PUT", body: JSON.stringify(form),
    }),
    onSuccess: async (item) => {
      await queryClient.invalidateQueries({ queryKey: ["digital", "opportunities"] });
      setSelectedId(item.id);
      setEditing(undefined);
      setForm(blank);
      toast.success(de ? "Verkaufschance gespeichert." : "Opportunity saved.");
    },
    onError: (error) => toast.error(error instanceof ApiError ? error.message : (de ? "Speichern fehlgeschlagen." : "Could not save.")),
  });
  const update = <K extends keyof OpportunityForm>(key: K, value: OpportunityForm[K]) => setForm((current) => ({ ...current, [key]: value }));
  const submit = (event: FormEvent) => { event.preventDefault(); save.mutate(); };
  const startEditing = (item: Opportunity) => {
    const { id, ...values } = item;
    setForm(values);
    setEditing(id);
  };
  const names = de
    ? { reference: "Referenz", title: "Titel", service: "Dienstleistung", source: "Quelle", status: "Status", client: "Kunde / Interessent", intermediary: "Vermittler", endClient: "Endkunde", description: "Beschreibung", requirements: "Anforderungen", skills: "Benötigte Fähigkeiten", value: "Geschätzter Wert", rate: "Vorgeschlagener Satz", duration: "Erwartete Dauer", start: "Erwarteter Beginn", probability: "Wahrscheinlichkeit (%)", notes: "Notizen" }
    : { reference: "Reference", title: "Title", service: "Service category", source: "Source", status: "Status", client: "Client / prospect", intermediary: "Intermediary", endClient: "End client", description: "Description", requirements: "Requirements", skills: "Required skills", value: "Estimated value", rate: "Proposed rate", duration: "Expected duration", start: "Expected start", probability: "Probability (%)", notes: "Notes" };
  const partnerField = (key: "clientId" | "intermediaryId" | "endClientId", label: string) => <Field label={label}>
    <Select value={form[key] ?? ""} onChange={(event) => update(key, event.target.value ? Number(event.target.value) : null)}>
      <option value="">—</option>{clients.data?.map((client) => <option key={client.id} value={client.id}>{client.companyName}</option>)}
    </Select>
  </Field>;

  return <div className="space-y-6">
    <PageHeader title={de ? "Digital: Verkaufschancen" : "Digital opportunities"}
      description={de ? "Verkaufschancen und ihre Geschäftspartner verwalten." : "Manage opportunities and their business partners."}
      action={<Button type="button" onClick={() => { setForm(blank); setEditing(null); }}>{de ? "Neue Verkaufschance" : "New opportunity"}</Button>} />
    <div className="flex flex-wrap gap-4 text-sm font-semibold text-orange-700">
      <Link href="/clients" className="underline">{de ? "Geschäftspartner" : "Business partners"}</Link>
      <Link href="/digital/contracts" className="underline">{de ? "Vertragsregister" : "Contract register"}</Link>
    </div>
    {(opportunities.isLoading || clients.isLoading) && <LoadingState />}
    {(opportunities.isError || clients.isError) && <ErrorState message={de ? "Verkaufschancen oder Geschäftspartner konnten nicht geladen werden. Bitte aktualisieren." : "Could not load opportunities or business partners. Refresh to try again."} />}
    {editing !== undefined && <form onSubmit={submit} className="space-y-5 rounded-xl border border-stone-200 bg-white p-5">
      <h2 ref={formHeading} tabIndex={-1} className="text-xl font-bold">{editing === null ? (de ? "Neue Verkaufschance" : "New opportunity") : (de ? "Verkaufschance bearbeiten" : "Edit opportunity")}</h2>
      <div className="grid gap-4 md:grid-cols-2">
        <Field label={names.reference}><Input required maxLength={100} value={form.reference} onChange={(e) => update("reference", e.target.value)} /></Field>
        <Field label={names.title}><Input required maxLength={250} value={form.title} onChange={(e) => update("title", e.target.value)} /></Field>
        <Field label={names.service}><Input required maxLength={150} value={form.serviceCategory} onChange={(e) => update("serviceCategory", e.target.value)} /></Field>
        <Field label={names.source}><Select value={form.source} onChange={(e) => update("source", e.target.value)}>{Object.entries(labels.sources).map(([value, name]) => <option key={value} value={value}>{name}</option>)}</Select></Field>
        <Field label={names.status}><Select value={form.status} onChange={(e) => update("status", e.target.value)}>{Object.entries(labels.opportunityStatuses).map(([value, name]) => <option key={value} value={value}>{name}</option>)}</Select></Field>
        {partnerField("clientId", names.client)}{partnerField("intermediaryId", names.intermediary)}{partnerField("endClientId", names.endClient)}
        <Field label={names.value}><Input type="number" min={0} step="0.01" value={form.estimatedValue ?? ""} onChange={(e) => update("estimatedValue", e.target.value === "" ? null : Number(e.target.value))} /></Field>
        <Field label={names.rate}><Input type="number" min={0} step="0.01" value={form.proposedRate ?? ""} onChange={(e) => update("proposedRate", e.target.value === "" ? null : Number(e.target.value))} /></Field>
        <Field label={names.duration}><Input maxLength={150} value={form.expectedDuration ?? ""} onChange={(e) => update("expectedDuration", e.target.value)} /></Field>
        <Field label={names.start}><Input type="date" value={form.expectedStartDate ?? ""} onChange={(e) => update("expectedStartDate", e.target.value || null)} /></Field>
        <Field label={names.probability}><Input type="number" min={0} max={100} step={1} value={form.probability ?? ""} onChange={(e) => update("probability", e.target.value === "" ? null : Number(e.target.value))} /></Field>
        <Field label={names.skills}><Input maxLength={2000} value={form.requiredSkills ?? ""} onChange={(e) => update("requiredSkills", e.target.value)} /></Field>
      </div>
      <Field label={names.description}><Textarea maxLength={4000} value={form.description ?? ""} onChange={(e) => update("description", e.target.value)} /></Field>
      <Field label={names.requirements}><Textarea maxLength={4000} value={form.requirements ?? ""} onChange={(e) => update("requirements", e.target.value)} /></Field>
      <Field label={names.notes}><Textarea maxLength={4000} value={form.notes ?? ""} onChange={(e) => update("notes", e.target.value)} /></Field>
      <div className="flex gap-2"><Button type="submit" disabled={save.isPending || clients.isLoading || clients.isError}>{de ? "Speichern" : "Save"}</Button>
        <Button type="button" variant="outline" onClick={() => setEditing(undefined)}>{de ? "Abbrechen" : "Cancel"}</Button></div>
    </form>}
    <div className="grid items-start gap-6 lg:grid-cols-[minmax(14rem,1fr)_minmax(0,2fr)]">
      <Card><CardHeader><CardTitle>{de ? "Verkaufschancen" : "Opportunities"}</CardTitle></CardHeader><CardContent>
        {opportunities.data?.length === 0 && <p className="text-sm text-stone-600">{de ? "Noch keine Verkaufschancen. Erstellen Sie eine neue Verkaufschance." : "No opportunities yet. Create an opportunity to get started."}</p>}
        <ul className="space-y-1">{opportunities.data?.map((item) => <li key={item.id}><button type="button" onClick={() => setSelectedId(item.id)}
          aria-pressed={selectedId === item.id} className={`w-full rounded-lg px-3 py-3 text-left focus-visible:outline-2 focus-visible:outline-orange-500 ${selectedId === item.id ? "bg-orange-50 text-orange-900" : "hover:bg-stone-50"}`}>
          <span className="block font-bold">{item.reference}</span><span className="block text-sm">{item.title}</span>
          <span className="block text-xs text-stone-500">{translatedLabel(labels.opportunityStatuses, item.status)}</span>
        </button></li>)}</ul>
      </CardContent></Card>
      {selected && <Card><CardHeader><div className="flex flex-wrap items-start justify-between gap-3"><div><CardTitle>{selected.title}</CardTitle>
        <p className="mt-1 text-sm text-stone-600">{selected.reference} · {translatedLabel(labels.opportunityStatuses, selected.status)}</p></div>
        <Button type="button" variant="outline" size="sm" onClick={() => startEditing(selected)}>{de ? "Bearbeiten" : "Edit"}</Button></div></CardHeader>
        <CardContent><dl className="grid gap-4 text-sm sm:grid-cols-2">
          <Detail label={names.service} value={selected.serviceCategory} /><Detail label={names.source} value={translatedLabel(labels.sources, selected.source)} />
          <Detail label={names.client} value={partner(selected.clientId)} /><Detail label={names.intermediary} value={partner(selected.intermediaryId)} />
          <Detail label={names.endClient} value={partner(selected.endClientId)} /><Detail label={names.value} value={selected.estimatedValue} />
          <Detail label={names.rate} value={selected.proposedRate} /><Detail label={names.duration} value={selected.expectedDuration || null} />
          <Detail label={names.start} value={selected.expectedStartDate} /><Detail label={names.probability} value={selected.probability} />
          <Detail label={names.skills} value={selected.requiredSkills || null} /><Detail label={names.description} value={selected.description || null} />
          <Detail label={names.requirements} value={selected.requirements || null} /><Detail label={names.notes} value={selected.notes || null} />
        </dl></CardContent></Card>}
    </div>
  </div>;
}
