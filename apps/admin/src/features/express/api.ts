import { apiFetch } from "@/lib/api/client";
import type { AddExpressRateRequest, ExpressContract, ExpressContractCalculation, ExpressContractService, PricingQuantities, PricingResult, SaveExpressContractRequest } from "@/types/api";

const base = "/api/proxy/admin/express/contracts";
const send = (method: "POST" | "PUT", payload: unknown): RequestInit => ({ method, body: JSON.stringify(payload) });
export const getContracts = (serviceType: ExpressContractService) =>
  apiFetch<ExpressContract[]>(`${base}?serviceType=${serviceType}`);
export const saveContract = (id: number | undefined, payload: SaveExpressContractRequest) =>
  apiFetch<ExpressContract>(id ? `${base}/${id}` : base, send(id ? "PUT" : "POST", payload));
export const reviewRate = (id: number, pricing: AddExpressRateRequest, quantities: PricingQuantities) =>
  apiFetch<PricingResult>(`${base}/${id}/rates/review`, send("POST", { pricing, quantities }));
export const calculateContract = (id: number, serviceDate: string, quantities: PricingQuantities) =>
  apiFetch<ExpressContractCalculation>(`${base}/${id}/calculate`, send("POST", { serviceDate, quantities }));
export const addRate = (id: number, payload: AddExpressRateRequest) =>
  apiFetch<ExpressContract>(`${base}/${id}/rates`, send("POST", payload));
export const addAmendment = (id: number, payload: { reference: string; description: string; effectiveDate: string; signedDate: string | null; physicalReference: string | null }) =>
  apiFetch<ExpressContract>(`${base}/${id}/amendments`, send("POST", payload));
export const closeRate = (id: number, rateId: number, effectiveTo: string) =>
  apiFetch<ExpressContract>(`${base}/${id}/rates/${rateId}/end`, send("PUT", { effectiveTo }));
