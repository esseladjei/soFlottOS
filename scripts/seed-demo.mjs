#!/usr/bin/env node

import { randomBytes } from "node:crypto";
import { spawnSync } from "node:child_process";
import { existsSync, mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const root = fileURLToPath(new URL("../", import.meta.url));
const credentialsPath = join(root, ".local", "demo-credentials.json");

for (const key of ["ASPNETCORE_ENVIRONMENT", "DOTNET_ENVIRONMENT"]) {
  if (process.env[key] && process.env[key] !== "Development") {
    console.error(`${key} must be Development for demo seeding. No data was changed.`);
    process.exit(1);
  }
}

const saved = existsSync(credentialsPath) ? JSON.parse(readFileSync(credentialsPath, "utf8")) : null;
if (saved && (typeof saved.password !== "string" || !saved.password)) {
  console.error("The local demo credentials file has no password. Restore the original file before seeding.");
  process.exit(1);
}
const requested = process.env.SOFLOTT_DEMO_PASSWORD;
if (saved && requested && requested !== saved.password) {
  console.error("The supplied password differs from .local/demo-credentials.json. Existing demo passwords are never reset by seeding.");
  process.exit(1);
}
const password = requested ?? saved?.password ?? `${randomBytes(24).toString("base64url")}Aa1!`;
if (password.length < 8 || Buffer.byteLength(password, "utf8") > 72 ||
    !/[A-Z]/.test(password) || !/[a-z]/.test(password) || !/[0-9]/.test(password) ||
    !/[!-/:-@[-`{-~]/.test(password) || /\s/.test(password)) {
  console.error("Use a demo password of at least 8 characters with uppercase, lowercase, a digit and an ASCII symbol, no whitespace and at most 72 UTF-8 bytes.");
  process.exit(1);
}
if (!saved) {
  mkdirSync(dirname(credentialsPath), { recursive: true, mode: 0o700 });
  writeFileSync(credentialsPath, `${JSON.stringify({
    admin: "admin.demo@example.test",
    customer: "customer.demo@example.test",
    driver: "driver.demo@example.test",
    password,
  }, null, 2)}\n`, { flag: "wx", mode: 0o600 });
}
const result = spawnSync(process.execPath, [
  join(root, "scripts", "dotnetw.mjs"), "run", "--project",
  join(root, "apps/api/src/soFlottOS.Api"), "--no-launch-profile", "--", "--seed-demo",
], {
  cwd: root,
  stdio: "inherit",
  env: {
    ...process.env,
    ASPNETCORE_ENVIRONMENT: "Development",
    DOTNET_ENVIRONMENT: "Development",
    DemoSeed__Password: password,
    Seed__Enabled: "false",
    Email__Enabled: "false",
    Notifications__Provider: "None",
    BillingAutomation__Enabled: "false",
  },
});
if (result.error) console.error(result.error.message);
if (result.error || result.status !== 0) process.exit(result.status ?? 1);

console.log(`Demo login details: ${credentialsPath}`);
console.log("Existing passwords and company settings were preserved. Use Help > Local demo for the walkthrough.");
