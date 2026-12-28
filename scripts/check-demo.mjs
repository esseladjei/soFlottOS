#!/usr/bin/env node

import assert from "node:assert/strict";
import { readFileSync } from "node:fs";

const credentials = JSON.parse(readFileSync(new URL("../.local/demo-credentials.json", import.meta.url), "utf8"));
const api = new URL(process.env.SOFLOTT_DEMO_API_URL ?? "http://127.0.0.1:5235");
const admin = new URL(process.env.SOFLOTT_DEMO_ADMIN_URL ?? "http://127.0.0.1:3001");
for (const url of [api, admin]) {
  assert.ok(url.protocol === "http:" && ["localhost", "127.0.0.1", "[::1]"].includes(url.hostname),
    "Demo verification sends credentials only to local HTTP development servers.");
}
const request = async (url, init) => {
  const response = await fetch(url, { ...init, signal: AbortSignal.timeout(15000), redirect: "error" });
  assert.ok(response.ok, `${url.pathname}: HTTP ${response.status}`);
  return response;
};
const loginTokens = (process.env.SOFLOTT_DEMO_TURNSTILE_TOKENS ?? "").split(",").map((token) => token.trim()).filter(Boolean);
const nextLoginToken = () => {
  const token = loginTokens.shift();
  assert.ok(token, "Provide one fresh single-use Turnstile 'login' token per demo login (3) in SOFLOTT_DEMO_TURNSTILE_TOKENS, comma-separated.");
  return token;
};
const post = (body) => ({
  method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify(body),
});

await request(new URL("/healthz", api));
const session = await request(new URL("/api/auth/login", admin),
  post({ email: credentials.admin, password: credentials.password, persistLocalePreference: false, turnstileToken: nextLoginToken() }));
const cookie = session.headers.getSetCookie().map((value) => value.split(";")[0]).join("; ");
assert.ok(cookie, "Admin login must establish a session.");
const help = await request(new URL("/help", admin), { headers: { cookie } });
const html = await help.text();
assert.ok(html.includes('id="local-demo"') && html.includes('id="billing-invoices"'), "End-to-end Help must render.");

for (const path of [
  "admin/express/contracts?serviceType=ContractedRoute",
  "admin/express/contracts?serviceType=Subcontracting",
  "digital/contracts", "digital/opportunities", "billing/work", "billing/invoices",
]) {
  const response = await request(new URL(`/api/proxy/${path}`, admin), { headers: { cookie } });
  const records = await response.json();
  assert.ok(Array.isArray(records) && records.length > 0, `${path}: expected seeded records.`);
  if (path.startsWith("admin/express/contracts"))
    assert.ok(records.every((record) => typeof record.serviceType === "string"), "Controller enums must be JSON strings.");
  console.log(`${path}: available`);
}

for (const [email, path] of [
  [credentials.customer, "/api/billing/invoices/mine"],
  [credentials.driver, "/api/driver/jobs"],
]) {
  const login = await request(new URL("/api/auth/login", api), post({ email, password: credentials.password, turnstileToken: nextLoginToken() }));
  const auth = await login.json();
  await request(new URL(path, api), { headers: { authorization: `Bearer ${auth.token}` } });
  const forbidden = await fetch(new URL("/api/admin/express/contracts?serviceType=ContractedRoute", api), {
    headers: { authorization: `Bearer ${auth.token}` }, redirect: "error", signal: AbortSignal.timeout(15000),
  });
  assert.equal(forbidden.status, 403, "Non-admin accounts must not access Express agreements.");
}
console.log("Demo logins, role restrictions, contracts, billing and Help passed. No records changed.");
