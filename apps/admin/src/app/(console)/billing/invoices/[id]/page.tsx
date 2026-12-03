import { InvoiceDetail } from "@/features/billing/invoices";
export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <InvoiceDetail id={Number(id)} />;
}
