"use client";

import { useState } from "react";
import Link from "next/link";
import { PageHeader } from "@/components/layout/states";
import { Select } from "@/components/ui/select";
import { BookingForm } from "@/features/client/components/booking-form";
import { useClients } from "@/features/admin/hooks";
import { useAppContent, useLocale } from "@/i18n/locale-provider";

export default function AdminNewOrderPage() {
  const clients = useClients();
  const [clientId, setClientId] = useState<number>();
  const content = useAppContent();
  const locale = useLocale();
  const t = content.admin.newOrder;
  return (
    <div className="space-y-8">
      <PageHeader title={t.title} description={t.description} />
      <Link href="/billing/work" className="inline-block text-sm font-semibold text-orange-700 underline focus-visible:outline-2 focus-visible:outline-orange-500">{locale === "de" ? "Abgeschlossene Lieferungen abrechnen" : "Bill completed deliveries"}</Link>
      <div className="max-w-xl space-y-2">
        <label htmlFor="clientId" className="text-sm font-bold">{t.selectClient}</label>
        <Select id="clientId" value={clientId ?? ""} onChange={(event) => setClientId(Number(event.target.value) || undefined)}>
          <option value="">{clients.isLoading ? content.common.loading : t.selectClient}</option>
          {clients.data?.map((client) => <option key={client.id} value={client.id}>{client.companyName}</option>)}
        </Select>
        {clients.isError ? <p role="alert" className="text-sm text-rose-600">{clients.error.message || content.common.requestFailed}</p> : null}
      </div>
      {clientId ? <BookingForm clientId={clientId} /> : null}
    </div>
  );
}
