import { expect, test } from "@playwright/test";

for (const locale of ["de", "en"] as const) {
  test(`${locale} about page presents both divisions`, async ({ page }) => {
    const response = await page.goto(`/${locale}/about`);
    expect(response?.status()).toBe(200);
    await expect(page.locator("html")).toHaveAttribute("lang", locale);
    await expect(page.locator("main h1")).toHaveText(locale === "de" ? "Praktische Lösungen, mit Sorgfalt umgesetzt." : "Practical solutions, delivered with care.");
    await expect(page.locator("article h2")).toHaveCount(4);
    for (const [name, url] of [["Express", "https://soflott.de"], ["Digital", "https://soflott.com"]]) {
      const link = page.locator("article").getByRole("link", { name: new RegExp(`soFlott ${name}`) });
      await expect(link).toHaveAttribute("href", `${url}/${locale}`);
      await expect(link).toHaveAttribute("target", "_blank");
      await expect(link).toHaveAttribute("rel", "noopener noreferrer");
    }
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
    await expect(page.locator('link[rel="canonical"]')).toHaveAttribute("href", new RegExp(`/${locale}/about$`));
    await expect(page.locator(`footer a[hreflang="${locale === "de" ? "en" : "de"}"]`)).toHaveAttribute("href", `/${locale === "de" ? "en" : "de"}/about`);
    const sitemap = await page.request.get("/sitemap.xml");
    expect(await sitemap.text()).toContain(`/${locale}/about`);
  });
}

test("the page respects reduced motion on desktop", async ({ page }) => {
  await page.setViewportSize({ width: 1440, height: 900 });
  await page.emulateMedia({ reducedMotion: "reduce" });
  await page.goto("/en/about");
  await expect(page.locator("article h1")).toBeVisible();
  await expect(page.locator(".landing-hero-artwork")).toHaveCSS("animation-name", "none");
  expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
});

test("both sites publish the same company content", async ({ browser }) => {
  const context = await browser.newContext();
  for (const locale of ["de", "en"]) {
    const express = await context.newPage();
    const digital = await context.newPage();
    await Promise.all([
      express.goto(`http://localhost:3200/${locale}/about`),
      digital.goto(`http://localhost:3202/${locale}/about`),
    ]);
    expect(await express.locator("article").innerText()).toBe(await digital.locator("article").innerText());
    await express.close();
    await digital.close();
  }
  await context.close();
});
