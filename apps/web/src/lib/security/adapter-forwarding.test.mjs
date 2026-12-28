import assert from "node:assert/strict";
import { registerHooks } from "node:module";
import test from "node:test";

const stub = (source) => `data:text/javascript,${encodeURIComponent(source)}`;
const stubs = {
  "server-only": "",
  "next/server": `export class NextResponse extends Response {
    cookies = { delete() {} };
    static json(body, init) { return new NextResponse(JSON.stringify(body), init); }
  }`,
  "@/lib/server-env": `export const serverEnv = { SOFLOTT_API_BASE_URL: "https://api.example" };`,
  "@/lib/auth/constants": `export const SESSION_COOKIE_NAME = "session";`,
  "@/lib/auth/session": `export const getSessionFromRequest = () => ({ token: "session" });`,
  "@/i18n/server": `export const getRequestLocale = async () => "en";`,
  "@/features/privacy/lib/schemas": `
    const schema = { safeParse: value => ({ success: true, data: value }) };
    export const consentEvidenceSchema = schema, privacyRequestSchema = schema, privacyReferenceSchema = schema;`,
};
registerHooks({
  resolve(specifier, context, nextResolve) {
    if (specifier in stubs) return { url: stub(stubs[specifier]), shortCircuit: true };
    const app = context.parentURL?.match(/\/apps\/(web|digital|admin)\//)?.[1];
    if (app && specifier.startsWith("@/")) {
      return nextResolve(new URL(`../../../../${app}/src/${specifier.slice(2)}.ts`, import.meta.url).href, context);
    }
    if (specifier === "./proxy-response") return nextResolve(`${specifier}.ts`, context);
    return nextResolve(specifier, context);
  },
});

test("portal and privacy adapters forward only authenticated visitor addresses", async () => {
  const edge = "edge-credential-".repeat(3);
  const adapter = "adapter-credential-".repeat(3);
  const oldEdge = process.env.TURNSTILE_PROXY_SECRET;
  const oldAdapter = process.env.TURNSTILE_ADAPTER_SECRET;
  const oldFetch = globalThis.fetch;
  process.env.TURNSTILE_PROXY_SECRET = edge;
  process.env.TURNSTILE_ADAPTER_SECRET = adapter;
  let forwarded;
  globalThis.fetch = async (url, init) => {
    forwarded = { url: String(url), headers: new Headers(init.headers) };
    return new Response("{}", { status: 200, headers: { "content-type": "application/json" } });
  };
  const request = (authenticated, method = "POST") => {
    const req = new Request("https://site.example/path", {
      method,
      headers: {
        "x-soflott-proxy-key": authenticated ? edge : "invalid",
        "cf-connecting-ip": "198.51.100.7",
        "x-soflott-client-ip": "203.0.113.99",
        "x-soflott-adapter-key": "attacker",
      },
      ...(method === "POST" ? { body: "{}" } : {}),
    });
    req.nextUrl = new URL(req.url);
    return req;
  };
  const verify = (authenticated) => {
    assert.equal(forwarded.headers.get("x-soflott-adapter-key"), authenticated ? adapter : null);
    assert.equal(forwarded.headers.get("x-soflott-client-ip"), authenticated ? "198.51.100.7" : null);
    assert.equal(forwarded.headers.get("x-soflott-proxy-key"), null);
  };
  try {
    for (const app of ["web", "digital", "admin"]) {
      const backend = await import(`../../../../${app}/src/lib/api/backend.ts`);
      for (const authenticated of [true, false]) {
        await backend.proxyRequestToBackend(request(authenticated, "GET"), ["orders"]);
        assert.equal(forwarded.url, "https://api.example/api/orders");
        verify(authenticated);
      }
      if (app === "admin") continue;
      for (const [path, method] of [["consent", "POST"], ["data-request", "POST"], ["data-request/[id]", "GET"]]) {
        const route = await import(`../../../../${app}/src/app/api/privacy/${path}/route.ts`);
        for (const authenticated of [true, false]) {
          await route[method](request(authenticated, method), { params: Promise.resolve({ id: "reference" }) });
          assert.ok(forwarded.url.includes("/api/privacy/"));
          verify(authenticated);
        }
      }
    }
  } finally {
    globalThis.fetch = oldFetch;
    if (oldEdge === undefined) delete process.env.TURNSTILE_PROXY_SECRET;
    else process.env.TURNSTILE_PROXY_SECRET = oldEdge;
    if (oldAdapter === undefined) delete process.env.TURNSTILE_ADAPTER_SECRET;
    else process.env.TURNSTILE_ADAPTER_SECRET = oldAdapter;
  }
});
