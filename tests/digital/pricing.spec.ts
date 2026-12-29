import { expect, test } from "@playwright/test";

for (const locale of ["en", "de"] as const) {
  for (const width of [375, 1280]) {
    test(`${locale} pricing is clear and usable at ${width}px`, async ({ page }) => {
      await page.setViewportSize({ width, height: 900 });
      await page.goto(`/${locale}#engagement`);
      const section = page.locator("#engagement");
      await expect(section.getByText(locale === "en" ? "Typical rate: €100 / hour" : "Üblicher Stundensatz: 100 € / Stunde", { exact: true })).toBeVisible();
      await expect(section.getByText(locale === "en" ? /Small, well-defined tasks can also be quoted individually/ : /Kleine, klar definierte Aufgaben können wir auch individuell anbieten/)).toBeVisible();
      await expect(section.getByText(locale === "en" ? "Custom quotation" : "Individuelles Angebot", { exact: true })).toBeVisible();
      await expect(section.getByText(locale === "en" ? "Individual agreement" : "Individuelle Vereinbarung", { exact: true })).toBeVisible();
      await expect(section.getByText(locale === "en" ? /VAT treatment depends on your location/ : /steuerliche Behandlung hängt von Ihrem Standort/)).toBeVisible();
      const cta = section.getByRole("link", { name: locale === "en" ? "Discuss your project" : "Projekt besprechen" });
      await expect(cta).toHaveAttribute("href", `/${locale}/digital/request-a-proposal`);
      expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true);
    });
  }
}
