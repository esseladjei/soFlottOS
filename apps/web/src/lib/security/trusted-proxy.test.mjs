import assert from "node:assert/strict";
import test from "node:test";
import { originAllowed, readLimitedText, trustedProxyHeaders, validTurnstileToken } from "./trusted-proxy.ts";

test("visitor IP forwarding requires the origin credential and a single valid IP", () => {
  const previous = process.env.TURNSTILE_PROXY_SECRET;
  process.env.TURNSTILE_PROXY_SECRET = "test-only-origin-credential";
  try {
    const request = (key, ip) => new Request("https://soflott.de/api/enquiries", {
      headers: { "x-soflott-proxy-key": key, "cf-connecting-ip": ip, "x-forwarded-for": "spoofed" },
    });
    assert.deepEqual(trustedProxyHeaders(request("wrong", "203.0.113.5")), {});
    assert.deepEqual(trustedProxyHeaders(request("test-only-origin-credential", "203.0.113.5,198.51.100.1")), {});
    assert.deepEqual(trustedProxyHeaders(request("test-only-origin-credential", "203.0.113.5")), {
      "X-Soflott-Proxy-Key": "test-only-origin-credential", "X-Soflott-Client-IP": "203.0.113.5",
    });
    delete process.env.TURNSTILE_PROXY_SECRET;
    assert.deepEqual(trustedProxyHeaders(request("test-only-origin-credential", "203.0.113.5")), {});
  } finally {
    if (previous === undefined) delete process.env.TURNSTILE_PROXY_SECRET;
    else process.env.TURNSTILE_PROXY_SECRET = previous;
  }
});

test("missing, non-string and oversized tokens are rejected without weakening the production boundary", () => {
  for (const value of [null, {}, { turnstileToken: null }, { turnstileToken: 1 }, { turnstileToken: "" },
    { turnstileToken: " " }, { turnstileToken: "x".repeat(2049) }]) assert.equal(validTurnstileToken(value), false);
  assert.equal(validTurnstileToken({ turnstileToken: "x".repeat(2048) }), true);
});

test("public origins come from configuration, not the internal proxied request URL", () => {
  const previous = process.env.NEXT_PUBLIC_SITE_URL;
  const request = new Request("http://app.internal:3000/api/enquiries");
  try {
    process.env.NEXT_PUBLIC_SITE_URL = "https://soflott.de";
    assert.equal(originAllowed(request, "https://soflott.de"), true);
    assert.equal(originAllowed(request, "http://app.internal:3000"), false);
    assert.equal(originAllowed(request, "https://evil.example"), false);
    assert.equal(originAllowed(request, null), true);
    delete process.env.NEXT_PUBLIC_SITE_URL;
    assert.equal(originAllowed(request, "http://app.internal:3000"), true);
  } finally {
    if (previous === undefined) delete process.env.NEXT_PUBLIC_SITE_URL;
    else process.env.NEXT_PUBLIC_SITE_URL = previous;
  }
});

test("bodies are read incrementally and cancelled once the byte limit is exceeded", async () => {
  let pulls = 0;
  const stream = new ReadableStream({
    pull(controller) { pulls++; controller.enqueue(new Uint8Array(10)); },
  });
  const request = new Request("https://soflott.de/api/enquiries", { method: "POST", body: stream, duplex: "half" });
  assert.equal(await readLimitedText(request, 25), null);
  assert.ok(pulls < 10);
  const small = new Request("https://soflott.de/api/enquiries", { method: "POST", body: "héllo" });
  assert.equal(await readLimitedText(small, 100), "héllo");
});
