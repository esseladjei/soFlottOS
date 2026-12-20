import assert from "node:assert/strict";
import { registerHooks } from "node:module";
import test from "node:test";
import { NextRequest } from "next/server.js";
import { createConsentState, serializeConsent } from "./features/privacy/lib/consent-model.ts";

registerHooks({
  resolve(specifier, context, nextResolve) {
    if (specifier.startsWith("@/")) {
      return nextResolve(new URL(`${specifier.slice(2)}.ts`, import.meta.url).href, context);
    }
    return nextResolve(specifier === "next/server" ? "next/server.js" : specifier, context);
  },
});

const { middleware } = await import("./middleware.ts");
const id = "3f2b8c1e-5d4a-4e6f-9a7b-1c2d3e4f5a6b";
const consent = (preferences) => serializeConsent(createConsentState({ analytics: false, marketing: false, preferences }, id));
const request = (path, cookies = "") => new NextRequest(`https://example.com${path}`, { headers: { cookie: cookies } });

test("root redirects preserve query parameters and default to English", () => {
  const response = middleware(request("/?utm_source=partner&utm_campaign=launch&gclid=example"));
  assert.equal(response.headers.get("location"), "https://example.com/en?utm_source=partner&utm_campaign=launch&gclid=example");
  assert.equal(response.cookies.get("soflott_locale"), undefined);
});

test("root uses a valid saved locale only with preferences consent", () => {
  for (const [cookies, expected] of [
    [`soflott_consent=${consent(true)}; soflott_locale=de`, "de"],
    [`soflott_consent=${consent(true)}; soflott_locale=fr`, "en"],
    [`soflott_consent=${consent(false)}; soflott_locale=de`, "en"],
    ["soflott_locale=de", "en"],
    ["soflott_consent=invalid; soflott_locale=de", "en"],
  ]) {
    const response = middleware(request("/?ref=partner", cookies));
    assert.equal(response.headers.get("location"), `https://example.com/${expected}?ref=partner`);
  }
});

test("localized requests remember the language only with preferences consent", () => {
  const allowed = middleware(request("/de/about", `soflott_consent=${consent(true)}`));
  assert.equal(allowed.cookies.get("soflott_locale")?.value, "de");
  assert.equal(allowed.cookies.get("soflott_locale")?.maxAge, 60 * 60 * 24 * 365);

  for (const path of ["/en", "/de/about"]) {
    assert.equal(middleware(request(path)).cookies.get("soflott_locale"), undefined);
    assert.equal(middleware(request(path, `soflott_consent=${consent(false)}`)).cookies.get("soflott_locale"), undefined);
  }
  assert.equal(middleware(request("/other", `soflott_consent=${consent(true)}`)).cookies.get("soflott_locale"), undefined);
});
