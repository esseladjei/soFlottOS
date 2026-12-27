import { ArrowRight, ArrowUpRight, Globe2, Quote, Server } from "lucide-react";
import Link from "next/link";
import type { MarketingContent } from "@/content/marketing/types";
import { Breadcrumb } from "@/features/marketing/components/breadcrumb";
import type { Locale } from "@/i18n/config";
import { localePath, type MarketingPage } from "@/i18n/routes";

const testimonials = [
  {
    client: "KOADEL Group",
    project: { en: "Doiyen Telemedicine Platform", de: "Doiyen-Telemedizinplattform" },
    url: "https://www.doiyen.com/",
    linkLabel: { en: "Visit Doiyen", de: "Doiyen besuchen" },
    quote: {
      en: "We appreciated the technical expertise, commitment to quality and focus on delivering a reliable solution aligned with our business requirements.",
      de: "Wir schätzten die technische Expertise, das Engagement für Qualität und den Fokus darauf, eine zuverlässige Lösung zu liefern, die unseren geschäftlichen Anforderungen entsprach.",
    },
    paragraphs: {
      en: [
        "We engaged soFlott Digital to develop our Doiyen telemedicine platform, delivering a comprehensive solution covering patient and healthcare provider management, appointment scheduling, payment integration and administrative operations.",
        "The project resulted in a scalable, production-ready platform with a well-structured backend, intuitive user interfaces and integrated cloud services. We appreciated the technical expertise, commitment to quality and focus on delivering a reliable solution aligned with our business requirements.",
      ],
      de: [
        "Wir haben soFlott Digital mit der Entwicklung unserer Telemedizinplattform Doiyen beauftragt. Die umfassende Lösung umfasst die Verwaltung von Patienten und Gesundheitsdienstleistern, Terminplanung, Zahlungsintegration und administrative Abläufe.",
        "Das Projekt führte zu einer skalierbaren, produktionsreifen Plattform mit einem gut strukturierten Backend, intuitiven Benutzeroberflächen und integrierten Cloud-Diensten. Wir schätzten die technische Expertise, das Engagement für Qualität und den Fokus darauf, eine zuverlässige Lösung zu liefern, die unseren geschäftlichen Anforderungen entsprach.",
      ],
    },
  },
  {
    client: "Seapanda Interactive",
    project: { en: "CRM Web Application", de: "CRM-Webanwendung" },
    url: "https://seapandainteractive.com/",
    linkLabel: { en: "Visit Seapanda Interactive", de: "Seapanda Interactive besuchen" },
    quote: {
      en: "The collaboration contributed to delivering a maintainable, responsive frontend that met our project requirements.",
      de: "Die Zusammenarbeit trug dazu bei, ein wartbares, responsives Frontend bereitzustellen, das unsere Projektanforderungen erfüllte.",
    },
    paragraphs: {
      en: [
        "soFlott Digital supported Seapanda Interactive with frontend development for its CRM web application, collaborating to turn design specifications and business requirements into a responsive, user-friendly application.",
        "The work included React and TypeScript development and API integration, with a focus on code quality, maintainability and application reliability.",
      ],
      de: [
        "soFlott Digital unterstützte Seapanda Interactive bei der Frontend-Entwicklung für seine CRM-Webanwendung. Gemeinsam wurden Designvorgaben und Geschäftsanforderungen in eine responsive, benutzerfreundliche Anwendung umgesetzt.",
        "Die Arbeit umfasste die Entwicklung mit React und TypeScript sowie die API-Integration. Im Mittelpunkt standen Codequalität, Wartbarkeit und Zuverlässigkeit der Anwendung.",
      ],
    },
  },
] as const;

const copy = {
  en: {
    context: "The projects behind the words",
    newTab: "(opens in a new tab)",
    ownProject: "Our in-house project",
    ownTitle: "The engineering behind soFlottOS.",
    ownIntro: "From a delivery booking to the final invoice, soFlottOS supports the work behind soFlott Express.",
    apiTitle: "The API",
    apiText: "Built with ASP.NET Core, the API supports bookings, dispatch, proof of delivery and invoicing.",
    webTitle: "The website and applications",
    webText: "The Next.js website introduces our services, while dedicated applications support customers, drivers and operations.",
    ownClosing: "Designed and built in-house by soFlott Digital, with a close understanding of the business it serves.",
    ctaTitle: "Have a project in mind?",
    ctaText: "Tell us what you are working on and where you need support.",
    cta: "Discuss your project",
  },
  de: {
    context: "Die Projekte hinter den Worten",
    newTab: "(öffnet sich in einem neuen Tab)",
    translationNote: "Aus dem Englischen übersetzt",
    ownProject: "Unser eigenes Projekt",
    ownTitle: "Die Technik hinter soFlottOS.",
    ownIntro: "Von der Lieferbuchung bis zur Rechnung unterstützt soFlottOS die Abläufe bei soFlott Express.",
    apiTitle: "Die API",
    apiText: "Die ASP.NET-Core-API unterstützt Buchungen, Disposition, Zustellnachweise und Rechnungsstellung.",
    webTitle: "Die Website und Anwendungen",
    webText: "Die Next.js-Website stellt unsere Leistungen vor. Eigene Anwendungen unterstützen Kunden, Fahrer und die Verwaltung.",
    ownClosing: "Von soFlott Digital intern konzipiert und entwickelt, mit einem genauen Verständnis für den eigenen Betrieb.",
    ctaTitle: "Sie haben ein Projekt vor Augen?",
    ctaText: "Erzählen Sie uns, woran Sie arbeiten und wobei Sie Unterstützung brauchen.",
    cta: "Projekt besprechen",
  },
} as const;

export function TestimonialsPage({
  content, locale, trail,
}: {
  content: MarketingContent;
  locale: Locale;
  trail: { page: MarketingPage; label: string }[];
}) {
  const hero = content.pages["digital/testimonials"].hero;
  const t = copy[locale];

  return (
    <>
      <section aria-labelledby="testimonials-title" className="overflow-hidden bg-slate-50">
        <div className="mx-auto max-w-7xl px-5 pb-16 pt-8 sm:px-8 md:pb-24 md:pt-10">
          <Breadcrumb items={trail} label={content.common.breadcrumbLabel} locale={locale} />
          <div className="landing-hero-content mt-14 grid gap-6 lg:grid-cols-[1.2fr_.8fr] lg:items-end lg:gap-16">
            <h1 className="max-w-3xl text-balance font-[family-name:var(--font-display)] text-5xl font-bold leading-[1.06] tracking-[-0.04em] text-slate-950 sm:text-6xl lg:text-7xl" id="testimonials-title">{hero.title}</h1>
            <div className="max-w-lg lg:pb-1">
              <div aria-hidden className="mb-5 h-1 w-12 rounded-full bg-sky-700" />
              <p className="text-lg leading-8 text-slate-600">{hero.intro}</p>
            </div>
          </div>
        </div>
      </section>

      <section aria-label={t.context} className="bg-white py-16 sm:py-20">
        <div className="mx-auto max-w-6xl space-y-16 px-5 sm:space-y-20 sm:px-8">
          {testimonials.map((testimonial, index) => (
            <article aria-labelledby={`testimonial-${index}`} className="grid gap-6 lg:grid-cols-[.9fr_1fr] lg:items-center lg:gap-12" key={testimonial.client}>
              <div className={`relative overflow-hidden rounded-3xl p-6 sm:p-8 ${index === 0 ? "bg-slate-950 text-white" : "bg-sky-100 text-slate-950"}`}>
                <Quote aria-hidden className={`size-7 ${index === 0 ? "text-sky-300" : "text-sky-700"}`} fill="currentColor" strokeWidth={0} />
                <blockquote className="mt-6">
                  <p className="max-w-2xl text-balance font-[family-name:var(--font-display)] text-xl font-semibold leading-snug tracking-tight sm:text-2xl">“{testimonial.quote[locale]}”</p>
                </blockquote>
                {locale === "de" ? <p className={`mt-3 text-xs ${index === 0 ? "text-slate-300" : "text-slate-700"}`}>{copy.de.translationNote}</p> : null}
                <div className={`mt-7 border-t pt-5 ${index === 0 ? "border-slate-700" : "border-sky-200"}`}>
                  <h2 className="font-bold" id={`testimonial-${index}`}>{testimonial.client}</h2>
                  <p className={`mt-1 text-sm ${index === 0 ? "text-slate-300" : "text-slate-700"}`}>{testimonial.project[locale]}</p>
                </div>
              </div>
              <div className="max-w-xl space-y-5 text-base leading-8 text-slate-700">
                {testimonial.paragraphs[locale].map((paragraph) => <p key={paragraph}>{paragraph}</p>)}
                <a className="inline-flex items-center gap-2 rounded-sm text-sm font-bold text-sky-700 hover:text-sky-800 hover:underline focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-sky-700" href={testimonial.url} lang={locale} target="_blank" rel="noopener noreferrer">
                  {testimonial.linkLabel[locale]}<span className="sr-only"> {t.newTab}</span><ArrowUpRight aria-hidden className="size-4" />
                </a>
              </div>
            </article>
          ))}
        </div>
      </section>

      <section aria-labelledby="own-project-title" className="bg-slate-950 py-16 text-white sm:py-24">
        <div className="mx-auto grid max-w-7xl gap-10 px-5 sm:px-8 lg:grid-cols-[1fr_1fr] lg:gap-20">
          <div className="max-w-xl">
            <p className="text-sm font-semibold text-sky-300">{t.ownProject}</p>
            <h2 className="mt-4 text-balance font-[family-name:var(--font-display)] text-3xl font-bold tracking-tight sm:text-4xl" id="own-project-title">{t.ownTitle}</h2>
            <p className="mt-5 text-lg leading-8 text-slate-300">{t.ownIntro}</p>
          </div>
          <div>
            <div className="grid gap-8 sm:grid-cols-2">
              <div>
                <Server aria-hidden className="size-6 text-sky-300" strokeWidth={1.6} />
                <h3 className="mt-4 text-lg font-bold">{t.apiTitle}</h3>
                <p className="mt-2 text-sm leading-7 text-slate-300">{t.apiText}</p>
              </div>
              <div>
                <Globe2 aria-hidden className="size-6 text-sky-300" strokeWidth={1.6} />
                <h3 className="mt-4 text-lg font-bold">{t.webTitle}</h3>
                <p className="mt-2 text-sm leading-7 text-slate-300">{t.webText}</p>
              </div>
            </div>
            <p className="mt-8 border-t border-slate-700 pt-6 text-sm leading-7 text-slate-300">{t.ownClosing}</p>
          </div>
        </div>
      </section>

      <section aria-labelledby="testimonials-cta" className="bg-sky-50 py-16 sm:py-20">
        <div className="mx-auto flex max-w-7xl flex-col gap-7 px-5 sm:px-8 md:flex-row md:items-end md:justify-between">
          <div className="max-w-2xl">
            <h2 className="text-3xl font-bold tracking-tight text-slate-950 sm:text-4xl" id="testimonials-cta">{t.ctaTitle}</h2>
            <p className="mt-4 text-base leading-7 text-slate-700">{t.ctaText}</p>
          </div>
          <Link className="inline-flex min-h-12 w-fit shrink-0 items-center gap-3 rounded-lg bg-sky-700 px-6 text-sm font-bold text-white hover:bg-sky-800 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700 focus-visible:ring-offset-2" href={localePath(locale, "digital/request-a-proposal")}>
            {t.cta}<ArrowRight aria-hidden className="size-4 motion-safe:transition-transform motion-safe:duration-300" />
          </Link>
        </div>
      </section>
    </>
  );
}
