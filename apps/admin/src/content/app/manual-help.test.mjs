import assert from "node:assert/strict";
import { existsSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { resolve } from "node:path";
import test from "node:test";
import { manualHelp } from "./manual-help.ts";
import { pricingHelp } from "./pricing-help.ts";

const app = fileURLToPath(new URL("../../app/", import.meta.url));

test("manual and pricing have unique, stable anchors and complete bilingual sections", () => {
  const expected = manualHelp.en.sections.map((section) => section.id);
  assert.deepEqual(manualHelp.de.sections.map((section) => section.id), expected);
  for (const locale of ["en", "de"]) {
    const guide = manualHelp[locale];
    const ids = [...guide.sections, ...pricingHelp[locale].sections].map((section) => section.id);
    assert.equal(new Set(ids).size, ids.length, locale);
    for (const section of guide.sections) {
      assert.match(section.id, /^[a-z][a-z0-9-]*$/);
      assert.ok(section.title.trim(), section.id);
      assert.ok(section.paragraphs.length && section.paragraphs.every((p) => p.trim()), section.id);
      assert.ok(section.links.length, section.id);
    }
    for (const key of ["title", "description", "contents", "search", "searchHint", "noResults", "manual", "pricing"]) {
      assert.ok(guide[key].trim(), `${locale}.${key}`);
    }
  }
});

test("manual links point to existing admin pages in both languages", () => {
  for (const locale of ["en", "de"]) {
    for (const section of manualHelp[locale].sections) {
      for (const link of section.links) {
        assert.ok(link.label.trim(), section.id);
        assert.match(link.href, /^\/(?:[a-z-]+(?:\/[a-z-]+)*)?$/);
        const path = link.href === "/" ? "" : link.href.slice(1);
        const routes = ["(console)", "(auth)"].map((group) => resolve(app, group, path, "page.tsx"));
        assert.ok(routes.some(existsSync), `${section.id}: ${link.href}`);
      }
    }
  }
  assert.deepEqual(
    manualHelp.de.sections.map((section) => section.links.map((link) => link.href)),
    manualHelp.en.sections.map((section) => section.links.map((link) => link.href)),
  );
});
