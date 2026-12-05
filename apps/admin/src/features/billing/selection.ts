export function canInvoiceSelection(items: { clientId: number; serviceType: string; taxTreatment: string; status: string; selfBilling: boolean }[]) {
  return items.length > 0 && items.every((item) =>
    item.clientId === items[0].clientId && item.serviceType === items[0].serviceType &&
    item.taxTreatment === items[0].taxTreatment && item.status === "Approved" && !item.selfBilling);
}
