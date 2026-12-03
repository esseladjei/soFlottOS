import { apiFetch } from "@/lib/api/client";
import type { PricingUnit, ServiceType, TaxTreatment } from "@/types/api";

export type WorkKind = "Delivery" | "Route" | "Assignment" | "Timesheet" | "Milestone" | "Recurring" | "Manual";
export interface Work {
  id: number; clientId: number; clientCompanyName: string; serviceType: ServiceType; kind: WorkKind;
  reference: string; description: string; serviceFrom: string; serviceTo: string; quantity: number;
  unit: PricingUnit; unitPrice: number; netTotal: number; vatRate: number; taxTreatment: TaxTreatment;
  pricingSnapshot?: { priceLines?: { description: string; quantity: number; unit: PricingUnit; unitPrice: number; netTotal: number }[] };
  status: string; invoiceId?: number | null; evidence?: string | null; taxEvidence?: string | null; selfBilling: boolean;
}
export interface Party {
  companyName: string; street: string; city: string; postalCode: string; countryCode: string;
  taxNumber?: string | null; vatId?: string | null; taxIdNumber?: string | null; email?: string | null;
  phone?: string | null; iban?: string | null; bic?: string | null; bankName?: string | null;
  registrationCourt?: string | null; registrationNumber?: string | null; managingDirector?: string | null;
}
export interface Settings { version: number; issuer: Party }
export interface Invoice {
  id: number; isSharedBilling: boolean; partyDetailsProvisional?: boolean; invoiceNumber: string | null; clientId: number; clientCompanyName: string; serviceType?: ServiceType;
  currency: string; status: string; issuedAt?: string | null; dueDate?: string | null; netTotal: number;
  vatTotal: number; grossTotal: number; paidTotal: number; balance: number; buyerReference?: string | null;
  paymentTermsDays: number; correctionOfId?: number | null; correctionReason?: string | null;
  issuer: Party | null; buyer: Party | null;
  lines: { id: number; description: string; quantity: number; unit: PricingUnit; unitPrice: number; netTotal: number;
    vatRate: number; taxTreatment: TaxTreatment; serviceFrom: string; serviceTo: string; workId: number }[];
}
export interface Dispatch { id: number; recipient: string; status: string; attemptCount: number; sentAt: string | null; lastError: string | null }

const base = "/api/proxy/billing";
export const get = <T>(path: string) => apiFetch<T>(`${base}${path}`);
export const send = <T>(path: string, method: "POST" | "PUT", payload?: unknown) =>
  apiFetch<T>(`${base}${path}`, { method, ...(payload === undefined ? {} : { body: JSON.stringify(payload) }) });
export { download, printPdf } from "./documents";
