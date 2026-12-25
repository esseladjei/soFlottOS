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
    const allCommands = commands();
    const configs = allCommands.filter(([command, , params]) => command === "config" && !params.update);
    assert.equal(configs.length, 1);
    assert.equal(configs[0][2].send_page_view, false);
    assert.equal(configs[0][2].allow_google_signals, false);
    const views = allCommands.filter(([command, event]) => command === "event" && event === "page_view");
    assert.deepEqual(views.map(([, , params]) => params.page_path), ["/de", "/en/services", "/de"]);
    const updates = allCommands.filter(([command, , params]) => command === "config" && params.update);
    assert.equal(updates.length, views.length);
    const expectedReferrers = ["https://example.com/start", `${window.location.origin}/de`, `${window.location.origin}/en/services`];
    assert.deepEqual(views.map(([, , params]) => params.page_referrer), expectedReferrers);
    assert.deepEqual(views.map(([, , params]) => params.page_location), ["/de", "/en/services", "/de"].map((path) => `${window.location.origin}${path}`));
    assert.equal(configs[0][2].page_referrer, expectedReferrers[0]);
    for (const [, , params] of [...configs, ...updates, ...views]) {
      assert.equal(new URL(params.page_location).search, "");
      assert.equal(new URL(params.page_location).hash, "");
      assert.equal(new URL(params.page_referrer).search, "");
      assert.equal(new URL(params.page_referrer).hash, "");
    }
    const defaults = allCommands.find(([command, action]) => command === "consent" && action === "default");
    assert.equal(defaults[2].analytics_storage, "denied");
    const grantIndex = allCommands.findIndex(([command, action, signals]) => command === "consent" && action === "update" && signals.analytics_storage === "granted");
    const configIndex = allCommands.findIndex(([command]) => command === "config");
    assert.ok(allCommands.indexOf(defaults) < grantIndex && grantIndex < configIndex);
    for (const [index, view] of views.entries()) {
      const update = updates[index];
      assert.deepEqual(update.slice(0, 2), ["config", measurementId]);
      assert.equal(update[2].page_location, view[2].page_location);
      assert.equal(update[2].page_referrer, view[2].page_referrer);
      assert.equal(allCommands.indexOf(update) + 1, allCommands.indexOf(view));
    }
  });

  test(`${app}: Google trackers maintain separate page histories`, async (t) => {
    const adsId = "AW-123456789";
    const { applyConsent, commands } = await setup(t, app, { ads: adsId });
    applyConsent(analyticsOnly, "/de");
    applyConsent({ ...analyticsOnly, marketing: true }, "/en");
    applyConsent({ ...analyticsOnly, marketing: true }, "/fr");
    const views = commands().filter(([command, event]) => command === "event" && event === "page_view");
    assert.deepEqual(views.map(([, , { send_to, page_referrer }]) => [send_to, page_referrer]), [
      [measurementId, "https://example.com/start"],
      [measurementId, `${window.location.origin}/de`],
      [adsId, "https://example.com/start"],
      [measurementId, `${window.location.origin}/en`],
      [adsId, `${window.location.origin}/en`],
    ]);
  });

  test(`${app}: withdrawal disables even a pending script before updating consent and requires reload`, async (t) => {
    const adsId = "AW-123456789";
    const { applyConsent, cookies, commands } = await setup(t, app, { ads: adsId });
    applyConsent({ ...analyticsOnly, marketing: true }, "/de");
    cookies.set("_ga", "visitor");
    cookies.set("_ga_TEST123456", "session");
    cookies.set("soflott_consent", "saved-rejection");
    const originalGtag = window.gtag;
    window.gtag = (...args) => {
      if (args[0] === "consent" && args[1] === "update") {
        assert.equal(window[`ga-disable-${measurementId}`], true);
        assert.equal(window[`ga-disable-${adsId}`], true);
      }
      originalGtag(...args);
    };
    assert.equal(applyConsent(denied, "/de"), "reload");
    assert.equal(cookies.has("_ga"), false);
    assert.equal(cookies.has("_ga_TEST123456"), false);
    assert.equal(cookies.get("soflott_consent"), "saved-rejection");
    const count = commands().filter(([command]) => command === "event").length;
    assert.equal(applyConsent({ analytics: true, marketing: true, preferences: true }, "/en"), "reload");
    assert.equal(window[`ga-disable-${measurementId}`], true);
    assert.equal(window[`ga-disable-${adsId}`], true);
    const consentUpdates = commands().filter(([command, action]) => command === "consent" && action === "update");
    assert.deepEqual(consentUpdates.at(-1)[2], {
      ad_storage: "denied",
      ad_user_data: "denied",
      ad_personalization: "denied",
      analytics_storage: "denied",
      functionality_storage: "denied",
      personalization_storage: "denied",
      security_storage: "granted",
    });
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
