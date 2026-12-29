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
  "@/lib/server-env": `export const serverEnv = { SOFLOTT_API_BASE_URL: "https://private-api.example" };`,
  "@/lib/auth/constants": `export const SESSION_COOKIE_NAME = "session";`,
  "@/lib/auth/session": `export const getSessionFromRequest = () => ({ token: "session" }); export const setSession = async () => {};`,
  "@/lib/auth/session-cookie": `export const toPublicSession = session => session;`,
  "@/i18n/server": `export const getRequestLocale = async () => "en";`,
};
registerHooks({
  resolve(specifier, context, nextResolve) {
    if (specifier in stubs) return { url: stub(stubs[specifier]), shortCircuit: true };
    if (specifier.startsWith("@/")) {
      return nextResolve(new URL(`../../${specifier.slice(2)}.ts`, import.meta.url).href, context);
    }
    return nextResolve(specifier, context);
  },
});

const { POST: login } = await import("../../app/api/auth/login/route.ts");
const { forwardPublicPrivacyCall, proxyRequestToBackend } = await import("./backend.ts");

const expectedProblem = {
  title: "Service unavailable",
  detail: "Service temporarily unavailable. Please try again later.",
  status: 503,
};

test("backend connection failures return generic responses and retain diagnostics in server logs", async () => {
  const originalFetch = globalThis.fetch;
  const originalLog = console.error;
  const logs = [];
  console.error = (...args) => logs.push(args);
  try {
    for (const cause of [
      new Error("connection refused", { cause: { code: "ECONNREFUSED" } }),
      new Error("certificate rejected", { cause: { code: "DEPTH_ZERO_SELF_SIGNED_CERT" } }),
    ]) {
      globalThis.fetch = async () => { throw cause; };
      const request = new Request("https://site.example/api/auth/login", {
        method: "POST",
        headers: { "content-type": "application/json" },
        body: JSON.stringify({ email: "user@example.com", password: "password", turnstileToken: "token" }),
      });
      const proxyRequest = new Request("https://site.example/api/orders");
      proxyRequest.nextUrl = new URL(proxyRequest.url);
      for (const response of [
        await login(request),
        await forwardPublicPrivacyCall("/api/privacy/consent", { method: "POST", body: "{}" }),
        await proxyRequestToBackend(proxyRequest, ["orders"]),
      ]) {
        assert.equal(response.status, 503);
        assert.deepEqual(await response.json(), expectedProblem);
      }
      const recentLogs = logs.slice(-3);
      assert.equal(recentLogs.length, 3);
      for (const [message, error] of recentLogs) {
        assert.match(message, /https:\/\/private-api\.example/);
        assert.equal(error, cause);
      }
    }
  } finally {
    globalThis.fetch = originalFetch;
    console.error = originalLog;
  }
});

test("login preserves backend authentication errors", async () => {
  const originalFetch = globalThis.fetch;
  const problem = { title: "Unauthorized", detail: "Invalid credentials.", status: 401 };
  globalThis.fetch = async () => Response.json(problem, { status: 401 });
  try {
    const response = await login(new Request("https://site.example/api/auth/login", {
      method: "POST",
      headers: { "content-type": "application/json" },
      body: JSON.stringify({ email: "user@example.com", password: "password", turnstileToken: "token" }),
    }));
    assert.equal(response.status, 401);
    assert.deepEqual(await response.json(), problem);
  } finally {
    globalThis.fetch = originalFetch;
  }
});
