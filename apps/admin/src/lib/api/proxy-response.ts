/** Preserve bytes and forward only response headers intended for the browser. */
export function proxyResponseParts(response: Response, method: string) {
  const headers = new Headers({ "cache-control": "no-store" });
  headers.set("content-type", response.headers.get("content-type") ?? "application/json; charset=utf-8");
  const disposition = response.headers.get("content-disposition");
  if (disposition && /^(attachment|inline)(?:\s*;|$)/i.test(disposition) && !/[\r\n]/.test(disposition)) {
    headers.set("content-disposition", disposition);
  }
  const body = method === "HEAD" || [204, 205, 304].includes(response.status) ? null : response.body;
  return { body, headers, status: response.status };
}
