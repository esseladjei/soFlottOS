// Typed client-side calls for Client endpoints through the Next.js proxy.
import { ApiError, apiFetch } from "@/lib/api/client";
import type { ClientInvoice, ClientInvoiceDetail, CreateOrderRequest, Invoice, InvoiceDetail, Order, OrderQuote, QuoteOrderRequest, SharedBillingInvoice } from "@/types/api";

export function getClientOrders() {
  return apiFetch<Order[]>("/api/proxy/orders/mine");
}

export function getClientOrder(id: number) {
  return apiFetch<Order>(`/api/proxy/orders/${id}`);
}

export function quoteOrder(payload: QuoteOrderRequest) {
  return apiFetch<OrderQuote>("/api/proxy/orders/quote", { method: "POST", body: JSON.stringify(payload) });
}

export function createOrder(payload: CreateOrderRequest) {
  return apiFetch<Order>("/api/proxy/orders", { method: "POST", body: JSON.stringify(payload) });
}

export function cancelOrder(id: number) {
  return apiFetch<Order>(`/api/proxy/orders/${id}/cancel`, { method: "PUT" });
}

export function getClientInvoices(): Promise<ClientInvoice[]> {
  return Promise.all([
    apiFetch<Invoice[]>("/api/proxy/invoices/mine"),
    apiFetch<SharedBillingInvoice[]>("/api/proxy/billing/invoices/mine"),
  ]).then(([legacy, shared]) => [...legacy, ...shared].sort((a, b) =>
    (b.issuedAt ?? "").localeCompare(a.issuedAt ?? "") || b.id - a.id));
}

export async function getInvoice(id: number): Promise<ClientInvoiceDetail> {
  try {
    return await apiFetch<InvoiceDetail>(`/api/proxy/invoices/${id}`);
  } catch (error) {
    if (!(error instanceof ApiError) || error.status !== 404) throw error;
  }
  const invoice = await apiFetch<SharedBillingInvoice>(`/api/proxy/billing/invoices/${id}`);
  if (!invoice.isSharedBilling) throw new ApiError("Invoice not found.", 404);
  return invoice;
}

export function getOrderInvoice(orderId: number) {
  return apiFetch<SharedBillingInvoice | null>(`/api/proxy/billing/invoices/order/${orderId}`);
}
