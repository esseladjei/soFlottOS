"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { useState, type FormEvent } from "react";
import { toast } from "sonner";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { useLocale } from "@/i18n/locale-provider";
import { download, get, printPdf, type Dispatch, type Invoice, type Party } from "./api";
import { ActionLink, billingLabel, Field, Heading, money, QueryState, tableClass, tdClass, thClass, useBillingMutation, useBillingText } from "./shared";

export function InvoiceList() {
  const t = useBillingText(); const locale = useLocale();
  const query = useQuery({ queryKey: ["billing", "invoices"], queryFn: () => get<Invoice[]>("/invoices") });
  return <div className="space-y-6"><Heading title={t("Invoices", "Rechnungen")} description={t("Review drafts, issued invoices and corrections.", "Entwürfe, ausgestellte Rechnungen und Korrekturen prüfen.")}
    actions={<div className="flex flex-wrap gap-2"><ActionLink href="/billing/work">{t("Ready to invoice", "Abrechnungsübersicht")}</ActionLink><ActionLink href="/invoices">{t("Legacy invoices", "Bisherige Rechnungen")}</ActionLink></div>} />
    <QueryState loading={query.isLoading} error={query.error} empty={query.data?.length === 0 ? t("No invoices yet. Select approved work to create a draft.", "Noch keine Rechnungen. Wählen Sie freigegebene Leistungen für einen Entwurf.") : undefined} />
    {!!query.data?.length && <div className="overflow-x-auto"><table className={tableClass}><thead><tr>{[t("Invoice", "Rechnung"), t("Customer", "Kunde"), t("Status", "Status"), t("Due", "Fällig"), t("Total", "Betrag"), t("Balance", "Offen")].map((x) => <th className={thClass} key={x}>{x}</th>)}</tr></thead>
      <tbody>{query.data.map((invoice) => <tr key={invoice.id}><td className={tdClass}><Link className="font-bold text-orange-700 underline focus-visible:outline-2 focus-visible:outline-orange-500" href={`${invoice.isSharedBilling ? "/billing/invoices" : "/invoices"}/${invoice.id}`}>{invoice.invoiceNumber ?? `${t("Draft", "Entwurf")} #${invoice.id}`}</Link></td>
        <td className={tdClass}>{invoice.clientCompanyName}</td><td className={tdClass}>{billingLabel(invoice.status, locale)}</td><td className={tdClass}>{invoice.dueDate ?? "—"}</td>
        <td className={tdClass}>{money(invoice.grossTotal, invoice.currency, locale)}</td><td className={tdClass}>{money(invoice.balance, invoice.currency, locale)}</td></tr>)}</tbody></table></div>}
  </div>;
}

function Address({ title, party }: { title: string; party: Party | null }) {
  const t = useBillingText();
  return <div><h3 className="font-bold">{title}</h3>{party ? <div className="mt-2 whitespace-pre-line text-sm leading-6">
    {party.companyName}{"\n"}{party.street}{"\n"}{party.postalCode} {party.city}{"\n"}{party.countryCode}
    {party.taxNumber && <div>{t("Tax number", "Steuernummer")}: {party.taxNumber}</div>}{party.vatId && <div>{t("VAT ID", "USt-IdNr.")}: {party.vatId}</div>}
    {party.taxIdNumber && <div>{t("Tax ID", "Steuer-ID")}: {party.taxIdNumber}</div>}{party.email && <div>{party.email}</div>}{party.phone && <div>{party.phone}</div>}
    {party.iban && <div>IBAN: {party.iban}</div>}{party.bic && <div>BIC: {party.bic}</div>}{party.bankName && <div>{party.bankName}</div>}
    {party.registrationCourt && <div>{party.registrationCourt} {party.registrationNumber}</div>}{party.managingDirector && <div>{party.managingDirector}</div>}
  </div> : <p className="mt-2 text-sm text-stone-600">{t("Snapshot not available.", "Adressstand nicht verfügbar.")}</p>}</div>;
}

function DraftControls({ invoice }: { invoice: Invoice }) {
  const t = useBillingText();
  const mutation = useBillingMutation();
  const [reference, setReference] = useState(invoice.buyerReference ?? "");
  const saved = invoice.buyerReference?.trim() ?? "";
  const dirty = reference.trim() !== saved;
  return <div className="billing-controls space-y-4">
    <div className="flex flex-wrap gap-2"><Button disabled={mutation.isPending || !saved || dirty} onClick={() => mutation.mutate({ path: `/invoices/${invoice.id}/issue` })}>{t("Issue invoice", "Rechnung ausstellen")}</Button>
      <Button variant="outline" disabled={mutation.isPending} onClick={() => mutation.mutate({ path: `/invoices/${invoice.id}/void-draft` })}>{t("Void draft", "Entwurf verwerfen")}</Button></div>
    <form className="space-y-3 border-l-4 border-orange-500 bg-white p-4" onSubmit={(event) => {
      event.preventDefault();
      if (reference.trim()) mutation.mutate({ path: `/invoices/${invoice.id}/buyer-reference`, method: "PUT", payload: { buyerReference: reference.trim() } });
    }}><Field label={t("Buyer reference", "Käuferreferenz")} hint={t("Enter the customer purchase order or reference; for public buyers, use the Leitweg-ID. Save before issue.", "Bestellnummer oder Referenz des Kunden eingeben; bei öffentlichen Auftraggebern die Leitweg-ID verwenden. Vor Ausstellung speichern.")}>
      <Input name="buyerReference" required pattern=".*\S.*" maxLength={200} value={reference} onChange={(event) => setReference(event.target.value)} /></Field>
      <Button type="submit" variant="outline" disabled={mutation.isPending || !dirty || !reference.trim()}>{t("Save buyer reference", "Käuferreferenz speichern")}</Button></form>
  </div>;
}

export function InvoiceDetail({ id }: { id: number }) {
  const t = useBillingText(); const locale = useLocale();
  const router = useRouter();
  const query = useQuery({ queryKey: ["billing", "invoice", id], queryFn: () => get<Invoice>(`/invoices/${id}`), enabled: Number.isInteger(id) && id > 0 });
  const invoice = query.data;
  const draft = invoice?.status === "Draft";
  const issued = !!invoice && invoice.isSharedBilling && !draft && invoice.status !== "Cancelled";
  const dispatches = useQuery({ queryKey: ["billing", "dispatches", id], queryFn: () => get<Dispatch[]>(`/invoices/${id}/dispatches`), enabled: issued,
    refetchInterval: (state) => state.state.data?.some((d) => d.status === "Pending" || d.status === "Processing") ? 5000 : false });
  const mutation = useBillingMutation();
  const [downloading, setDownloading] = useState(false);
  const requestDocument = async (format: "pdf" | "xml") => {
    setDownloading(true);
    try { await download(id, format); } catch (error) { toast.error(error instanceof Error ? error.message : t("Document unavailable.", "Dokument nicht verfügbar.")); } finally { setDownloading(false); }
  };
  const printDocument = async () => {
    if (draft) { window.print(); return; }
    setDownloading(true);
    try {
      await printPdf(id, () => toast.info(t("Your browser requires printing from the PDF viewer toolbar.", "Ihr Browser erfordert das Drucken über die Werkzeugleiste der PDF-Anzeige.")));
      toast.info(t("Use the PDF viewer's print control.", "Verwenden Sie die Druckfunktion des PDF-Anzeigeprogramms."));
    } catch (error) { toast.error(error instanceof Error ? error.message : t("Document unavailable.", "Dokument nicht verfügbar.")); }
    finally { setDownloading(false); }
  };
  const submit = (event: FormEvent<HTMLFormElement>, action: "payments" | "credit" | "send") => {
    event.preventDefault(); const form = event.currentTarget; const data = new FormData(form);
    const payload = action === "payments" ? { amount: Number(data.get("amount")), reference: String(data.get("reference") ?? "").trim(), paidAt: new Date(String(data.get("paidAt"))).toISOString() }
      : action === "credit" ? { reason: String(data.get("reason") ?? "").trim() } : { email: String(data.get("email") ?? "").trim() };
    mutation.mutate({ path: `/invoices/${id}/${action}`, payload }, { onSuccess: (result) => {
      form.reset();
      if (action === "credit" && typeof result === "object" && result !== null && "id" in result && typeof result.id === "number") router.push(`/billing/invoices/${result.id}`);
    } });
  };
  if (!Number.isInteger(id) || id <= 0) return <p role="alert">{t("Invalid invoice ID.", "Ungültige Rechnungs-ID.")}</p>;
  if (invoice && !invoice.isSharedBilling) return <div className="space-y-4"><p>{t("This is a legacy invoice. Open it in the legacy invoice view.", "Dies ist eine bisherige Rechnung. Öffnen Sie die bisherige Rechnungsansicht.")}</p><ActionLink href={`/invoices/${id}`}>{t("Open legacy invoice", "Bisherige Rechnung öffnen")}</ActionLink></div>;
  return <div className="space-y-6"><div className="billing-controls"><Heading title={invoice?.invoiceNumber ?? (draft ? t("Invoice draft", "Rechnungsentwurf") : t("Invoice", "Rechnung"))} description={t("Review the document and its status before taking action.", "Dokument und Status vor weiteren Schritten prüfen.")}
    actions={<ActionLink href="/billing/invoices">{t("All invoices", "Alle Rechnungen")}</ActionLink>} /></div>
    <QueryState loading={query.isLoading} error={query.error} />
    {invoice && <>
      <div className="billing-controls flex flex-wrap gap-2">
        {(draft || issued) && <Button variant="outline" disabled={downloading} onClick={printDocument}>{t("Print preview", "Druckvorschau")}</Button>}
        {issued && <><Button variant="outline" disabled={downloading} onClick={() => requestDocument("pdf")}>{t("Download PDF", "PDF herunterladen")}</Button><Button variant="outline" disabled={downloading} onClick={() => requestDocument("xml")}>{t("Download XML", "XML herunterladen")}</Button></>}
      </div>
      {draft && <DraftControls key={`${invoice.id}-${invoice.buyerReference ?? ""}`} invoice={invoice} />}
      <article className="billing-document relative space-y-8 border border-stone-200 bg-white p-5 sm:p-8">
        {draft && <div className="billing-watermark pointer-events-none absolute inset-0 flex items-center justify-center overflow-hidden text-5xl font-black text-stone-200/80" aria-label={t("Draft preview", "Entwurfsvorschau")}>{t("DRAFT", "ENTWURF")}</div>}
        <div className="relative space-y-8"><div className="flex flex-wrap justify-between gap-5"><div><h2 className="text-2xl font-bold">{invoice.invoiceNumber ?? (draft ? t("Draft preview", "Entwurfsvorschau") : `#${invoice.id}`)}</h2><p className="mt-2 text-sm">{t("Status", "Status")}: {billingLabel(invoice.status, locale)}</p>
          {invoice.correctionOfId && <p className="text-sm">{t("Correction of", "Korrektur zu")} #{invoice.correctionOfId}: {invoice.correctionReason}</p>}</div>
          <dl className="text-sm leading-6"><div>{t("Issued", "Ausgestellt")}: {invoice.issuedAt ?? "—"}</div><div>{t("Due", "Fällig")}: {invoice.dueDate ?? "—"}</div><div>{t("Buyer reference", "Käuferreferenz")}: {invoice.buyerReference || "—"}</div><div>{t("Payment terms", "Zahlungsziel")}: {invoice.paymentTermsDays} {t("days", "Tage")}</div></dl></div>
          {invoice.partyDetailsProvisional && <p className="text-sm text-stone-600">{t("Issuer and customer details are provisional and will be frozen when the invoice is issued.", "Rechnungssteller- und Kundendaten sind vorläufig und werden bei Ausstellung festgeschrieben.")}</p>}
          <div className="grid gap-6 border-t border-stone-200 pt-6 sm:grid-cols-2"><Address title={t("Issuer", "Rechnungssteller")} party={invoice.issuer} /><Address title={t("Customer", "Rechnungsempfänger")} party={invoice.buyer} /></div>
          <div className="overflow-x-auto"><table className={tableClass}><thead><tr>{[t("Description / service period", "Beschreibung / Leistungszeitraum"), t("Quantity", "Menge"), t("Unit price", "Einzelpreis"), t("VAT", "USt"), t("Net", "Netto")].map((s) => <th className={thClass} key={s}>{s}</th>)}</tr></thead>
            <tbody>{invoice.lines.map((line) => <tr key={line.id}><td className={tdClass}>{line.description}<div className="text-stone-600">{line.serviceFrom} – {line.serviceTo}</div></td><td className={tdClass}>{line.quantity} {line.unit}</td><td className={tdClass}>{money(line.unitPrice, invoice.currency, locale)}</td><td className={tdClass}>{new Intl.NumberFormat(locale, { style: "percent", maximumFractionDigits: 2 }).format(line.vatRate)}</td><td className={tdClass}>{money(line.netTotal, invoice.currency, locale)}</td></tr>)}</tbody></table></div>
          <div className="ml-auto max-w-xs space-y-2 text-sm">{[[t("Net", "Netto"), invoice.netTotal], [t("VAT", "Umsatzsteuer"), invoice.vatTotal], [t("Total", "Gesamt"), invoice.grossTotal], [t("Paid", "Bezahlt"), invoice.paidTotal], [t("Balance", "Offen"), invoice.balance]].map(([label, amount]) => <div key={label} className="flex justify-between gap-6"><span>{label}</span><strong>{money(Number(amount), invoice.currency, locale)}</strong></div>)}</div>
          {invoice.lines.some((l) => l.taxTreatment === "ReverseChargeEu") && <p className="text-sm">{t("Reverse charge: the recipient is liable for VAT.", "Steuerschuldnerschaft des Leistungsempfängers (Reverse Charge).")}</p>}
          {invoice.lines.some((l) => l.taxTreatment === "NonTaxableThirdCountry") && <p className="text-sm">{t("Service not taxable in Germany.", "Leistung in Deutschland nicht steuerbar.")}</p>}
        </div></article>
      {issued && <div className="billing-controls space-y-8">
        <section className="space-y-3 border-t border-stone-200 pt-5"><h2 className="text-lg font-bold">{t("Send document", "Dokument senden")}</h2><p className="text-sm text-stone-600">{t("Enter the billing recipient explicitly. Issuing an invoice does not send it; check the dispatch status below.", "Rechnungsempfänger ausdrücklich eingeben. Das Ausstellen versendet die Rechnung nicht; prüfen Sie den Versandstatus unten.")}</p>
          <form onSubmit={(e) => submit(e, "send")} className="flex flex-wrap items-end gap-3"><Field label={t("Billing email", "Rechnungs-E-Mail")}><Input name="email" type="email" required defaultValue={invoice.buyer?.email ?? ""} /></Field><Button type="submit" disabled={mutation.isPending}>{t("Send invoice", "Rechnung senden")}</Button></form>
          <QueryState loading={dispatches.isLoading} error={dispatches.error} empty={dispatches.data?.length === 0 ? t("No dispatches yet.", "Noch kein Versand.") : undefined} />
          {dispatches.data?.map((d) => <div key={d.id} className="border-t border-stone-200 pt-3 text-sm">
            <p className="font-semibold">{d.recipient}</p>
            <p>{t("Dispatch status", "Versandstatus")}: {d.status === "Sent" ? t("Accepted by provider", "Vom Anbieter angenommen") : d.status === "Pending" ? t("Pending", "Ausstehend") : d.status === "Processing" ? t("Processing", "In Bearbeitung") : d.status === "Failed" ? t("Failed", "Fehlgeschlagen") : d.status}</p>
            <p>{t("Attempts", "Versuche")}: {d.attemptCount}{d.sentAt && <> · {t("Provider accepted at", "Vom Anbieter angenommen am")}: {new Date(d.sentAt).toLocaleString(locale)}</>}</p>
            {d.lastError && <p role="alert" className="text-rose-700">{t("Last error", "Letzter Fehler")}: {d.lastError}</p>}
          </div>)}</section>
        {["Sent", "Overdue"].includes(invoice.status) && !invoice.correctionOfId && <section className="space-y-3 border-t border-stone-200 pt-5"><h2 className="text-lg font-bold">{t("Record payment", "Zahlung erfassen")}</h2>
          <form onSubmit={(e) => submit(e, "payments")} className="flex flex-wrap items-end gap-3"><Field label={t("Amount", "Betrag")}><Input name="amount" type="number" min="0.01" step="0.01" required /></Field><Field label={t("Reference", "Referenz")}><Input name="reference" required /></Field><Field label={t("Payment date", "Zahlungsdatum")}><Input name="paidAt" type="date" required /></Field><Button type="submit" disabled={mutation.isPending}>{t("Record payment", "Zahlung erfassen")}</Button></form></section>
        }
        {!invoice.correctionOfId && <section className="space-y-3 border-t border-stone-200 pt-5"><h2 className="text-lg font-bold">{t("Create credit correction", "Gutschriftkorrektur erstellen")}</h2><form onSubmit={(e) => submit(e, "credit")} className="flex flex-wrap items-end gap-3"><Field label={t("Correction reason", "Korrekturgrund")}><Input name="reason" required /></Field><Button type="submit" variant="outline" disabled={mutation.isPending}>{t("Create correction", "Korrektur erstellen")}</Button></form></section>}
      </div>}
    </>}
    <style jsx global>{`@media print { body * { visibility: hidden !important; } .billing-document, .billing-document * { visibility: visible !important; } .billing-document { position: absolute; inset: 0; border: 0; padding: 0; } .billing-controls { display: none !important; } .billing-watermark { color: #ddd !important; } }`}</style>
  </div>;
}
