export interface NavItem {
  href: string;
  label: string;
}

export interface NavGroup {
  id: "operations" | "express" | "digital" | "people" | "billing" | "pricing" | "help" | "routes" | "subcontracting" | "deliveries";
  label: string;
  items: NavItem[];
  href?: string;
  paths?: string[];
  groups?: NavGroup[];
  emptyMessage?: string;
}

export function matchesPath(pathname: string, href: string): boolean {
  return pathname === href || (href !== "/" && pathname.startsWith(`${href}/`));
}

export function activeGroups(nav: NavGroup[], pathname: string): string[] {
  for (const group of nav) {
    const children = activeGroups(group.groups ?? [], pathname);
    if (children.length > 0) return [group.id, ...children];
    if ((group.href && matchesPath(pathname, group.href)) ||
        group.items.some((item) => matchesPath(pathname, item.href)) ||
        group.paths?.some((path) => matchesPath(pathname, path))) return [group.id];
  }
  return [];
}

/** The most specific link of a group that matches the current path (so "/pricing" is not active on "/pricing/costs"). */
export function activeItem(items: NavItem[], pathname: string): string | undefined {
  return items
    .filter((item) => matchesPath(pathname, item.href))
    .sort((a, b) => b.href.length - a.href.length)[0]?.href;
}
