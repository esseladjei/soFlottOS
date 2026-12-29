import { expect, test, type Page } from "@playwright/test";

interface MockWidget {
  action: string;
  language: string;
  size: string;
  callback: (token: string) => void;
  "error-callback": (code: string) => void;
}
interface MockTurnstile {
  widgets: Record<string, MockWidget>;
  renders: number;
  resets: number;
}
type TestWindow = Window & { mockTurnstile: MockTurnstile };

async function solve(page: Page, action: string, token: string) {
  await page.evaluate(({ action, token }) => {
    const widget = Object.values((window as TestWindow).mockTurnstile.widgets).find(widget => widget.action === action);
    if (!widget) throw new Error(`No widget for ${action}`);
    widget.callback(token);
  }, { action, token });
}

test.beforeEach(async ({ page, context, baseURL }) => {
  await context.addCookies([{ name: "soflott_locale", value: "en", url: baseURL! }]);
  await page.route("https://challenges.cloudflare.com/turnstile/v0/api.js**", route => route.fulfill({
    contentType: "application/javascript",
    body: `window.mockTurnstile = { widgets: {}, renders: 0, resets: 0 };
      window.turnstile = {
        render: function(container, options) {
          var id = "widget-" + (++window.mockTurnstile.renders);
          window.mockTurnstile.widgets[id] = options;
          var widthByName = { flexible: 300, compact: 150 };
          var frame = document.createElement("div");
          frame.style.width = widthByName[options.size] + "px";
          frame.style.height = options.size === "compact" ? "120px" : "65px";
          container.appendChild(frame);
          container.setAttribute("data-widget-id", id);
          return id;
        },
        remove: function(id) { delete window.mockTurnstile.widgets[id]; },
        reset: function(id) {
          if (!window.mockTurnstile.widgets[id]) throw new Error("Unknown widget ID");
          window.mockTurnstile.resets++;
        }
      };`,
  }));
});

test("missing and malformed frontend tokens return 403", async ({ request }, testInfo) => {
  const paths = testInfo.project.name === "digital" ? ["/api/enquiries"]
    : testInfo.project.name === "admin" ? ["/api/auth/login", "/api/auth/forgot-password", "/api/auth/reset-password"]
    : ["/api/enquiries", "/api/auth/login", "/api/auth/register", "/api/auth/forgot-password", "/api/auth/reset-password"];
  for (const path of paths) {
    for (const turnstileToken of [undefined, "", " ", 123, "x".repeat(2049)]) {
      const payload = { turnstileToken };
      const response = await request.post(path, { data: path.endsWith("/register") ? { role: "Client", payload } : payload });
      expect(response.status(), path).toBe(403);
      expect(await response.json()).toMatchObject({ title: "Forbidden", status: 403 });
    }
  }
});

test("cross-origin enquiries are rejected with a distinct error", async ({ request }, testInfo) => {
  test.skip(testInfo.project.name === "admin");
  const response = await request.post("/api/enquiries", {
    headers: { origin: "https://unrelated.example" },
    data: {},
  });
  expect(response.status()).toBe(403);
  expect(await response.json()).toMatchObject({ code: "ENQUIRY_ORIGIN_REJECTED", status: 403 });
});

test("enquiry failure retains data, resets the same widget and retries with a new token", async ({ page }, testInfo) => {
  test.skip(testInfo.project.name === "admin");
  const path = testInfo.project.name === "digital" ? "/en/digital/contact" : "/en/express/contact";
  const payloads: { turnstileToken: string; submissionId: string; values: { email: string } }[] = [];
  await page.route("**/api/enquiries", async route => {
    payloads.push(route.request().postDataJSON());
    await route.fulfill({ status: payloads.length === 1 ? 403 : 200, contentType: "application/json",
      body: JSON.stringify(payloads.length === 1 ? { title: "Forbidden", detail: "Security verification failed. Please complete a new challenge.", status: 403 } : { recipient: "info@soflott.de" }) });
  });
  await page.goto(path);
  await page.getByRole("button", { name: "Necessary only" }).click();
  const form = page.locator("form").filter({ has: page.getByLabel(/^Your name/) });
  const button = form.locator('button[type="submit"]');
  await expect(button).toBeDisabled();
  await form.getByLabel(/^Your name/).fill("Alex");
  await form.getByLabel(/^Email/).fill("alex@example.com");
  await form.getByLabel(/^Message/).fill("Please discuss our project.");
  await form.getByRole("checkbox").check();
  await expect(form.locator('[data-widget-id]')).toHaveCount(1);
  await expect(form.locator('[data-widget-id]')).toHaveAttribute("data-sitekey", process.env.TURNSTILE_SITEKEY ?? "1x00000000000000000000AA");
  await solve(page, "contact", "first-token");
  await button.click();
  await expect(form.getByRole("alert")).toContainText("Please complete the security verification before sending.");
  await expect(form.getByLabel(/^Email/)).toHaveValue("alex@example.com");
  await expect(button).toBeDisabled();
  await expect.poll(() => page.evaluate(() => (window as TestWindow).mockTurnstile.resets)).toBe(1);
  await solve(page, "contact", "second-token");
  await button.click();
  await expect(page.getByRole("status").filter({ hasText: /enquiry/i })).toBeVisible();
  expect(payloads.map(payload => payload.turnstileToken)).toEqual(["first-token", "second-token"]);
  expect(payloads[0].submissionId).toBe(payloads[1].submissionId);
  expect(await page.evaluate(() => (window as TestWindow).mockTurnstile.renders)).toBe(1);
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
});

test("origin rejection reports a site issue instead of a captcha failure", async ({ page }, testInfo) => {
  test.skip(testInfo.project.name === "admin");
  await page.route("**/api/enquiries", route => route.fulfill({
    status: 403, contentType: "application/json",
    body: JSON.stringify({ code: "ENQUIRY_ORIGIN_REJECTED", status: 403 }),
  }));
  await page.goto(testInfo.project.name === "digital" ? "/en/digital/contact" : "/en/express/contact");
  await page.getByRole("button", { name: "Necessary only" }).click();
  const form = page.locator("form").filter({ has: page.getByLabel(/^Your name/) });
  await form.getByLabel(/^Your name/).fill("Alex");
  await form.getByLabel(/^Email/).fill("alex@example.com");
  await form.getByLabel(/^Message/).fill("Please discuss our project.");
  await form.getByRole("checkbox").check();
  await solve(page, "contact", "test-token");
  await form.locator('button[type="submit"]').click();
  await expect(form.getByRole("alert")).toContainText("website configuration issue");
  await expect(form.getByLabel(/^Email/)).toHaveValue("alex@example.com");
  await expect.poll(() => page.evaluate(() => (window as TestWindow).mockTurnstile.resets)).toBe(1);
});

test("an unrecognized 403 does not blame the security verification", async ({ page }, testInfo) => {
  test.skip(testInfo.project.name === "admin");
  await page.route("**/api/enquiries", route => route.fulfill({
    status: 403, contentType: "text/html", body: "Forbidden",
  }));
  await page.goto(testInfo.project.name === "digital" ? "/en/digital/contact" : "/en/express/contact");
  await page.getByRole("button", { name: "Necessary only" }).click();
  const form = page.locator("form").filter({ has: page.getByLabel(/^Your name/) });
  await form.getByLabel(/^Your name/).fill("Alex");
  await form.getByLabel(/^Email/).fill("alex@example.com");
  await form.getByLabel(/^Message/).fill("Please discuss our project.");
  await form.getByRole("checkbox").check();
  await solve(page, "contact", "test-token");
  await form.locator('button[type="submit"]').click();
  await expect(form.getByRole("alert")).toContainText("We could not confirm sending your enquiry.");
});

test("login submits a single-use token and keeps credentials on failure", async ({ page }, testInfo) => {
  test.skip(testInfo.project.name === "digital");
  const payloads: { turnstileToken: string }[] = [];
  await page.route("**/api/auth/login", async route => {
    payloads.push(route.request().postDataJSON());
    await route.fulfill({ status: 403, contentType: "application/json", body: '{"title":"Forbidden","status":403}' });
  });
  await page.goto("/login");
  await page.locator("#email").fill("alex@example.com");
  await page.locator("#password").fill("ValidPassword123!");
  const button = page.locator('form button[type="submit"]');
  await expect(button).toBeDisabled();
  await expect(page.locator('[data-action="login"][data-widget-id]')).toHaveCount(1);
  await expect(page.locator('[data-action="login"][data-widget-id]')).toHaveAttribute("data-sitekey", process.env.TURNSTILE_SITEKEY ?? "1x00000000000000000000AA");
  await solve(page, "login", "login-token");
  await button.click();
  await expect.poll(() => page.evaluate(() => (window as TestWindow).mockTurnstile.resets)).toBe(1);
  await expect(button).toBeDisabled();
  await expect(page.locator("#password")).toHaveValue("ValidPassword123!");
  expect(payloads).toHaveLength(1);
  expect(payloads[0].turnstileToken).toBe("login-token");
});

test("changing login locale clears its solved token until the new widget is solved", async ({ page }, testInfo) => {
  test.skip(testInfo.project.name === "digital");
  const payloads: { turnstileToken: string }[] = [];
  await page.route("**/api/auth/login", async route => {
    payloads.push(route.request().postDataJSON());
    await route.fulfill({ status: 403, contentType: "application/json", body: '{"title":"Forbidden","status":403}' });
  });
  await page.goto("/login");
  await page.locator("#email").fill("alex@example.com");
  await page.locator("#password").fill("ValidPassword123!");

  const button = page.locator('form button[type="submit"]');
  await expect(page.locator('[data-action="login"][data-widget-id]')).toHaveCount(1);
  await solve(page, "login", "old-token");
  await expect(button).toBeEnabled();

  await page.getByTitle("Deutsch").click();
  await expect(page.getByTitle("Deutsch")).toHaveAttribute("aria-current", "true");
  await expect(button).toBeDisabled();
  await expect.poll(() => page.evaluate(() => (window as TestWindow).mockTurnstile.renders)).toBe(2);
  await expect.poll(() => page.evaluate(() =>
    Object.keys((window as TestWindow).mockTurnstile.widgets).length)).toBe(1);
  await expect.poll(() => page.evaluate(() =>
    Object.values((window as TestWindow).mockTurnstile.widgets)[0]?.language)).toBe("de");

  await solve(page, "login", "new-token");
  await expect(button).toBeEnabled();
  await button.click();
  await expect.poll(() => payloads.length).toBe(1);
  expect(payloads[0].turnstileToken).toBe("new-token");
});

test("B2B account creation includes a signup token inside the client payload", async ({ page }, testInfo) => {
  test.skip(testInfo.project.name !== "web");
  let submitted: { payload: { turnstileToken: string } } | undefined;
  await page.route("**/api/auth/register", async route => {
    submitted = route.request().postDataJSON();
    await route.fulfill({ status: 409, contentType: "application/json", body: '{"title":"Conflict","status":409}' });
  });
  await page.goto("/register");
  const values = { email: "alex@example.com", password: "ValidPassword123!", companyName: "Example",
    contactPerson: "Alex", phone: "12345", street: "Example 1", postalCode: "10115", city: "Berlin", country: "Germany" };
  for (const [field, value] of Object.entries(values)) await page.locator(`#client-${field}`).fill(value);
  const button = page.locator('form button[type="submit"]');
  await expect(button).toBeDisabled();
  await expect(page.locator('[data-action="signup"][data-widget-id]')).toHaveCount(1);
  await solve(page, "signup", "signup-token");
  await button.click();
  await expect.poll(() => page.evaluate(() => (window as TestWindow).mockTurnstile.resets)).toBe(1);
  expect(submitted?.payload.turnstileToken).toBe("signup-token");
  await expect(page.locator("#client-companyName")).toHaveValue("Example");
});

test("client configuration errors allow an explicit retry", async ({ page }, testInfo) => {
  test.skip(testInfo.project.name === "digital");
  await page.goto("/forgot-password");
  await expect(page.locator('[data-action="password_reset"][data-widget-id]')).toHaveCount(1);
  await page.evaluate(() => Object.values((window as TestWindow).mockTurnstile.widgets)[0]["error-callback"]("110200"));
  await expect(page.locator('form p[role="alert"]')).toBeVisible();
  await page.getByRole("button", { name: "Retry verification" }).click();
  await expect.poll(() => page.evaluate(() => (window as TestWindow).mockTurnstile.resets)).toBe(1);
  await expect(page.locator('form button[type="submit"]')).toBeDisabled();
});

for (const action of ["forgot-password", "reset-password"] as const) {
  test(`${action} submits its own password_reset token and resets on failure`, async ({ page }, testInfo) => {
    test.skip(testInfo.project.name === "digital");
    let submitted: { turnstileToken: string } | undefined;
    await page.route(`**/api/auth/${action}`, async route => {
      submitted = route.request().postDataJSON();
      await route.fulfill({ status: 403, contentType: "application/json", body: '{"title":"Forbidden","status":403}' });
    });
    await page.goto(`/${action}${action === "reset-password" ? `#token=${"A".repeat(64)}` : ""}`);
    if (action === "forgot-password") await page.locator("#recovery-email").fill("alex@example.com");
    else {
      await page.locator("#reset-password").fill("ValidPassword123!");
      await page.locator("#reset-password-confirm").fill("ValidPassword123!");
    }
    const button = page.locator('form button[type="submit"]');
    await expect(button).toBeDisabled();
    await expect(page.locator('[data-action="password_reset"][data-widget-id]')).toHaveCount(1);
    await solve(page, "password_reset", "recovery-token");
    await button.click();
    await expect.poll(() => page.evaluate(() => (window as TestWindow).mockTurnstile.resets)).toBe(1);
    expect(submitted?.turnstileToken).toBe("recovery-token");
    await expect(button).toBeDisabled();
    await expect(page.locator('form p[role="alert"]')).toContainText("Please complete a new security verification");
  });
}

test("service area map shows one finite pulse per marker", async ({ page }, testInfo) => {
  test.skip(testInfo.project.name !== "web");
  await page.goto("/en/express/service-areas");

  const markers = page.locator("svg[role=img] g.service-area-marker");
  await expect(markers).toHaveCount(3);
  for (const marker of await markers.all()) {
    await expect(marker.locator("circle")).toHaveCount(2);
    await expect(marker.locator('circle[class~="motion-safe:animate-ping"]')).toHaveCount(1);
  }
  const pulseCircles = markers.locator('circle[class~="motion-safe:animate-ping"]');
  const iterationCounts = await pulseCircles.evaluateAll(circles =>
    circles.map(circle => getComputedStyle(circle).animationIterationCount));
  expect(iterationCounts).toEqual(["1", "1", "1"]);
  const animations = await pulseCircles.evaluateAll(circles =>
    circles.map(circle => {
      const style = getComputedStyle(circle);
      return { delay: style.animationDelay, fillMode: style.animationFillMode };
    }));
  expect(animations).toEqual([
    { delay: "0s", fillMode: "forwards" },
    { delay: "0.4s", fillMode: "forwards" },
    { delay: "0.8s", fillMode: "forwards" },
  ]);
});
