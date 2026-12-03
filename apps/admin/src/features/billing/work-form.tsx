"use client";

import { useQuery } from "@tanstack/react-query";
import { useRouter, useSearchParams } from "next/navigation";
import { useState, type FormEvent } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useClients } from "@/features/admin/hooks";
import { getContracts } from "@/features/express/api";
import { useAppContent, useLocale } from "@/i18n/locale-provider";
import { apiFetch } from "@/lib/api/client";
import { pricingUnits, serviceTypes, taxTreatments, type ServiceType } from "@/types/api";
import { ActionLink, billingLabel, Field, Heading, QueryState, useBillingMutation, useBillingText } from "./shared";

type DigitalContract = { id: number; reference: string; title: string; clientId: number; clientName: string; serviceType: ServiceType };
const express = ["ContractedRoute", "Subcontracting"];
const digital = ["SoftwareDevelopment", "ApiIntegration", "ItConsulting", "DigitalTransformation", "MaintenanceSupport"];

export function WorkForm() {
  const t = useBillingText();
  const labels = useAppContent().pricing.enums;
  const locale = useLocale();
  const router = useRouter();
  const params = useSearchParams();
  const initialService = serviceTypes.find((s) => s === params.get("serviceType")) ?? "ContractedRoute";
  const [service, setService] = useState<ServiceType>(initialService);
  const [kind, setKind] = useState(initialService === "ContractedRoute" ? "Route" : initialService === "Subcontracting" ? "Assignment" : digital.includes(initialService) ? "Timesheet" : "Manual");
  const [tax, setTax] = useState("");
  const [from, setFrom] = useState("");
  const [quantity, setQuantity] = useState("");
  const [unit, setUnit] = useState("");
  const [quantityError, setQuantityError] = useState(false);
  const [contractId, setContractId] = useState(params.get("contractId") ?? "");
  const clients = useClients();
  const contracts = useQuery({ queryKey: ["billing", "express-contracts", service], queryFn: () => getContracts(service === "Subcontracting" ? "Subcontracting" : "ContractedRoute"), enabled: express.includes(service) });
  const digitalContracts = useQuery({ queryKey: ["digital", "contracts"], queryFn: () => apiFetch<DigitalContract[]>("/api/proxy/digital/contracts"), enabled: digital.includes(service) });
  const mutation = useBillingMutation();
  const isManual = kind === "Manual";
  const availableContracts = express.includes(service) ? contracts.data : digitalContracts.data?.filter((c) => c.serviceType === service);
  const chosen = availableContracts?.find((c) => String(c.id) === contractId);
  const waiting = clients.isLoading || (!isManual && (contracts.isLoading && express.includes(service) || digitalContracts.isLoading && digital.includes(service)));
  const error = clients.error || (!isManual && (express.includes(service) ? contracts.error : digital.includes(service) ? digitalContracts.error : null));
  const kinds = express.includes(service) ? (service === "ContractedRoute" ? ["Route", "Manual"] : ["Assignment", "Manual"])
    : digital.includes(service) ? ["Timesheet", "Milestone", "Recurring", "Manual"] : ["Manual"];
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const value = (key: string) => String(data.get(key) ?? "").trim();
    if (!isManual && !chosen) return;
    const drivers = ["kilometres", "hours", "days", "deliveries", "stops", "parcels", "routes", "projects", "months"];
    const actualQuantities = Object.fromEntries(drivers.filter((key) => value(key) !== "").map((key) => [key, Number(value(key))]));
    const primaryDriver: Record<string, string> = { Kilometre: "kilometres", Hour: "hours", Day: "days", Delivery: "deliveries", Stop: "stops", Parcel: "parcels", Route: "routes", Project: "projects", Month: "months" };
    const primary = primaryDriver[unit];
    if (!isManual && primary && primary in actualQuantities && actualQuantities[primary] !== Number(quantity)) {
      setQuantityError(true);
      return;
    }
    setQuantityError(false);
    mutation.mutate({ path: "/work", payload: {
      clientId: isManual ? Number(value("clientId")) : chosen?.clientId, serviceType: service, kind,
      reference: value("reference"), description: value("description"), serviceFrom: value("serviceFrom"), serviceTo: value("serviceTo"),
      quantity: Number(value("quantity")), unit: value("unit"), unitPrice: isManual ? Number(value("unitPrice")) : null,
      expressContractId: !isManual && express.includes(service) ? Number(contractId) : null,
      digitalContractId: !isManual && digital.includes(service) ? Number(contractId) : null,
      evidence: value("evidence"), manualReason: isManual ? value("manualReason") : null,
      taxTreatment: value("taxTreatment"), taxEvidence: value("taxEvidence"), selfBilling: data.has("selfBilling"),
      actualQuantities: !isManual && Object.keys(actualQuantities).length ? actualQuantities : null,
    } }, { onSuccess: () => router.push("/billing/work") });
  };
  return <div className="space-y-6"><Heading title={t("Record completed work", "Abgeschlossene Leistung erfassen")}
    description={t("Record actual quantities and completion or acceptance evidence. Contract prices are calculated from the saved agreement.", "Tatsächliche Mengen und Leistungs- oder Abnahmenachweise erfassen. Vertragspreise werden aus der gespeicherten Vereinbarung berechnet.")}
    actions={<ActionLink href="/billing/work">{t("Back to work", "Zur Abrechnungsübersicht")}</ActionLink>} />
    <QueryState loading={waiting} error={error} />
    <form onSubmit={submit} className="max-w-4xl space-y-8">
      <section className="space-y-4"><h2 className="border-b border-stone-200 pb-2 text-lg font-bold">{t("Agreement and customer", "Vereinbarung und Kunde")}</h2>
        <div className="grid gap-4 sm:grid-cols-2"><Field label={t("Service", "Dienstleistung")}><Select value={service} onChange={(e) => {
          const next = e.target.value as ServiceType; setService(next); setContractId(""); setKind(next === "ContractedRoute" ? "Route" : next === "Subcontracting" ? "Assignment" : digital.includes(next) ? "Timesheet" : "Manual");
        }}>{serviceTypes.map((s) => <option value={s} key={s}>{labels.serviceType[s]}</option>)}</Select></Field>
          <Field label={t("Work type", "Leistungsart")}><Select value={kind} onChange={(e) => setKind(e.target.value)}>{kinds.map((k) => <option key={k} value={k}>{billingLabel(k, locale)}</option>)}</Select></Field>
          {isManual ? <Field label={t("Customer", "Kunde")}><Select name="clientId" required defaultValue=""><option value="">{t("Select customer", "Kunde auswählen")}</option>{clients.data?.map((c) => <option key={c.id} value={c.id}>{c.companyName}</option>)}</Select></Field>
            : <Field label={t("Saved agreement", "Gespeicherte Vereinbarung")} hint={t("The contracting party is the bill payer; an end client is not selected automatically.", "Der Vertragspartner ist Rechnungsempfänger; ein Endkunde wird nicht automatisch gewählt.")}>
              <Select value={contractId} required onChange={(e) => setContractId(e.target.value)}><option value="">{t("Select agreement", "Vereinbarung auswählen")}</option>{availableContracts?.map((c) => <option key={c.id} value={c.id}>{c.reference} — {c.title} ({c.clientName})</option>)}</Select></Field>}
          {chosen && !isManual && <p className="self-end pb-2 text-sm text-stone-600">{t("Bill payer", "Rechnungsempfänger")}: <strong>{chosen.clientName}</strong></p>}
        </div></section>
      <section className="space-y-4"><h2 className="border-b border-stone-200 pb-2 text-lg font-bold">{t("Completed work", "Abgeschlossene Leistung")}</h2>
        <div className="grid gap-4 sm:grid-cols-2"><Field label={t("Reference", "Referenz")}><Input name="reference" required maxLength={200} /></Field>
          <Field label={t("Description", "Beschreibung")}><Input name="description" required maxLength={2000} /></Field>
          <Field label={t("Service from", "Leistung von")}><Input name="serviceFrom" type="date" required value={from} onChange={(e) => setFrom(e.target.value)} /></Field>
          <Field label={t("Service to", "Leistung bis")}><Input name="serviceTo" type="date" min={from || undefined} required /></Field>
          <Field label={t("Actual quantity", "Tatsächliche Menge")}><Input name="quantity" type="number" step="0.0001" min="0.0001" max="1000000" required value={quantity} onChange={(e) => setQuantity(e.target.value)} /></Field>
          <Field label={t("Unit", "Einheit")}><Select name="unit" required value={unit} onChange={(e) => setUnit(e.target.value)}><option value="">{t("Select unit", "Einheit auswählen")}</option>{pricingUnits.map((u) => <option key={u} value={u}>{labels.pricingUnit[u]}</option>)}</Select></Field>
          {isManual && <Field label={t("Unit price (net EUR)", "Einzelpreis (netto EUR)")}><Input name="unitPrice" type="number" step="0.01" min="0" required /></Field>}
          {isManual && <Field label={t("Reason for manual entry", "Grund der manuellen Erfassung")}><Input name="manualReason" required maxLength={2000} /></Field>}</div>
        {!isManual && <details className="space-y-4 rounded-lg border border-stone-200 p-4"><summary className="cursor-pointer font-semibold focus-visible:outline-2 focus-visible:outline-orange-500">{t("Additional actual quantities", "Zusätzliche tatsächliche Mengen")}</summary>
          <p className="text-sm text-stone-600">{t("For agreements with multiple price components, enter the actual quantities used for each component. The primary quantity is filled automatically; if also entered below, it must match.", "Bei Vereinbarungen mit mehreren Preiskomponenten die tatsächlich erbrachten Mengen je Komponente eingeben. Die Hauptmenge wird automatisch übernommen; falls unten ebenfalls angegeben, muss sie übereinstimmen.")}</p>
          {quantityError && <p role="alert" className="text-sm text-rose-700">{t("The additional quantity for the primary unit must match the actual quantity above.", "Die zusätzliche Menge der Haupteinheit muss mit der tatsächlichen Menge oben übereinstimmen.")}</p>}
          <div className="grid gap-3 sm:grid-cols-3">{([
            ["kilometres", "Kilometre"], ["hours", "Hour"], ["days", "Day"], ["deliveries", "Delivery"], ["stops", "Stop"],
            ["parcels", "Parcel"], ["routes", "Route"], ["projects", "Project"], ["months", "Month"],
          ] as const).map(([name, unit]) => <Field key={name} label={labels.pricingUnit[unit]}><Input name={name} type="number" step="0.0001" min="0" max="1000000" /></Field>)}</div></details>}
        <Field label={t("Completion or acceptance evidence", "Leistungs- oder Abnahmenachweis")}><Textarea name="evidence" required maxLength={2000} /></Field></section>
      <section className="space-y-4"><h2 className="border-b border-stone-200 pb-2 text-lg font-bold">{t("Tax and billing", "Steuer und Abrechnung")}</h2>
        <div className="grid gap-4 sm:grid-cols-2"><Field label={t("Tax treatment", "Steuerbehandlung")}><Select name="taxTreatment" required value={tax} onChange={(e) => setTax(e.target.value)}><option value="">{t("Select treatment", "Steuerbehandlung auswählen")}</option>{taxTreatments.map((v) => <option key={v} value={v}>{labels.taxTreatment[v]}</option>)}</Select></Field>
          <Field label={t("Tax decision evidence", "Nachweis der Steuerentscheidung")}><Input name="taxEvidence" required={!!tax && tax !== "StandardGermanVat"} maxLength={2000} /></Field></div>
        <label className="flex items-center gap-2 text-sm font-semibold"><input name="selfBilling" type="checkbox" className="accent-orange-500" />{t("Customer uses self-billing", "Kunde nutzt Gutschriftverfahren")}</label></section>
      <Button type="submit" disabled={mutation.isPending || waiting || !!error || (!isManual && !chosen)}>{t("Save completed work", "Leistung speichern")}</Button>
    </form></div>;
}
