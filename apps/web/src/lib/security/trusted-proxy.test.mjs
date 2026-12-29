import assert from "node:assert/strict";
import test from "node:test";
import { originAllowed, readLimitedText, trustedProxyHeaders as webHeaders, validTurnstileToken } from "./trusted-proxy.ts";
import { trustedProxyHeaders as digitalHeaders } from "../../../../digital/src/lib/security/trusted-proxy.ts";
import { originAllowed as digitalOriginAllowed } from "../../../../digital/src/lib/security/trusted-proxy.ts";
import { trustedProxyHeaders as adminHeaders } from "../../../../admin/src/lib/security/trusted-proxy.ts";

test("all adapters require distinct credentials and a valid edge visitor IP", () => {
  const previous = process.env.TURNSTILE_PROXY_SECRET;
  const previousAdapter = process.env.TURNSTILE_ADAPTER_SECRET;
  const edge = "edge-credential-".repeat(3);
  const adapter = "adapter-credential-".repeat(3);
  process.env.TURNSTILE_PROXY_SECRET = edge;
  process.env.TURNSTILE_ADAPTER_SECRET = adapter;
  try {
    const request = (key, ip) => new Request("https://soflott.de/api/enquiries", {
      headers: { "x-soflott-proxy-key": key, "cf-connecting-ip": ip, "x-soflott-adapter-key": "spoofed", "x-forwarded-for": "spoofed" },
    });
    for (const trustedProxyHeaders of [webHeaders, digitalHeaders, adminHeaders]) {
      assert.deepEqual(trustedProxyHeaders(request("wrong", "203.0.113.5")), {});
      assert.deepEqual(trustedProxyHeaders(request("", "203.0.113.5")), {});
      assert.deepEqual(trustedProxyHeaders(request(edge, "")), {});
      assert.deepEqual(trustedProxyHeaders(request(edge, "203.0.113.5,198.51.100.1")), {});
      assert.deepEqual(trustedProxyHeaders(request(edge, "203.0.113.5")), {
        "X-Soflott-Adapter-Key": adapter, "X-Soflott-Client-IP": "203.0.113.5",
      });
      delete process.env.TURNSTILE_ADAPTER_SECRET;
      assert.deepEqual(trustedProxyHeaders(request(edge, "203.0.113.5")), {});
      process.env.TURNSTILE_ADAPTER_SECRET = edge;
      assert.deepEqual(trustedProxyHeaders(request(edge, "203.0.113.5")), {});
      process.env.TURNSTILE_ADAPTER_SECRET = adapter;
      delete process.env.TURNSTILE_PROXY_SECRET;
      assert.deepEqual(trustedProxyHeaders(request(edge, "203.0.113.5")), {});
      process.env.TURNSTILE_PROXY_SECRET = edge;
    }
  } finally {
    if (previous === undefined) delete process.env.TURNSTILE_PROXY_SECRET;
    else process.env.TURNSTILE_PROXY_SECRET = previous;
    if (previousAdapter === undefined) delete process.env.TURNSTILE_ADAPTER_SECRET;
    else process.env.TURNSTILE_ADAPTER_SECRET = previousAdapter;
  }
});

test("missing, non-string and oversized tokens are rejected without weakening the production boundary", () => {
  for (const value of [null, {}, { turnstileToken: null }, { turnstileToken: 1 }, { turnstileToken: "" },
    { turnstileToken: " " }, { turnstileToken: "x".repeat(2049) }]) assert.equal(validTurnstileToken(value), false);
  assert.equal(validTurnstileToken({ turnstileToken: "x".repeat(2048) }), true);
});

test("public origins come from configuration, not the internal proxied request URL", () => {
  const previous = process.env.NEXT_PUBLIC_SITE_URL;
  const previousAllowed = process.env.SOFLOTT_ALLOWED_ORIGINS;
  const previousEnvironment = process.env.NODE_ENV;
  const request = new Request("http://app.internal:3000/api/enquiries");
  try {
    process.env.NODE_ENV = "development";
    delete process.env.SOFLOTT_ALLOWED_ORIGINS;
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
    if (previousAllowed === undefined) delete process.env.SOFLOTT_ALLOWED_ORIGINS;
    else process.env.SOFLOTT_ALLOWED_ORIGINS = previousAllowed;
    if (previousEnvironment === undefined) delete process.env.NODE_ENV;
    else process.env.NODE_ENV = previousEnvironment;
  }
});

test("both sites diagnose invalid and rejected origins without logging request data", () => {
  const previousSite = process.env.NEXT_PUBLIC_SITE_URL;
  const previousAllowed = process.env.SOFLOTT_ALLOWED_ORIGINS;
  const warn = console.warn;
  const error = console.error;
  const warnings = [];
  const errors = [];
  console.warn = (...args) => warnings.push(args);
  console.error = (...args) => errors.push(args);
  try {
    process.env.NEXT_PUBLIC_SITE_URL = "https://soflott.de";
    process.env.SOFLOTT_ALLOWED_ORIGINS = "https://www.soflott.de,not-a-url";
    const request = new Request("http://app.internal:3000/api/enquiries");
    for (const check of [originAllowed, digitalOriginAllowed]) {
      assert.equal(check(request, "https://www.soflott.de"), true);
      assert.equal(check(request, "https://soflott.de"), true);
      assert.equal(check(request, "https://evil.example/?private=secret"), false);
    }
    assert.ok(errors.some((entry) => entry[1]?.setting === "SOFLOTT_ALLOWED_ORIGINS"));
    assert.ok(warnings.some((entry) => entry[1]?.receivedOrigin === "https://evil.example"));
    assert.equal(JSON.stringify(warnings).includes("private=secret"), false);
    assert.equal(JSON.stringify(errors).includes("not-a-url"), false);
  } finally {
    console.warn = warn;
    console.error = error;
    if (previousSite === undefined) delete process.env.NEXT_PUBLIC_SITE_URL;
    else process.env.NEXT_PUBLIC_SITE_URL = previousSite;
    if (previousAllowed === undefined) delete process.env.SOFLOTT_ALLOWED_ORIGINS;
    else process.env.SOFLOTT_ALLOWED_ORIGINS = previousAllowed;
  }
});

test("both sites fail closed on missing or invalid production origins and allow local fallback", () => {
  const previousSite = process.env.NEXT_PUBLIC_SITE_URL;
  const previousAllowed = process.env.SOFLOTT_ALLOWED_ORIGINS;
  const previousEnvironment = process.env.NODE_ENV;
  const warn = console.warn;
  const error = console.error;
  const warnings = [];
  console.warn = (...args) => warnings.push(args);
  console.error = () => {};
  try {
    delete process.env.NEXT_PUBLIC_SITE_URL;
    delete process.env.SOFLOTT_ALLOWED_ORIGINS;
    process.env.NODE_ENV = "production";
    const request = new Request("http://app.internal:3000/api/enquiries");
    for (const check of [originAllowed, digitalOriginAllowed]) {
      delete process.env.NEXT_PUBLIC_SITE_URL;
      delete process.env.SOFLOTT_ALLOWED_ORIGINS;
      assert.equal(check(request, "http://app.internal:3000"), false);
      assert.equal(check(request, "https://soflott.de"), false);
      assert.equal(check(request, null), true);
      process.env.NEXT_PUBLIC_SITE_URL = "not-a-url";
      process.env.SOFLOTT_ALLOWED_ORIGINS = "ftp://invalid.example";
      assert.equal(check(request, "http://app.internal:3000"), false);
      process.env.SOFLOTT_ALLOWED_ORIGINS = "ftp://invalid.example,https://soflott.de";
      assert.equal(check(request, "https://soflott.de"), true);
      assert.equal(check(request, "http://app.internal:3000"), false);
      delete process.env.NEXT_PUBLIC_SITE_URL;
      delete process.env.SOFLOTT_ALLOWED_ORIGINS;
      process.env.NODE_ENV = "development";
      assert.equal(check(request, "http://app.internal:3000"), true);
      assert.equal(check(request, "https://soflott.de"), false);
      process.env.NODE_ENV = "production";
    }
    assert.equal(warnings.filter((entry) => entry[0].includes("configuration is missing or invalid")).length, 6);
  } finally {
    console.warn = warn;
    console.error = error;
    if (previousSite === undefined) delete process.env.NEXT_PUBLIC_SITE_URL;
    else process.env.NEXT_PUBLIC_SITE_URL = previousSite;
    if (previousAllowed === undefined) delete process.env.SOFLOTT_ALLOWED_ORIGINS;
    else process.env.SOFLOTT_ALLOWED_ORIGINS = previousAllowed;
    if (previousEnvironment === undefined) delete process.env.NODE_ENV;
    else process.env.NODE_ENV = previousEnvironment;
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
