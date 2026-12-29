import { defineConfig } from "@playwright/test";
import path from "node:path";

export default defineConfig({
  testDir: ".",
  testMatch: "pricing.spec.ts",
  use: { browserName: "chromium", baseURL: "http://localhost:3212" },
  webServer: {
    command: "npm --prefix apps/digital run start -- --port 3212",
    cwd: path.resolve(__dirname, "../.."),
    url: "http://localhost:3212",
    reuseExistingServer: false,
    timeout: 60000,
  },
});
