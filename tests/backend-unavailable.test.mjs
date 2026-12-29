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
  "@/lib/auth/session": `export const getSessionFromRequest = () => ({ token: "session" });`,
  "@/i18n/server": `export const getRequestLocale = async () => "en";`,
  "@/lib/security/trusted-proxy": `export const trustedProxyHeaders = () => ({});`,
};
registerHooks({
  resolve(specifier, context, nextResolve) {
    if (specifier in stubs) return { url: stub(stubs[specifier]), shortCircuit: true };
    if (specifier === "./proxy-response") return nextResolve(`${specifier}.ts`, context);
    return nextResolve(specifier, context);
  },
});

const expectedProblem = {
  title: "Service unavailable",
  detail: "Service temporarily unavailable. Please try again later.",
  status: 503,
};

for (const app of ["admin", "digital"]) {
  const backend = await import(`../apps/${app}/src/lib/api/backend.ts`);

  test(`${app} backend connection failures return generic problems and retain diagnostics`, async () => {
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
        await assert.rejects(
          backend.loginAgainstBackend({ email: "user@example.com", password: "password" }, new Request("https://site.example")),
          (error) => {
            assert.ok(error instanceof backend.BackendUnavailableError);
            assert.deepEqual(error.problem, expectedProblem);
            assert.equal(error.cause, cause);
            return true;
          },
        );
        const request = new Request("https://site.example/api/orders");
        request.nextUrl = new URL(request.url);
        const responses = [await backend.proxyRequestToBackend(request, ["orders"])];
        if (app === "digital") {
          responses.push(await backend.forwardPublicPrivacyCall("/api/privacy/consent", { method: "POST", body: "{}" }));
        }
        for (const response of responses) {
          assert.equal(response.status, 503);
          assert.deepEqual(await response.json(), expectedProblem);
        }
        const recentLogs = logs.slice(-(responses.length + 1));
        assert.equal(recentLogs.length, responses.length + 1);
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

  test(`${app} preserves backend authentication errors`, async () => {
    const originalFetch = globalThis.fetch;
    const problem = { title: "Unauthorized", detail: "Invalid credentials.", status: 401 };
    globalThis.fetch = async () => Response.json(problem, { status: 401 });
    try {
      await assert.rejects(
        backend.loginAgainstBackend({ email: "user@example.com", password: "password" }, new Request("https://site.example")),
        (error) => {
          assert.ok(error instanceof backend.BackendError);
          assert.equal(error.status, 401);
          assert.deepEqual(error.body, problem);
          return true;
        },
      );
    } finally {
      globalThis.fetch = originalFetch;
    }
  });
}
