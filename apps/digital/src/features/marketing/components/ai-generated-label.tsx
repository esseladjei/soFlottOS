import { Sparkles } from "lucide-react";
import type { Locale } from "@/i18n/config";

export function AiGeneratedLabel({
  locale,
  division,
}: {
  locale: Locale;
  division: "corporate" | "express" | "digital";
}) {
  const accent = division === "express" ? "text-orange-300" : division === "digital" ? "text-sky-300" : "text-white";

  return (
    <span className="absolute bottom-3 right-3 z-10 inline-flex items-center gap-1.5 rounded-full border border-white/20 bg-slate-950/75 px-3 py-1.5 text-[11px] font-semibold leading-none text-white shadow-lg backdrop-blur-md">
      <Sparkles aria-hidden className={`size-3 ${accent}`} />
      {locale === "de" ? "KI-generiert" : "AI-generated"}
    </span>
  );
}
