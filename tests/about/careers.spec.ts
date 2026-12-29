import { expect, test } from "@playwright/test";

for (const locale of ["de", "en"] as const) {
  test(`${locale} careers page explains the current openings`, async ({ page }) => {
    const response = await page.goto(`/${locale}/careers`);
    expect(response?.status()).toBe(200);
    await expect(page.locator("html")).toHaveAttribute("lang", locale);
    await expect(page.getByRole("heading", { name: locale === "de" ? "Offene Stellen" : "Open positions" })).toBeVisible();
    await expect(page.getByText(locale === "de" ? "Aktuell gibt es bei soFlott keine offenen Stellen." : "There are currently no open positions at soFlott.")).toBeVisible();
    await expect(page.locator('link[rel="canonical"]')).toHaveAttribute("href", new RegExp(`/${locale}/careers$`));
    await expect(page.locator(`footer a[hreflang="${locale === "de" ? "en" : "de"}"]`)).toHaveAttribute("href", `/${locale === "de" ? "en" : "de"}/careers`);
    expect(await (await page.request.get("/sitemap.xml")).text()).toContain(`/${locale}/careers`);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
  });
}

for (const width of [1280, 1440]) {
  test(`German desktop company menu fits and supports keyboard navigation at ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 900 });
    await page.goto("/de");
    const consent = page.getByRole("button", { name: /nur notwendige|necessary only/i });
    if (await consent.isVisible()) await consent.click();
    const nav = page.locator("header nav:visible");
    const menu = nav.getByText("Unternehmen", { exact: true });
    await menu.focus();
    await page.keyboard.press("Enter");
    await expect(nav.getByRole("link", { name: "Karriere" })).toBeVisible();
    await expect(nav.getByRole("link", { name: "Über uns" })).toBeVisible();
    await page.keyboard.press("Escape");
    await expect(menu).toBeFocused();
    await expect(nav.getByRole("link", { name: "Karriere" })).toBeHidden();
    await menu.click();
    await nav.getByRole("link", { name: "Karriere" }).click();
    await expect(page).toHaveURL(/\/de\/careers$/);
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
    const boxes = await page.locator("header > div").evaluate((container) => {
      const children = Array.from(container.children).map((child) => child.getBoundingClientRect());
      return children.every((box, index) => index === 0 || box.left >= children[index - 1].right);
    });
    expect(boxes).toBe(true);
  });
}

test("mobile menu links to careers", async ({ page }) => {
  await page.goto("/en");
  const consent = page.getByRole("button", { name: /necessary only/i });
  if (await consent.isVisible()) await consent.click();
  await page.getByLabel("Open menu").click();
  await page.locator("header nav:visible").getByRole("link", { name: "Careers" }).click();
  await expect(page).toHaveURL(/\/en\/careers$/);
});

test("opening company navigation closes services and preserves its links", async ({ page }, testInfo) => {
  await page.setViewportSize({ width: 1280, height: 900 });
  await page.goto("/en");
  const consent = page.getByRole("button", { name: /necessary only/i });
  if (await consent.isVisible()) await consent.click();
  const nav = page.locator("header nav:visible");
  await nav.getByText("Services", { exact: true }).first().click();
  const service = nav.locator(testInfo.project.name === "digital"
    ? 'a[href="/en/digital/it-consulting"]'
    : 'a[href="/en/express/direct-b2b-delivery"]');
  await expect(service).toBeVisible();
  await nav.getByText("Company", { exact: true }).click();
  await expect(service).toBeHidden();
  await expect(nav.getByRole("link", { name: "Careers" })).toBeVisible();
});
