import assert from "node:assert/strict";
import { registerHooks } from "node:module";
import test from "node:test";

// Resolve the apps' TypeScript aliases without adding a test-runner dependency.
registerHooks({
  resolve(specifier, context, nextResolve) {
    const parent = context.parentURL ? new URL(context.parentURL) : null;
    const appSource = parent?.href.match(/^(.*\/apps\/(?:web|digital)\/src\/)/)?.[1];
    if (appSource && specifier.startsWith("@/")) {
      const target = new URL(`${specifier.slice(2)}.ts`, appSource);
      target.search = parent.search;
      return nextResolve(target.href, context);
    }
    return nextResolve(specifier, context);
  },
});

const analyticsOnly = { analytics: true, marketing: false, preferences: false };
const denied = { analytics: false, marketing: false, preferences: false };
const measurementId = "G-TEST123456";
let instance = 0;

async function setup(t, app, { id = measurementId, ads = "" } = {}) {
  const previousWindow = globalThis.window;
  const previousDocument = globalThis.document;
  const keys = ["NEXT_PUBLIC_GA_MEASUREMENT_ID", "NEXT_PUBLIC_GOOGLE_ADS_ID", "NEXT_PUBLIC_META_PIXEL_ID", "NEXT_PUBLIC_LINKEDIN_PARTNER_ID"];
  const previousEnv = keys.map((key) => process.env[key]);
  keys.forEach((key) => { process.env[key] = ""; });
  process.env.NEXT_PUBLIC_GA_MEASUREMENT_ID = id;
  process.env.NEXT_PUBLIC_GOOGLE_ADS_ID = ads;

  const scripts = [];
  const cookies = new Map();
  globalThis.window = {
    location: new URL(`https://${app === "web" ? "soflott.de" : "soflott.com"}/de?token=private#secret`),
  };
  globalThis.document = {
    referrer: "https://example.com/start?email=private#secret",
    createElement: () => ({}),
    head: { appendChild: (script) => scripts.push(script) },
    get cookie() { return [...cookies].map(([name, value]) => `${name}=${value}`).join("; "); },
    set cookie(value) {
      const name = value.split("=")[0];
      if (value.includes("Max-Age=0")) cookies.delete(name);
    },
  };
  t.after(() => {
    globalThis.window = previousWindow;
    globalThis.document = previousDocument;
    keys.forEach((key, index) => {
      if (previousEnv[index] === undefined) delete process.env[key];
      else process.env[key] = previousEnv[index];
    });
  });

  const module = await import(`../apps/${app}/src/features/privacy/lib/trackers.ts?instance=${instance++}`);
  const commands = () => (window.dataLayer ?? []).map((args) => Array.from(args));
  return { ...module, scripts, cookies, commands };
}

for (const app of ["web", "digital"]) {
  test(`${app}: unknown, rejected and marketing-only consent do not load GA`, async (t) => {
    const { applyConsent, scripts, commands } = await setup(t, app, { ads: "AW-123456789" });
    assert.equal(applyConsent(null, "/de"), "applied");
    assert.equal(applyConsent(denied, "/de"), "applied");
    assert.equal(scripts.length, 0);
    assert.equal(window[`ga-disable-${measurementId}`], true);

    applyConsent({ ...denied, marketing: true }, "/de");
    assert.equal(scripts.length, 1);
    assert.match(scripts[0].src, /id=AW-123456789$/);
    assert.equal(commands().some(([command, id]) => command === "config" && id === measurementId), false);
    assert.equal(window[`ga-disable-${measurementId}`], true);
  });

  test(`${app}: acceptance tracks once per pathname and strips sensitive URL parts`, async (t) => {
    const { applyConsent, scripts, commands } = await setup(t, app);
    applyConsent(denied, "/de");
    applyConsent(analyticsOnly, "/de");
    applyConsent(analyticsOnly, "/de");
    applyConsent(analyticsOnly, "/en/services");
    applyConsent(analyticsOnly, "/de");

    assert.equal(scripts.length, 1);
    assert.match(scripts[0].src, new RegExp(`id=${measurementId}$`));
    assert.equal(window[`ga-disable-${measurementId}`], false);
    const configs = commands().filter(([command]) => command === "config");
    assert.equal(configs.length, 1);
    assert.equal(configs[0][2].send_page_view, false);
    assert.equal(configs[0][2].allow_google_signals, false);
    const views = commands().filter(([command, event]) => command === "event" && event === "page_view");
    assert.deepEqual(views.map(([, , params]) => params.page_path), ["/de", "/en/services", "/de"]);
    for (const [, , params] of [...configs, ...views]) {
      assert.equal(params.page_referrer, "https://example.com/start");
      assert.equal(new URL(params.page_location).search, "");
      assert.equal(new URL(params.page_location).hash, "");
    }
    const allCommands = commands();
    const defaults = allCommands.find(([command, action]) => command === "consent" && action === "default");
    assert.equal(defaults[2].analytics_storage, "denied");
    assert.ok(allCommands.indexOf(defaults) < allCommands.findIndex(([command]) => command === "config"));
  });

  test(`${app}: withdrawal disables even a pending script before updating consent and requires reload`, async (t) => {
    const { applyConsent, cookies, commands } = await setup(t, app);
    applyConsent(analyticsOnly, "/de");
    cookies.set("_ga", "visitor");
    cookies.set("_ga_TEST123456", "session");
    cookies.set("soflott_consent", "saved-rejection");
    const originalGtag = window.gtag;
    window.gtag = (...args) => {
      if (args[0] === "consent" && args[1] === "update") {
        assert.equal(window[`ga-disable-${measurementId}`], true);
      }
      originalGtag(...args);
    };
    assert.equal(applyConsent(denied, "/de"), "reload");
    assert.equal(cookies.has("_ga"), false);
    assert.equal(cookies.has("_ga_TEST123456"), false);
    assert.equal(cookies.get("soflott_consent"), "saved-rejection");
    const count = commands().filter(([command]) => command === "event").length;
    assert.equal(applyConsent(analyticsOnly, "/en"), "reload");
    assert.equal(window[`ga-disable-${measurementId}`], true);
    assert.equal(commands().filter(([command]) => command === "event").length, count);
  });

  test(`${app}: saved rejection after reload never restarts GA`, async (t) => {
    const { applyConsent, scripts, commands } = await setup(t, app);
    applyConsent(denied, "/de");
    applyConsent(denied, "/en");
    assert.equal(scripts.length, 0);
    assert.equal(commands().some(([command]) => command === "event"), false);
  });

  for (const id of ["", "not-a-measurement-id"]) {
    test(`${app}: ${id ? "invalid" : "unset"} measurement ID keeps GA off even with consent`, async (t) => {
      const { applyConsent, scripts, commands } = await setup(t, app, { id });
      applyConsent(analyticsOnly, "/de");
      assert.equal(scripts.length, 0);
      assert.equal(commands().length, 0);
    });
  }
}
