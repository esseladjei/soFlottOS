import { ArrowRight, MapPin } from "lucide-react";
import Link from "next/link";
import { Section } from "@/features/marketing/components/section";
import type { Locale } from "@/i18n/config";
import { localePath } from "@/i18n/routes";

const copy = {
  de: {
    heading: "Augsburg, Mering, München und Umgebung",
    description: "Unser Schwerpunkt liegt in dieser Region in Bayern. Für Strecken außerhalb der Region fragen Sie uns bitte an.",
    mapLabel: "Schematische Karte mit Augsburg, Mering und München in Bayern",
    bavaria: "Bayern",
    munich: "München",
    caption: "Schematische Darstellung; Linien sind keine tatsächlichen Fahrtrouten und zeigen keine feste Gebietsgrenze. Verfügbarkeit auf Anfrage.",
    areas: "Mehr zu unseren Einsatzgebieten",
    quote: "Strecke anfragen",
  },
  en: {
    heading: "Augsburg, Mering, Munich and surrounding areas",
    description: "Our focus is this region of Bavaria. For routes outside the area, please contact us.",
    mapLabel: "Schematic map showing Augsburg, Mering and Munich in Bavaria",
    bavaria: "Bavaria",
    munich: "Munich",
    caption: "Illustrative map; lines are not actual driving routes or a fixed service boundary. Availability on request.",
    areas: "Explore our service areas",
    quote: "Check your route",
  },
} satisfies Record<Locale, Record<string, string>>;

export function ServiceAreaMap({ locale, isServiceAreaPage }: { locale: Locale; isServiceAreaPage: boolean }) {
  const t = copy[locale];

  return (
    <Section className="bg-white" labelledBy="service-area-map-title">
      <div className="grid items-center gap-8 lg:grid-cols-[0.8fr_1.2fr] lg:gap-16">
        <div>
          <p className="flex items-center gap-2 text-sm font-bold text-orange-700">
            <MapPin aria-hidden className="size-4" />
            {t.bavaria}
          </p>
          <h2 className="mt-3 max-w-lg font-[family-name:var(--font-display)] text-3xl font-extrabold tracking-tight text-stone-950" id="service-area-map-title">{t.heading}</h2>
          <p className="mt-4 max-w-md text-base leading-7 text-stone-600">{t.description}</p>
          <Link className="mt-6 inline-flex min-h-11 items-center gap-2 rounded-lg text-sm font-bold text-orange-700 underline-offset-4 hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700 focus-visible:ring-offset-4" href={localePath(locale, isServiceAreaPage ? "express/request-a-quote" : "express/service-areas")}>
            {isServiceAreaPage ? t.quote : t.areas}
            <ArrowRight aria-hidden className="size-4" />
          </Link>
        </div>
        <figure>
          <svg aria-label={t.mapLabel} className="block h-auto w-full rounded-2xl border border-stone-200 bg-stone-50" role="img" viewBox="0 0 560 310" xmlns="http://www.w3.org/2000/svg">
            <defs>
              <pattern height="40" id="service-area-grid" patternUnits="userSpaceOnUse" width="40">
                <path d="M 40 0 L 0 0 0 40" fill="none" stroke="#e7e5e4" strokeWidth="1" />
              </pattern>
            </defs>
            <rect fill="url(#service-area-grid)" height="310" width="560" />
            <ellipse cx="245" cy="145" fill="#fed7aa" fillOpacity="0.35" rx="220" ry="100" stroke="#ea580c" strokeDasharray="8 8" strokeOpacity="0.5" strokeWidth="2" transform="rotate(26 245 145)" />
            <g aria-hidden="true" fill="none" stroke="#c2410c" strokeDasharray="5 7" strokeLinecap="round" strokeOpacity="0.55" strokeWidth="2.5">
              <path d="M92 68 C100 95 116 113 130 138 S300 130 400 222" />
              <path d="M92 68 C150 38 244 55 306 99" />
              <path d="M130 138 C105 175 103 212 140 244" />
              <path d="M400 222 C444 202 474 178 487 145" />
            </g>
            <text fill="#78716c" fontSize="16" fontWeight="600" x="30" y="285">{t.bavaria}</text>
            <g aria-hidden="true">
              <g className="service-area-marker">
                <circle className="origin-center motion-safe:animate-ping motion-reduce:hidden [animation-duration:2.5s] [animation-fill-mode:forwards] [animation-iteration-count:1] [transform-box:fill-box]" cx="92" cy="68" fill="#ea580c" fillOpacity="0.35" r="13" />
                <circle cx="92" cy="68" fill="#c2410c" r="10" stroke="#fff" strokeWidth="5" />
              </g>
              <g className="service-area-marker">
                <circle className="origin-center motion-safe:animate-ping motion-reduce:hidden [animation-delay:0.4s] [animation-duration:2.5s] [animation-fill-mode:forwards] [animation-iteration-count:1] [transform-box:fill-box]" cx="130" cy="138" fill="#ea580c" fillOpacity="0.35" r="13" />
                <circle cx="130" cy="138" fill="#c2410c" r="10" stroke="#fff" strokeWidth="5" />
              </g>
              <g className="service-area-marker">
                <circle className="origin-center motion-safe:animate-ping motion-reduce:hidden [animation-delay:0.8s] [animation-duration:2.5s] [animation-fill-mode:forwards] [animation-iteration-count:1] [transform-box:fill-box]" cx="400" cy="222" fill="#ea580c" fillOpacity="0.35" r="13" />
                <circle cx="400" cy="222" fill="#c2410c" r="10" stroke="#fff" strokeWidth="5" />
              </g>
            </g>
            <g fill="#292524" fontFamily="sans-serif" fontSize="21" fontWeight="700">
              <text x="112" y="75">Augsburg</text>
              <text x="150" y="145">Mering</text>
              <text textAnchor="end" x="380" y="229">{t.munich}</text>
            </g>
            <g fill="#78716c" fontFamily="sans-serif" fontSize="14" fontWeight="700" textAnchor="middle">
              <text x="528" y="35">N</text>
              <path d="M 528 44 L 524 53 L 532 53 Z" />
            </g>
          </svg>
          <figcaption className="mt-3 text-xs leading-5 text-stone-500">{t.caption}</figcaption>
        </figure>
      </div>
    </Section>
  );
}
