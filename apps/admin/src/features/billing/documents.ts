const base = "/api/proxy/billing";

async function documentBlob(id: number, format: "pdf" | "xml") {
  const response = await fetch(`${base}/invoices/${id}/documents/${format}`, { cache: "no-store" });
  if (!response.ok) {
    const text = await response.text();
    let detail = text;
    try { const problem: unknown = JSON.parse(text); if (typeof problem === "object" && problem !== null && "detail" in problem && typeof problem.detail === "string") detail = problem.detail; } catch { /* Response is plain text. */ }
    throw new Error(detail || `Document request failed (${response.status})`);
  }
  return response.blob();
}
export async function download(id: number, format: "pdf" | "xml") {
  const url = URL.createObjectURL(await documentBlob(id, format));
  const link = document.createElement("a");
  link.href = url; link.download = `invoice-${id}.${format}`; link.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
}
export async function printPdf(id: number, onManualPrint: () => void) {
  const tab = window.open("", "_blank");
  if (!tab) throw new Error("The PDF window was blocked. Allow pop-ups and try again.");
  try {
    const url = URL.createObjectURL(await documentBlob(id, "pdf"));
    tab.onload = () => {
      try {
        if (tab.location.href === url) { tab.focus(); tab.print(); }
      } catch { onManualPrint(); }
    };
    tab.location.href = url;
    window.setTimeout(() => URL.revokeObjectURL(url), 3_600_000);
  } catch (error) {
    tab.close();
    throw error;
  }
}
