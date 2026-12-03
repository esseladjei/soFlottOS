import assert from "node:assert/strict";
import test from "node:test";
import { download, printPdf } from "./documents.ts";

globalThis.window = undefined;
globalThis.document = undefined;

test("downloads preserve document bytes and defer URL revocation", async (t) => {
  const bytes = new Uint8Array([0x25, 0x50, 0x80, 0xff]);
  let blob; let clicked = false; let timer; let revoked;
  const link = { click() { clicked = true; } };
  t.mock.method(globalThis, "fetch", async (url) => {
    assert.equal(url, "/api/proxy/billing/invoices/4/documents/pdf");
    return new Response(bytes);
  });
  t.mock.method(URL, "createObjectURL", (value) => { blob = value; return "blob:test"; });
  t.mock.method(URL, "revokeObjectURL", (value) => { revoked = value; });
  t.mock.property(globalThis, "document", { createElement: () => link });
  t.mock.property(globalThis, "window", { setTimeout: (callback, delay) => { timer = { callback, delay }; } });
  await download(4, "pdf");
  assert.deepEqual(new Uint8Array(await blob.arrayBuffer()), bytes);
  assert.equal(link.download, "invoice-4.pdf"); assert.equal(clicked, true);
  assert.equal(revoked, undefined); assert.equal(timer.delay, 60_000);
  timer.callback(); assert.equal(revoked, "blob:test");
});

test("print keeps the archived PDF open and reports blocked automatic printing", async (t) => {
  let manual = false; let closed = false;
  const tab = { location: { href: "" }, focus() {}, print() { throw new Error("blocked"); }, close() { closed = true; } };
  t.mock.property(globalThis, "window", { open: () => tab, setTimeout() {} });
  t.mock.method(globalThis, "fetch", async () => new Response(new Uint8Array([37, 80, 255])));
  t.mock.method(URL, "createObjectURL", () => "blob:invoice");
  await printPdf(7, () => { manual = true; });
  assert.equal(tab.location.href, "blob:invoice");
  tab.onload();
  assert.equal(manual, true); assert.equal(closed, false);
});

test("document errors close the pre-opened print tab", async (t) => {
  let closed = false;
  const tab = { close() { closed = true; } };
  t.mock.property(globalThis, "window", { open: () => tab });
  t.mock.method(globalThis, "fetch", async () => new Response(JSON.stringify({ detail: "Not issued" }), { status: 409 }));
  await assert.rejects(printPdf(8, () => {}), /Not issued/);
  assert.equal(closed, true);
});
