"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { useState, type FormEvent } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useAppContent, useLocale } from "@/i18n/locale-provider";
import { get, type Work } from "./api";
import { canInvoiceSelection } from "./selection";
import { ActionLink, billingLabel, Field, Heading, money, QueryState, tableClass, tdClass, thClass, useBillingMutation, useBillingText } from "./shared";

export function WorkList() {
  const t = useBillingText();
  const locale = useLocale();
  const router = useRouter();
  const labels = useAppContent().pricing.enums;
  const query = useQuery({ queryKey: ["billing", "work"], queryFn: () => get<Work[]>("/work") });
  const mutation = useBillingMutation();
  const [selected, setSelected] = useState<number[]>([]);
  const [decision, setDecision] = useState<{ id: number; action: "approve" | "hold" | "settlement" } | null>(null);
  const [batchOpen, setBatchOpen] = useState(false);
  const selectedWork = query.data?.filter((item) => selected.includes(item.id)) ?? [];
  const consistent = selectedWork.length === selected.length && canInvoiceSelection(selectedWork);
  const decidedWork = query.data?.find((item) => item.id === decision?.id);
  const submitInvoice = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!consistent) return;
    const data = new FormData(event.currentTarget);
    const buyerReference = String(data.get("buyerReference") ?? "").trim();
    if (!buyerReference) return;
    mutation.mutate({ path: "/invoices", payload: { workIds: selected, paymentTermsDays: Number(data.get("paymentTermsDays")), buyerReference } }, { onSuccess: (result) => {
      setSelected([]);
      if (typeof result === "object" && result !== null && "id" in result && typeof result.id === "number") router.push(`/billing/invoices/${result.id}`);
    } });
  };
  return <div className="space-y-6">
    <Heading title={t("Ready to invoice", "Abrechnungsübersicht")} description={t("Review completed work, record evidence and prepare invoices for one customer and service at a time.", "Abgeschlossene Leistungen prüfen, Nachweise erfassen und Rechnungen je Kunde und Leistung vorbereiten.")}
      actions={<div className="flex flex-wrap gap-2"><ActionLink href="/billing/work/new">{t("Add completed work", "Leistung erfassen")}</ActionLink>
        <Button size="sm" disabled={mutation.isPending} onClick={() => mutation.mutate({ path: "/sync-deliveries" })}>{t("Sync deliveries", "Lieferungen synchronisieren")}</Button></div>} />
    <div className="flex flex-wrap items-center gap-3"><Button size="sm" variant="outline" disabled={mutation.isPending} onClick={() => setBatchOpen(!batchOpen)} aria-expanded={batchOpen}>{t("Prepare draft batches", "Entwürfe gesammelt vorbereiten")}</Button>
      <p className="text-sm text-stone-600">{t("Prices for contracted work come from the saved agreement.", "Preise für Vertragsleistungen stammen aus der gespeicherten Vereinbarung.")}</p></div>
    {batchOpen && <form className="space-y-4 border-l-4 border-orange-500 bg-white p-4" onSubmit={(event) => {
      event.preventDefault(); const data = new FormData(event.currentTarget);
      mutation.mutate({ path: "/prepare-drafts", payload: { through: String(data.get("through")), paymentTermsDays: Number(data.get("paymentTermsDays")), buyerReference: String(data.get("buyerReference") ?? "").trim() || null } }, {
        onSuccess: (result) => { if (Array.isArray(result) && result.length > 0) { setBatchOpen(false); router.push("/billing/invoices"); } },
      });
    }}><h2 className="font-bold">{t("Prepare draft batches", "Entwürfe gesammelt vorbereiten")}</h2>
      <p className="max-w-3xl text-sm text-stone-600">{t("Approved outgoing work through the selected date is grouped by customer and tax treatment. Held and self-billed work is excluded. Add a buyer reference to every draft before issuing.", "Freigegebene ausgehende Leistungen bis zum gewählten Datum werden nach Kunde und Steuerbehandlung gruppiert. Zurückgestellte Leistungen und Gutschriftverfahren sind ausgeschlossen. Ergänzen Sie vor dem Ausstellen die Käuferreferenz jedes Entwurfs.")}</p>
      <div className="grid gap-3 sm:grid-cols-2"><Field label={t("Work through", "Leistungen bis")}><Input name="through" type="date" required /></Field>
        <Field label={t("Payment terms (days)", "Zahlungsziel (Tage)")}><Input name="paymentTermsDays" type="number" min="1" max="365" defaultValue="14" required /></Field>
        <Field label={t("Shared buyer reference (optional)", "Gemeinsame Käuferreferenz (optional)")} hint={t("Only enter a reference if it applies to every customer in this batch. Otherwise set each draft's reference separately.", "Nur eingeben, wenn die Referenz für alle Kunden dieser Sammelabrechnung gilt. Andernfalls in jedem Entwurf einzeln ergänzen.")}><Input name="buyerReference" maxLength={200} /></Field></div>
      <div className="flex gap-2"><Button type="submit" disabled={mutation.isPending}>{t("Create drafts", "Entwürfe erstellen")}</Button><Button variant="outline" onClick={() => setBatchOpen(false)}>{t("Cancel", "Abbrechen")}</Button></div></form>}
    <QueryState loading={query.isLoading} error={query.error} empty={query.data?.length === 0 ? t("No work yet. Sync completed deliveries or add completed work.", "Noch keine Leistungen. Synchronisieren Sie Lieferungen oder erfassen Sie eine Leistung.") : undefined} />
    {!!query.data?.length && <div className="overflow-x-auto"><table className={tableClass}>
      <thead><tr>{[t("Select", "Auswahl"), t("Work", "Leistung"), t("Customer", "Kunde"), t("Period", "Zeitraum"), t("Net", "Netto"), t("Status", "Status"), t("Action", "Aktion")].map((s) => <th className={thClass} key={s}>{s}</th>)}</tr></thead>
      <tbody>{query.data.map((item) => <tr key={item.id}>
        <td className={tdClass}><input type="checkbox" className="accent-orange-500 focus-visible:outline-2 focus-visible:outline-orange-500" aria-label={`${t("Select", "Auswählen")} ${item.reference}`} checked={selected.includes(item.id)} disabled={item.status !== "Approved" || item.selfBilling || mutation.isPending}
          onChange={(e) => setSelected(e.target.checked ? [...selected, item.id] : selected.filter((id) => id !== item.id))} /></td>
        <td className={tdClass}><strong>{item.reference}</strong><div>{item.description}</div><div className="text-stone-500">{labels.serviceType[item.serviceType]} / {billingLabel(item.kind, locale)}</div>
          <div className="text-stone-600">{item.quantity} {labels.pricingUnit[item.unit]} · {labels.taxTreatment[item.taxTreatment]}</div>
          {item.pricingSnapshot?.priceLines?.map((line, index) => <div key={`${line.description}-${index}`} className="text-stone-600">{line.description}: {line.quantity} {labels.pricingUnit[line.unit]} × {money(line.unitPrice, "EUR", locale)} = {money(line.netTotal, "EUR", locale)}</div>)}
          {!item.pricingSnapshot?.priceLines?.length && <div className="text-stone-600">{item.quantity} {labels.pricingUnit[item.unit]} × {money(item.unitPrice, "EUR", locale)}</div>}
          {item.evidence && <div className="text-stone-600">{t("Evidence", "Nachweis")}: {item.evidence}</div>}</td>
        <td className={tdClass}>{item.clientCompanyName}</td><td className={tdClass}>{item.serviceFrom} – {item.serviceTo}</td>
        <td className={tdClass}>{money(item.netTotal, "EUR", locale)}</td><td className={tdClass}>{billingLabel(item.status, locale)}{item.selfBilling && <div>{t("Self-billing", "Gutschriftverfahren")}</div>}{item.invoiceId && <Link className="block text-orange-700 underline" href={`/billing/invoices/${item.invoiceId}`}>{t("View invoice", "Rechnung ansehen")}</Link>}</td>
        <td className={tdClass}><div className="flex gap-2">
          {(item.status === "Pending" || item.status === "Held") && <Button size="sm" variant="outline" disabled={mutation.isPending} onClick={() => setDecision({ id: item.id, action: "approve" })}>{t("Approve", "Freigeben")}</Button>}
          {["Pending", "Approved", "Held"].includes(item.status) && <Button size="sm" variant="outline" disabled={mutation.isPending} onClick={() => setDecision({ id: item.id, action: "hold" })}>{t("Hold", "Zurückstellen")}</Button>}
          {item.selfBilling && item.status === "Approved" && <Button size="sm" variant="outline" disabled={mutation.isPending} onClick={() => setDecision({ id: item.id, action: "settlement" })}>{t("Record settlement", "Gutschrift erfassen")}</Button>}</div></td>
      </tr>)}</tbody></table></div>}
    {decision && <form className="space-y-3 border-l-4 border-orange-500 bg-white p-4" onSubmit={(event) => {
      event.preventDefault(); const data = new FormData(event.currentTarget); const value = String(data.get("note") ?? "").trim();
      if (!value) return;
      const payload = decision.action === "approve" ? { evidence: value, taxEvidence: String(data.get("taxEvidence") ?? "").trim() || null } : decision.action === "hold" ? { reason: value } : {
        evidence: value, reference: String(data.get("reference") ?? "").trim(), amount: Number(data.get("amount")), receivedAt: new Date(String(data.get("receivedAt"))).toISOString(),
      };
      mutation.mutate({ path: `/work/${decision.id}/${decision.action}`, payload }, { onSuccess: () => setDecision(null) });
    }}><h2 className="font-bold">{decision.action === "approve" ? t("Confirm approval", "Freigabe bestätigen") : decision.action === "hold" ? t("Place work on hold", "Leistung zurückstellen") : t("Record self-billing settlement", "Gutschrift erfassen")}</h2>
      {decision.action === "settlement" && <div className="grid gap-3 sm:grid-cols-3"><Field label={t("Reference", "Referenz")}><Input name="reference" required /></Field><Field label={t("Amount", "Betrag")}><Input name="amount" type="number" min="0.01" step="0.01" required /></Field><Field label={t("Received date", "Eingangsdatum")}><Input name="receivedAt" type="date" required /></Field></div>}
      {decision.action === "settlement" && <p className="text-sm text-stone-600">{t("The settlement must match the agreed gross amount. Hold the work to reconcile any difference.", "Die Gutschrift muss dem vereinbarten Bruttobetrag entsprechen. Stellen Sie Abweichungen zur Klärung zurück.")}</p>}
      <Field label={decision.action === "hold" ? t("Reason for hold", "Grund der Zurückstellung") : t("Evidence of completion or acceptance", "Nachweis der Leistung oder Abnahme")}><Input name="note" required maxLength={2000} /></Field>
      {decision.action === "approve" && decidedWork?.taxTreatment !== "StandardGermanVat" && <Field label={t("Tax decision evidence", "Nachweis der Steuerentscheidung")} hint={t("For reverse charge, confirm the customer's VAT ID has been validated.", "Bei Reverse Charge die Prüfung der USt-IdNr. des Kunden bestätigen.")}><Input name="taxEvidence" required maxLength={2000} defaultValue={decidedWork?.taxEvidence ?? ""} /></Field>}
      <div className="flex gap-2"><Button type="submit" disabled={mutation.isPending}>{t("Confirm", "Bestätigen")}</Button><Button variant="outline" onClick={() => setDecision(null)}>{t("Cancel", "Abbrechen")}</Button></div></form>}
    {selected.length > 0 && <form onSubmit={submitInvoice} className="space-y-4 border-t border-stone-300 pt-5">
      <h2 className="text-lg font-bold">{t("Create invoice draft", "Rechnungsentwurf erstellen")} ({selected.length})</h2>
      {!consistent && <p role="alert" className="text-sm text-rose-700">{t("Select approved, non-self-billed work for the same customer, service and tax treatment.", "Wählen Sie freigegebene Leistungen ohne Gutschriftverfahren für denselben Kunden, dieselbe Leistung und Steuerbehandlung.")}</p>}
      <div className="grid gap-4 sm:grid-cols-2"><Field label={t("Payment terms (days)", "Zahlungsziel (Tage)")}><Input type="number" name="paymentTermsDays" min="1" max="365" defaultValue="14" required /></Field>
        <Field label={t("Buyer reference", "Käuferreferenz")} hint={t("Enter the customer purchase order or reference; for public buyers, use the Leitweg-ID.", "Bestellnummer oder Referenz des Kunden eingeben; bei öffentlichen Auftraggebern die Leitweg-ID verwenden.")}><Input name="buyerReference" required pattern=".*\S.*" maxLength={200} /></Field></div>
      <Button type="submit" disabled={!consistent || mutation.isPending}>{t("Create draft", "Entwurf erstellen")}</Button>
    </form>}
  </div>;
}
