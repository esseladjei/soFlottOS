import assert from "node:assert/strict";
import test from "node:test";
import { proxyResponseParts } from "./proxy-response.ts";

test("proxy preserves binary bytes and safe document headers", async () => {
  const bytes = new Uint8Array([0x25, 0x50, 0x44, 0x46, 0, 0x80, 0xff]);
  const upstream = new Response(bytes, { headers: { "content-type": "application/pdf", "content-disposition": 'attachment; filename="invoice.pdf"', "set-cookie": "unsafe=1" } });
  const result = proxyResponseParts(upstream, "GET");
  assert.deepEqual(new Uint8Array(await new Response(result.body).arrayBuffer()), bytes);
  assert.equal(result.headers.get("content-disposition"), 'attachment; filename="invoice.pdf"');
  assert.equal(result.headers.get("set-cookie"), null);
});

test("proxy preserves problem responses and empty response semantics", async () => {
  const upstream = new Response('{"detail":"unavailable"}', { status: 422, headers: { "content-type": "application/problem+json" } });
  const result = proxyResponseParts(upstream, "GET");
  assert.equal(result.status, 422);
  assert.equal(await new Response(result.body).text(), '{"detail":"unavailable"}');
  assert.equal(proxyResponseParts(new Response(null, { status: 204 }), "GET").body, null);
  assert.equal(proxyResponseParts(new Response("body"), "HEAD").body, null);
});
