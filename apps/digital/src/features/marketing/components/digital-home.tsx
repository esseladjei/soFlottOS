import { AppWindow, ArrowDown, ArrowRight, Boxes, Braces, Cable, Compass, Database, Globe2, Layers3, LifeBuoy, UsersRound } from "lucide-react";
import Image from "next/image";
import Link from "next/link";
import type { MarketingContent } from "@/content/marketing/types";
import { DigitalCapabilities } from "@/features/marketing/components/digital-capabilities";
import { AiGeneratedLabel } from "@/features/marketing/components/ai-generated-label";
import type { Locale } from "@/i18n/config";
import { localePath } from "@/i18n/routes";
import collaboration from "../../../../public/images/digital/hero/digital_dashboard.png";
import engineering from "../../../../public/images/digital/hero/digital-engineering.webp";
import maintenance from "../../../../public/images/digital/hero/digital-maintenance.png";

const icons = [Compass, Braces, Cable, Layers3, Boxes, LifeBuoy];
const diagramIcons = [UsersRound, AppWindow, Database];

const copy = {
  en: {
    secondary: "Explore our services",
    diagramTitle: "Connected by design",
    diagram: ["Your people", "Your applications", "Your systems"],
    servicesTitle: "The right expertise for the work in front of you.",
    servicesIntro: "Plan a new product, connect existing tools or make an application easier to maintain. Start where your business needs help.",
    serviceLink: "Explore service",
    featuredTitle: "From first build to ongoing care.",
    approachTitle: "Good software starts with understanding the problem.",
    approachIntro: "A useful solution begins with the people, processes and systems it needs to serve. We work from that context towards an agreed scope and a practical implementation.",
    steps: [
      { title: "Understand", text: "We discuss your goals, current systems and the constraints that matter." },
      { title: "Define", text: "Together, we shape the scope, priorities and a suitable way to work." },
      { title: "Build and improve", text: "We implement the agreed work and plan for what comes next." },
    ],
    experienceTitle: "Engineering informed by real operations.",
    experienceText: "We have built software for soFlott's own courier operation, including web applications, an API, driver workflows and invoicing. That experience informs how we think about software used in day-to-day business.",
    engagementTitle: "Work together in a way that fits.",
    engagementIntro: "We work with businesses and independent contractors on technical questions, defined projects and engineering capacity. Scope, delivery and commercial terms are agreed for each engagement.",
    pricingTitle: "Pricing shaped around your work",
    pricingIntro: "Your requirements, project scope and the way we work together determine the final price. We discuss the details before agreeing on an engagement.",
    pricingVat: "Prices exclude VAT, which will be added where applicable. VAT treatment depends on your location and circumstances.",
    pricingCta: "Discuss your project",
    marketsTitle: "Working across borders",
    marketsText: "Based in Germany, soFlott Digital welcomes enquiries from businesses in the United States, Ireland, the United Arab Emirates, including Dubai and Abu Dhabi, the UK and other countries. International projects can be delivered remotely in English.",
    faqTitle: "Working with soFlott Digital",
    faqs: [
      { question: "Can international businesses work with soFlott Digital remotely?", answer: "Yes. We welcome enquiries from organisations in the United States, Ireland, the UAE, Germany and elsewhere. International projects can be delivered remotely in English; the working arrangement is agreed for each engagement." },
      { question: "What software services does soFlott Digital offer?", answer: "soFlott Digital offers custom software development, IT consulting, API and systems integration, application modernisation, contract software engineering, and support and maintenance." },
      { question: "How do we start a software project?", answer: "Send us an enquiry describing your goals, existing systems and the support you need. We will discuss the scope and a suitable engagement before work begins." },
    ],
    engagements: [
      { title: "Hourly engagement", price: "Typical rate: €100 / hour", text: "For consulting, technical support and smaller development tasks. Rates are agreed based on your requirements and the scope of work. Small, well-defined tasks can also be quoted individually." },
      { title: "Project-based engagement", price: "Custom quotation", text: "For defined software development, integration and modernisation projects." },
      { title: "Long-term contracts", price: "Individual agreement", text: "For ongoing engineering support, maintenance and dedicated development capacity. Terms are agreed for each engagement." },
    ],
    finalTitle: "Have a project in mind?",
    finalText: "Tell us what you are working on and where you need support. We will discuss the next steps with you.",
  },
  de: {
    secondary: "Leistungen entdecken",
    diagramTitle: "Zusammen gedacht",
    diagram: ["Ihre Mitarbeitenden", "Ihre Anwendungen", "Ihre Systeme"],
    servicesTitle: "Die passende Expertise für Ihre Aufgabe.",
    servicesIntro: "Ein neues Produkt planen, bestehende Werkzeuge verbinden oder eine Anwendung wartbarer machen: Wir setzen dort an, wo Ihr Unternehmen Unterstützung braucht.",
    serviceLink: "Leistung ansehen",
    featuredTitle: "Von der Entwicklung bis zur laufenden Betreuung.",
    approachTitle: "Gute Software beginnt mit dem Verständnis der Aufgabe.",
    approachIntro: "Eine sinnvolle Lösung berücksichtigt die Menschen, Prozesse und Systeme, für die sie eingesetzt wird. Darauf aufbauend vereinbaren wir den Umfang und einen praktikablen Weg zur Umsetzung.",
    steps: [
      { title: "Verstehen", text: "Wir besprechen Ihre Ziele, bestehende Systeme und wichtige Rahmenbedingungen." },
      { title: "Planen", text: "Gemeinsam definieren wir Umfang, Prioritäten und die passende Zusammenarbeit." },
      { title: "Umsetzen und weiterentwickeln", text: "Wir setzen die vereinbarten Aufgaben um und planen die nächsten Schritte." },
    ],
    experienceTitle: "Engineering mit Blick auf den echten Betrieb.",
    experienceText: "Für den eigenen Kurierbetrieb hat soFlott Software entwickelt: Webanwendungen, eine API, Fahrerabläufe und Rechnungsstellung. Diese Erfahrung prägt unseren Blick auf Software im Unternehmensalltag.",
    engagementTitle: "Zusammenarbeit, die zu Ihrem Vorhaben passt.",
    engagementIntro: "Wir unterstützen Unternehmen und selbstständige Auftragnehmer bei technischen Fragen, konkreten Projekten und zusätzlichem Engineering-Bedarf. Umfang und Konditionen vereinbaren wir für jeden Einsatz.",
    pricingTitle: "Preise passend zu Ihrem Vorhaben",
    pricingIntro: "Ihre Anforderungen, der Projektumfang und die Art der Zusammenarbeit bestimmen den endgültigen Preis. Die Einzelheiten besprechen wir vor einer Vereinbarung.",
    pricingVat: "Die Preise verstehen sich zuzüglich Umsatzsteuer, sofern diese anfällt. Die steuerliche Behandlung hängt von Ihrem Standort und Ihren Umständen ab.",
    pricingCta: "Projekt besprechen",
    marketsTitle: "Zusammenarbeit über Grenzen hinweg",
    marketsText: "Von Deutschland aus freut sich soFlott Digital über Anfragen aus den USA, Irland, den Vereinigten Arabischen Emiraten, darunter Dubai und Abu Dhabi, Großbritannien und anderen Ländern. Internationale Projekte können wir remote auf Englisch betreuen.",
    faqTitle: "Zusammenarbeit mit soFlott Digital",
    faqs: [
      { question: "Können internationale Unternehmen remote mit soFlott Digital zusammenarbeiten?", answer: "Ja. Wir freuen uns über Anfragen von Unternehmen aus den USA, Irland, den VAE, Deutschland und anderen Ländern. Internationale Projekte können remote auf Englisch stattfinden; die Zusammenarbeit wird für jeden Einsatz vereinbart." },
      { question: "Welche Softwareleistungen bietet soFlott Digital an?", answer: "soFlott Digital bietet individuelle Softwareentwicklung, IT-Beratung, API- und Systemintegration, Anwendungsmodernisierung, Software-Engineering auf Vertragsbasis sowie Support und Wartung." },
      { question: "Wie beginnen wir ein Softwareprojekt?", answer: "Senden Sie uns eine Anfrage mit Ihren Zielen, bestehenden Systemen und dem gewünschten Unterstützungsbedarf. Vor Beginn besprechen wir den Umfang und eine passende Zusammenarbeit." },
    ],
    engagements: [
      { title: "Stundenbasierte Zusammenarbeit", price: "Üblicher Stundensatz: 100 € / Stunde", text: "Für Beratung, technischen Support und kleinere Entwicklungsaufgaben. Den Stundensatz vereinbaren wir anhand Ihrer Anforderungen und des Arbeitsumfangs. Kleine, klar definierte Aufgaben können wir auch individuell anbieten." },
      { title: "Projektbasierte Zusammenarbeit", price: "Individuelles Angebot", text: "Für klar definierte Projekte in Softwareentwicklung, Integration und Modernisierung." },
      { title: "Langfristige Zusammenarbeit", price: "Individuelle Vereinbarung", text: "Für laufende Engineering-Unterstützung, Wartung und feste Entwicklungskapazitäten. Die Konditionen vereinbaren wir für jeden Einsatz." },
    ],
    finalTitle: "Sie haben ein Projekt vor Augen?",
    finalText: "Erzählen Sie uns, woran Sie arbeiten und wobei Sie Unterstützung brauchen. Wir besprechen gemeinsam die nächsten Schritte.",
  },
} satisfies Record<Locale, {
  secondary: string;
  diagramTitle: string; diagram: string[];
  servicesTitle: string; servicesIntro: string; serviceLink: string; featuredTitle: string;
  approachTitle: string; approachIntro: string; steps: { title: string; text: string }[];
  experienceTitle: string; experienceText: string;
  engagementTitle: string; engagementIntro: string;
  pricingTitle: string; pricingIntro: string; pricingVat: string; pricingCta: string;
  marketsTitle: string; marketsText: string; engagements: { title: string; price: string; text: string }[];
  faqTitle: string; faqs: { question: string; answer: string }[];
  finalTitle: string; finalText: string;
}>;

export function DigitalHome({ locale, content }: { locale: Locale; content: MarketingContent }) {
  const t = copy[locale];
  const hero = content.pages.digital.hero;
  if (!hero.primaryCta) throw new Error("Digital homepage primary action is missing from the marketing content.");
  const services = content.pages.digital.blocks.find((block) => block.kind === "links");
  if (!services || services.kind !== "links") throw new Error("Digital service links are missing from the marketing content.");

  return (
    <>
      <section className="overflow-hidden bg-[radial-gradient(ellipse_at_85%_12%,var(--color-sky-100),transparent_48%),linear-gradient(145deg,var(--color-white),var(--color-slate-50)_65%,var(--color-sky-50))]" aria-labelledby="digital-home-title">
        <div className="mx-auto grid max-w-7xl items-center gap-14 px-5 py-20 sm:px-8 lg:grid-cols-[1.05fr_.95fr] lg:gap-20 lg:py-28">
          <div>
            <p className="flex items-center gap-3 text-sm font-bold text-sky-700"><span className="h-px w-8 bg-sky-700" />{hero.descriptor}</p>
            <h1 id="digital-home-title" className="mt-7 max-w-3xl text-balance font-[family-name:var(--font-display)] text-5xl font-bold leading-[1.06] tracking-[-0.04em] text-slate-950 sm:text-6xl lg:text-7xl">{hero.title}</h1>
            <p className="mt-7 max-w-xl text-lg leading-8 text-slate-600">{hero.intro}</p>
            <div className="mt-9 flex flex-wrap items-center gap-x-7 gap-y-4">
              <Link className="inline-flex min-h-12 items-center gap-3 rounded-lg bg-sky-700 px-6 text-sm font-bold text-white hover:bg-sky-800 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700 focus-visible:ring-offset-2" href={localePath(locale, "digital/request-a-proposal")}>{hero.primaryCta.label}<ArrowRight aria-hidden className="size-4" /></Link>
              <a className="inline-flex min-h-12 items-center gap-2 text-sm font-bold text-slate-800 hover:text-sky-700 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700" href="#services">{t.secondary}<ArrowDown aria-hidden className="size-4" /></a>
            </div>
          </div>
          <div className="landing-hero-artwork rounded-[2rem] bg-gradient-to-br from-sky-200 via-sky-50 to-white p-3 shadow-xl shadow-sky-900/10 sm:p-4">
            <div className="relative overflow-hidden rounded-[1.4rem] bg-slate-200">
              <Image alt="" className="block h-auto w-full" src={collaboration} priority sizes="(min-width: 1024px) 45vw, 100vw" />
              <AiGeneratedLabel division="digital" locale={locale}/>
            </div>
            <div className="px-2 pb-2 pt-5 sm:px-4">
              <p className="flex items-center gap-2 font-[family-name:var(--font-display)] text-sm font-bold text-slate-900"><Cable aria-hidden className="size-4 text-sky-700" />{t.diagramTitle}</p>
              <ul className="relative mt-5 grid grid-cols-3 gap-2 before:absolute before:left-[16%] before:right-[16%] before:top-5 before:h-px before:bg-sky-200">
                {t.diagram.map((label, index) => {
                  const Icon = diagramIcons[index];
                  return <li className="relative flex min-w-0 flex-col items-center gap-2 text-center text-xs font-medium leading-4 text-slate-700 sm:text-sm" key={label}><span className="grid size-10 place-items-center rounded-xl border border-sky-200 bg-white text-sky-700 shadow-sm"><Icon aria-hidden className="size-5" strokeWidth={1.6} /></span>{label}</li>;
                })}
              </ul>
            </div>
          </div>
        </div>
      </section>

      <section id="services" aria-labelledby="services-title" className="scroll-mt-24 bg-white py-20 sm:py-28">
        <div className="mx-auto max-w-7xl px-5 sm:px-8">
          <div className="grid gap-5 md:grid-cols-2 md:items-end md:gap-16"><h2 id="services-title" className="max-w-2xl font-[family-name:var(--font-display)] text-3xl font-bold tracking-tight text-slate-950 sm:text-4xl">{t.servicesTitle}</h2><p className="max-w-xl text-base leading-7 text-slate-600">{t.servicesIntro}</p></div>
          <ul className="mt-12 grid border-t border-slate-200 md:grid-cols-2 lg:grid-cols-3">
            {services.items.map((service, index) => {
              const Icon = icons[index];
              return <li className="border-b border-slate-200" key={service.page}><Link className="group flex h-full flex-col gap-5 py-8 pr-8 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700" href={localePath(locale, service.page)}><Icon aria-hidden className="size-6 text-sky-700" strokeWidth={1.6} /><div><h3 className="font-[family-name:var(--font-display)] text-xl font-bold text-slate-950">{service.title}</h3><p className="mt-3 max-w-sm text-sm leading-6 text-slate-600">{service.description}</p></div><span className="mt-auto inline-flex items-center gap-2 text-sm font-bold text-sky-700 group-hover:text-sky-800">{t.serviceLink}<ArrowRight aria-hidden className="size-4" /></span></Link></li>;
            })}
          </ul>
          <div className="mt-16">
            <h3 className="font-[family-name:var(--font-display)] text-2xl font-bold tracking-tight text-slate-950">{t.featuredTitle}</h3>
            <div className="mt-6 grid gap-5 md:grid-cols-2">
              {([
                { page: "digital/software-development", image: engineering },
                { page: "digital/support-and-maintenance", image: maintenance },
              ] as const).map(({ page, image }) => (
                <Link
                  className="group overflow-hidden rounded-2xl border border-sky-100 bg-slate-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700 focus-visible:ring-offset-2"
                  href={localePath(locale, page)}
                  key={page}
                >
                  <div className="relative aspect-[16/9] overflow-hidden bg-slate-200">
                    <Image
                      alt=""
                      className="h-full w-full object-cover motion-safe:transition-transform motion-safe:duration-500 motion-safe:ease-out motion-safe:group-hover:scale-[1.035] motion-safe:group-focus-visible:scale-[1.035]"
                      sizes="(min-width: 768px) 50vw, 100vw"
                      src={image}
                    />
                    <AiGeneratedLabel division="digital" locale={locale}/>
                  </div>
                  <div className="flex items-center justify-between gap-4 bg-gradient-to-r from-white to-sky-50 px-6 py-5">
                    <span className="font-[family-name:var(--font-display)] text-lg font-bold text-slate-950">{content.pages[page].label}</span>
                    <ArrowRight aria-hidden className="size-5 shrink-0 text-sky-700 motion-safe:transition-transform motion-safe:duration-300 motion-safe:group-hover:translate-x-1 motion-safe:group-focus-visible:translate-x-1" />
                  </div>
                </Link>
              ))}
            </div>
          </div>
        </div>
      </section>

      <DigitalCapabilities locale={locale} />

      <section id="approach" aria-labelledby="approach-title" className="scroll-mt-24 bg-slate-950 py-20 text-white sm:py-28">
        <div className="mx-auto max-w-7xl px-5 sm:px-8">
          <div className="grid gap-6 lg:grid-cols-2 lg:gap-20"><h2 id="approach-title" className="max-w-xl font-[family-name:var(--font-display)] text-3xl font-bold tracking-tight sm:text-4xl">{t.approachTitle}</h2><p className="max-w-xl text-base leading-7 text-slate-300">{t.approachIntro}</p></div>
          <ol className="mt-14 grid gap-8 md:grid-cols-3">{t.steps.map((step, index) => <li className="border-t border-sky-700 pt-6" key={step.title}><span className="text-sm font-bold text-sky-300">{index + 1}</span><h3 className="mt-4 text-xl font-bold">{step.title}</h3><p className="mt-3 max-w-sm text-sm leading-7 text-slate-300">{step.text}</p></li>)}</ol>
          <div className="mt-16 border-t border-slate-700 pt-8 md:grid md:grid-cols-2 md:gap-20"><h3 className="text-xl font-bold">{t.experienceTitle}</h3><p className="mt-3 max-w-xl text-sm leading-7 text-slate-300 md:mt-0">{t.experienceText}</p></div>
        </div>
      </section>

      <section id="engagement" aria-labelledby="engagement-title" className="scroll-mt-24 bg-sky-50 py-20 sm:py-28">
        <div className="mx-auto max-w-7xl px-5 sm:px-8">
          <div className="max-w-2xl"><h2 id="engagement-title" className="font-[family-name:var(--font-display)] text-3xl font-bold tracking-tight text-slate-950 sm:text-4xl">{t.engagementTitle}</h2><p className="mt-5 text-base leading-7 text-slate-600">{t.engagementIntro}</p></div>
          <div className="mt-12 overflow-hidden rounded-3xl border border-sky-100 bg-white">
            <div className="grid gap-4 border-b border-slate-200 px-6 py-8 sm:px-8 lg:grid-cols-2 lg:gap-16">
              <h3 className="font-[family-name:var(--font-display)] text-2xl font-bold tracking-tight text-slate-950">{t.pricingTitle}</h3>
              <p className="max-w-xl text-sm leading-7 text-slate-600">{t.pricingIntro}</p>
            </div>
            <div className="grid md:grid-cols-3">
              {t.engagements.map((item, index) => (
                <article className={`border-b border-slate-200 px-6 py-8 sm:px-8 md:border-b-0 ${index > 0 ? "md:border-l" : ""}`} key={item.title}>
                  <h4 className="text-sm font-bold text-slate-600">{item.title}</h4>
                  <p className="mt-4 font-[family-name:var(--font-display)] text-2xl font-bold tracking-tight text-slate-950">{item.price}</p>
                  <p className="mt-4 max-w-sm text-sm leading-7 text-slate-600">{item.text}</p>
                </article>
              ))}
            </div>
            <div className="flex flex-col gap-5 border-t border-slate-200 bg-slate-50 px-6 py-6 sm:px-8 lg:flex-row lg:items-center lg:justify-between">
              <p className="max-w-2xl text-sm leading-6 text-slate-600">{t.pricingVat}</p>
              <Link className="inline-flex min-h-11 w-fit shrink-0 items-center gap-2 rounded-lg bg-sky-700 px-5 text-sm font-bold text-white hover:bg-sky-800 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700 focus-visible:ring-offset-2" href={localePath(locale, "digital/request-a-proposal")}>{t.pricingCta}<ArrowRight aria-hidden className="size-4" /></Link>
            </div>
          </div>
          <div className="mt-10 flex max-w-3xl items-start gap-4 border-t border-sky-200 pt-8">
            <Globe2 aria-hidden className="mt-0.5 size-5 shrink-0 text-sky-700" />
            <div><h3 className="font-bold text-slate-950">{t.marketsTitle}</h3><p className="mt-2 text-sm leading-7 text-slate-600">{t.marketsText}</p></div>
          </div>
        </div>
      </section>
      <section aria-labelledby="faq-title" className="bg-white py-20 sm:py-24">
        <div className="mx-auto max-w-7xl px-5 sm:px-8">
          <h2 id="faq-title" className="font-[family-name:var(--font-display)] text-3xl font-bold tracking-tight text-slate-950 sm:text-4xl">{t.faqTitle}</h2>
          <div className="mt-8 max-w-3xl divide-y divide-slate-200 border-y border-slate-200">
            {t.faqs.map((faq) => (
              <article className="py-6" key={faq.question}>
                <h3 className="text-lg font-bold text-slate-950">{faq.question}</h3>
                <p className="mt-3 text-base leading-7 text-slate-600">{faq.answer}</p>
              </article>
            ))}
          </div>
        </div>
      </section>
      <section className="bg-white py-20 sm:py-24"><div className="mx-auto flex max-w-7xl flex-col gap-7 px-5 sm:px-8 md:flex-row md:items-end md:justify-between"><div className="max-w-2xl"><h2 className="font-[family-name:var(--font-display)] text-3xl font-bold tracking-tight text-slate-950 sm:text-4xl">{t.finalTitle}</h2><p className="mt-4 text-base leading-7 text-slate-600">{t.finalText}</p></div><Link className="inline-flex min-h-12 w-fit items-center gap-3 rounded-lg bg-sky-700 px-6 text-sm font-bold text-white hover:bg-sky-800 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-sky-700 focus-visible:ring-offset-2" href={localePath(locale, "digital/request-a-proposal")}>{hero.primaryCta.label}<ArrowRight aria-hidden className="size-4" /></Link></div></section>
    </>
  );
}
