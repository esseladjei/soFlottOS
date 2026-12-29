import { defineConfig } from "@playwright/test";
import path from "node:path";

const sites = [{ name: "web", port: 3200 }, { name: "digital", port: 3202 }];

export default defineConfig({
  testDir: ".",
  testMatch: ["about.spec.ts", "careers.spec.ts"],
  use: { browserName: "chromium", viewport: { width: 375, height: 812 } },
  projects: sites.map((site) => ({ name: site.name, use: { baseURL: `http://localhost:${site.port}` } })),
  webServer: sites.map((site) => ({
    command: `npm --prefix apps/${site.name} run start -- --port ${site.port}`,
    cwd: path.resolve(__dirname, "../.."),
    url: `http://localhost:${site.port}`,
    reuseExistingServer: false,
    timeout: 60000,
  })),
});
