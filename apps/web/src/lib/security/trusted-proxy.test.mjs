import assert from "node:assert/strict";
import test from "node:test";
import { trustedProxyHeaders, validTurnstileToken } from "./trusted-proxy.ts";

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
