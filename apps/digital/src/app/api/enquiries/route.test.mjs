import assert from "node:assert/strict";
import { register } from "node:module";
import { after, test } from "node:test";
import { ENQUIRY_BACKEND_TIMEOUT_MS } from "../../../features/marketing/lib/enquiry-limits.ts";

const forwarded = [];
const previousApiUrl = process.env.SOFLOTT_API_BASE_URL;
const previousAllowedOrigins = process.env.SOFLOTT_ALLOWED_ORIGINS;
process.env.SOFLOTT_API_BASE_URL = "https://api.example.test";
process.env.SOFLOTT_ALLOWED_ORIGINS = "https://soflott.de";
const originalFetch = globalThis.fetch;
globalThis.fetch = async (input, init) => {
  forwarded.push([input, init]);
  return new Response('{"accepted":true}', {
    status: 201,
    headers: { "content-type": "application/json", "retry-after": "9" },
  });
};
const sourceRoot = new URL("../../../", import.meta.url).href;
const loader = `
  const sourceRoot = ${JSON.stringify(sourceRoot)};
  export async function resolve(specifier, context, nextResolve) {
    if (specifier === "server-only") return { url: "data:text/javascript,", shortCircuit: true };
    if (specifier === "@/i18n/server") return {
      url: "data:text/javascript,${encodeURIComponent('export async function getRequestLocale() { return \"en\"; }')}",
      shortCircuit: true,
    };
    if (specifier.startsWith("@/")) {
      return nextResolve(new URL(\`\${specifier.slice(2)}.ts\`, sourceRoot).href, context);
    }
    if (specifier === "next/server") return nextResolve("next/server.js", context);
    if (specifier === "next/headers") return nextResolve("next/headers.js", context);
    return nextResolve(specifier, context);
  }
`;
register(`data:text/javascript,${encodeURIComponent(loader)}`, import.meta.url);

const { POST } = await import("./route.ts");
after(() => {
  globalThis.fetch = originalFetch;
  if (previousApiUrl === undefined) delete process.env.SOFLOTT_API_BASE_URL;
  else process.env.SOFLOTT_API_BASE_URL = previousApiUrl;
  if (previousAllowedOrigins === undefined) delete process.env.SOFLOTT_ALLOWED_ORIGINS;
  else process.env.SOFLOTT_ALLOWED_ORIGINS = previousAllowedOrigins;
});

test("valid digital proposal is forwarded to the public API within the enquiry budget", async () => {
  const payload = {
    kind: "digital-proposal",
    topic: "digital",
    expressType: "direct",
    values: { name: "Example", email: "hello@example.com", message: "Project details" },
    consent: true,
    turnstileToken: "verified-token",
    submissionId: "123e4567-e89b-42d3-a456-426614174000",
  };
  const originalTimeout = AbortSignal.timeout;
  let timeoutMs;
  AbortSignal.timeout = (milliseconds) => {
    timeoutMs = milliseconds;
    return new AbortController().signal;
  };
  try {
    const response = await POST(new Request("https://soflott.de/api/enquiries", {
      method: "POST",
      headers: { "content-type": "application/json", origin: "https://soflott.de" },
      body: JSON.stringify(payload),
    }));
    assert.equal(response.status, 201);
    assert.equal(await response.text(), '{"accepted":true}');
    assert.equal(response.headers.get("retry-after"), "9");
    assert.equal(response.headers.get("cache-control"), "no-store");
    const [url, options] = forwarded.pop();
    assert.equal(new URL(url).href, "https://api.example.test/api/enquiries");
    assert.equal(options.method, "POST");
    assert.deepEqual(JSON.parse(options.body), { ...payload, division: "digital" });
    assert.ok(options.signal instanceof AbortSignal);
    assert.equal(options.signal.aborted, false);
    assert.equal(new Headers(options.headers).get("x-app-locale"), "en");
    assert.equal(timeoutMs, ENQUIRY_BACKEND_TIMEOUT_MS);
  } finally {
    AbortSignal.timeout = originalTimeout;
  }
});

test("oversized request is rejected before it reaches the adapter", async () => {
  const response = await POST(new Request("https://soflott.de/api/enquiries", {
    method: "POST",
    body: "x".repeat(65_537),
  }));
  assert.equal(response.status, 413);
  assert.equal(forwarded.length, 0);
});
