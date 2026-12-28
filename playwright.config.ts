import { defineConfig } from "@playwright/test";

const apps = [{ name: "web", port: 3100 }, { name: "digital", port: 3102 }, { name: "admin", port: 3101 }];
const target = process.env.TURNSTILE_E2E_APP;
const selected = apps.filter(app => !target || app.name === target);
if (selected.length === 0) throw new Error("TURNSTILE_E2E_APP must be web, digital or admin.");
const testSiteKey = process.env.TURNSTILE_SITEKEY ?? "1x00000000000000000000AA";

export default defineConfig({
  testDir: "./tests/turnstile",
  fullyParallel: true,
  retries: process.env.CI ? 1 : 0,
  use: { browserName: "chromium", viewport: { width: 375, height: 812 }, trace: "retain-on-failure" },
  projects: selected.map(app => ({ name: app.name, use: { baseURL: `http://localhost:${app.port}` } })),
  webServer: selected.map(app => ({
    command: `npm --prefix apps/${app.name} run start -- --port ${app.port}`,
    url: `http://localhost:${app.port}`,
    env: { TURNSTILE_SITEKEY: testSiteKey },
    reuseExistingServer: false,
    timeout: 60000,
  })),
});
