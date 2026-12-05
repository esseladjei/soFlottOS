import assert from "node:assert/strict";
import test from "node:test";
import { activeGroups, activeItem, matchesPath } from "./navigation.ts";

const nav = [
  { id: "operations", label: "Operations", items: [
    { href: "/", label: "Dashboard" },
  ], groups: [
    { id: "express", label: "soFlott Express", items: [], groups: [
      { id: "deliveries", label: "B2B deliveries", paths: ["/orders"], items: [
        { href: "/orders/new", label: "New order" },
        { href: "/availability", label: "Availability" },
      ] },
      { id: "routes", label: "Contracted routes", items: [{ href: "/express/contracted-routes", label: "Contracts & rates" }] },
      { id: "subcontracting", label: "Subcontracting", items: [{ href: "/express/subcontracting", label: "Contracts & rates" }] },
    ] },
    { id: "digital", label: "soFlott Digital", items: [{ href: "/digital/opportunities", label: "Opportunities" }, { href: "/digital/contracts", label: "Contracts" }] },
  ] },
  { id: "people", label: "People", items: [
    { href: "/clients", label: "Clients" },
    { href: "/drivers", label: "Drivers" },
  ] },
  { id: "billing", label: "Finance", paths: ["/invoices"], items: [
    { href: "/billing/work", label: "Ready to invoice" },
    { href: "/billing/invoices", label: "Invoices" },
    { href: "/billing/settings", label: "Billing settings" },
  ] },
  { id: "pricing", label: "Cost & pricing", items: [
    { href: "/pricing", label: "Overview" },
    { href: "/pricing/costs", label: "Cost items" },
    { href: "/pricing/simulator", label: "Simulator" },
  ] },
  { id: "help", label: "Help", href: "/help", items: [] },
];

test("active paths include every ancestor group", () => {
  for (const [pathname, expected] of [
    ["/", ["operations"]], ["/orders/new", ["operations", "express", "deliveries"]],
    ["/orders/42", ["operations", "express", "deliveries"]],
    ["/availability", ["operations", "express", "deliveries"]],
    ["/clients", ["people"]], ["/clients/42", ["people"]],
    ["/drivers", ["people"]], ["/invoices/42", ["billing"]], ["/billing/work/new", ["billing"]],
    ["/billing/invoices/42", ["billing"]], ["/billing/settings", ["billing"]],
    ["/pricing", ["pricing"]], ["/pricing/costs", ["pricing"]], ["/pricing/simulator", ["pricing"]],
    ["/help", ["help"]], ["/help/pricing", ["help"]],
    ["/express/contracted-routes", ["operations", "express", "routes"]],
    ["/express/contracted-routes/42", ["operations", "express", "routes"]],
    ["/express/subcontracting", ["operations", "express", "subcontracting"]],
    ["/digital/opportunities", ["operations", "digital"]],
    ["/digital/opportunities/42", ["operations", "digital"]],
    ["/digital/contracts", ["operations", "digital"]],
  ]) {
    assert.deepEqual(activeGroups(nav, pathname), expected, pathname);
  }
  assert.deepEqual(activeGroups(nav, "/unknown"), []);
});

test("current links respect path boundaries and do not mark the dashboard on other pages", () => {
  assert.equal(matchesPath("/", "/"), true);
  assert.equal(matchesPath("/orders/42", "/"), false);
  assert.equal(matchesPath("/clients/42", "/clients"), true);
  assert.equal(matchesPath("/clients-extra", "/clients"), false);
  assert.equal(matchesPath("/orders/42", "/orders/new"), false);
  assert.equal(matchesPath("/pricing/costs", "/pricing"), true);
  assert.equal(matchesPath("/pricing", "/pricing/costs"), false);
  assert.equal(matchesPath("/helpful", "/help"), false);
});

test("the most specific link wins inside a group", () => {
  const items = nav[3].items;
  assert.equal(activeItem(items, "/pricing"), "/pricing");
  assert.equal(activeItem(items, "/pricing/costs"), "/pricing/costs");
  assert.equal(activeItem(items, "/pricing/audit"), "/pricing");
  assert.equal(activeItem(items, "/clients"), undefined);
  assert.equal(activeItem(nav[4].items, "/help"), undefined);
});

test("Help is a direct link without submenu items", () => {
  const help = nav.find((group) => group.id === "help");
  assert.equal(help.href, "/help");
  assert.deepEqual(help.items, []);
  assert.deepEqual(activeGroups([help], "/help"), ["help"]);
  assert.deepEqual(activeGroups([help], "/helpful"), []);
});
