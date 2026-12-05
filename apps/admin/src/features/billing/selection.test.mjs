import assert from "node:assert/strict";
import test from "node:test";
import { canInvoiceSelection } from "./selection.ts";

test("only approved work for one payer and service can be invoiced", () => {
  const work = { clientId: 1, serviceType: "ContractedRoute", taxTreatment: "StandardGermanVat", status: "Approved", selfBilling: false };
  assert.equal(canInvoiceSelection([]), false);
  assert.equal(canInvoiceSelection([work, { ...work }]), true);
  assert.equal(canInvoiceSelection([work, { ...work, clientId: 2 }]), false);
  assert.equal(canInvoiceSelection([work, { ...work, serviceType: "Subcontracting" }]), false);
  assert.equal(canInvoiceSelection([work, { ...work, taxTreatment: "ReverseChargeEu" }]), false);
  assert.equal(canInvoiceSelection([work, { ...work, status: "Held" }]), false);
  assert.equal(canInvoiceSelection([work, { ...work, selfBilling: true }]), false);
});
