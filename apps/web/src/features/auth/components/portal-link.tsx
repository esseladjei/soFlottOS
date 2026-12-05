"use client";

import type { ComponentProps } from "react";
import type { Locale } from "@/i18n/config";
import { rememberLocale } from "@/i18n/locale-provider";

type PortalLinkProps = Omit<ComponentProps<"a">, "href"> & {
  href: "/login" | "/register";
  locale: Locale;
};

export function PortalLink({ href, locale, onClick, ...props }: PortalLinkProps) {
  // A full navigation reads the chosen locale before rendering the portal shell.
  return (
    <a
      {...props}
      href={`${href}?locale=${locale}`}
      onClick={(event) => {
        rememberLocale(locale);
        onClick?.(event);
      }}
    />
  );
}
