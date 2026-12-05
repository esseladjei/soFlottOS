"use client";

import { useQuery } from "@tanstack/react-query";
import type { FormEvent } from "react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { get, type Party, type Settings } from "./api";
import { Field, Heading, QueryState, useBillingMutation, useBillingText } from "./shared";

export function BillingSettings() {
  const t = useBillingText();
  const query = useQuery({ queryKey: ["billing", "settings"], queryFn: () => get<Settings>("/settings") });
  const mutation = useBillingMutation();
  const fields: { name: keyof Party; label: string; required?: boolean; type?: string }[] = [
    { name: "companyName", label: t("Company name", "Unternehmen"), required: true },
    { name: "street", label: t("Street", "Straße"), required: true },
    { name: "postalCode", label: t("Postal code", "Postleitzahl"), required: true },
    { name: "city", label: t("City", "Ort"), required: true },
    { name: "countryCode", label: t("Country code", "Ländercode"), required: true },
    { name: "taxNumber", label: t("Tax number", "Steuernummer") },
    { name: "vatId", label: t("VAT ID", "USt-IdNr.") },
    { name: "email", label: t("Email", "E-Mail"), type: "email", required: true },
    { name: "phone", label: t("Phone", "Telefon"), required: true },
    { name: "iban", label: "IBAN", required: true }, { name: "bic", label: "BIC" },
    { name: "bankName", label: t("Bank", "Bank") },
    { name: "registrationCourt", label: t("Registration court", "Registergericht"), required: true },
    { name: "registrationNumber", label: t("Registration number", "Registernummer"), required: true },
    { name: "managingDirector", label: t("Managing director", "Geschäftsführung"), required: true },
  ];
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault(); const data = new FormData(event.currentTarget);
    const issuer: Record<string, string | null> = {};
    for (const field of fields) {
      const value = String(data.get(field.name) ?? "").trim();
      issuer[field.name] = value || null;
    }
    mutation.mutate({ path: "/settings", method: "PUT", payload: { version: query.data?.version, issuer } });
  };
  return <div className="space-y-6"><Heading title={t("Billing settings", "Abrechnungseinstellungen")} description={t("Maintain the issuer details used for new invoice documents.", "Rechnungsstellerdaten für neue Rechnungsdokumente pflegen.")} />
    <QueryState loading={query.isLoading} error={query.error} />
    {query.data && <form onSubmit={submit} className="max-w-4xl space-y-5"><p className="text-sm text-stone-600">{t("Issued invoices retain their own issuer snapshot. For the UG, contact details, IBAN, registration court and number, and managing director are required before issuance. Enter a tax number or VAT ID.", "Ausgestellte Rechnungen behalten ihren gespeicherten Rechnungsstellerstand. Für die UG sind Kontaktdaten, IBAN, Registergericht und -nummer sowie Geschäftsführung vor Ausstellung erforderlich. Steuernummer oder USt-IdNr. angeben.")}</p>
      <div className="grid gap-4 sm:grid-cols-2">{fields.map((field) => <Field key={field.name} label={field.label}><Input name={field.name} type={field.type ?? "text"} required={field.required} defaultValue={String(query.data?.issuer[field.name] ?? "")} /></Field>)}</div>
      <Button type="submit" disabled={mutation.isPending}>{t("Save settings", "Einstellungen speichern")}</Button></form>}
  </div>;
}
