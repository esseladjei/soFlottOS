"use client";

import Link from "next/link";
import { useAppContent } from "@/i18n/locale-provider";
import { cn } from "@/lib/utils";

export function AuthNavigation({ current }: { current: "login" | "register" }) {
  const t = useAppContent().auth.portal;

  return (
    <nav aria-label={t.title} className="mb-6 grid grid-cols-2 rounded-xl bg-stone-100 p-1">
      {([
        ["login", t.signIn],
        ["register", t.createAccount],
      ] as const).map(([page, label]) => (
        <Link
          aria-current={current === page ? "page" : undefined}
          className={cn(
            "flex min-h-12 items-center justify-center rounded-lg px-3 py-2 text-center text-sm font-bold focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700",
            current === page ? "bg-white text-stone-950 shadow-sm" : "text-stone-600 hover:text-stone-950",
          )}
          href={`/${page}`}
          key={page}
        >
          {label}
        </Link>
      ))}
    </nav>
  );
}
