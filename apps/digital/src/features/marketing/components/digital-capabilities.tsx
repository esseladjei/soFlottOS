import { Bot, Braces, CloudCog, Database, Network, ShieldCheck } from "lucide-react";
import type { Locale } from "@/i18n/config";

const icons = [Braces, Network, Database, CloudCog, Bot, ShieldCheck];

const copy = {
  en: {
    title: "Technology chosen for the work it needs to do.",
    intro: "From a customer-facing application to the systems behind it, we bring engineering and consulting together around your requirements.",
    stackTitle: "Technologies we work with",
    stackNote: "The right tools depend on your project and existing systems.",
    items: [
      { title: "Full-stack development", text: "Build web applications with React, JavaScript, TypeScript, Node.js, ASP.NET and Python, supported by RESTful APIs." },
      { title: "Architecture & integration", text: "Design connected systems, microservices and distributed applications that can grow with your requirements." },
      { title: "Data & insights", text: "Work with relational and NoSQL databases, and turn operational data into useful visualisations and analytics." },
      { title: "Cloud & delivery", text: "Prepare applications for production with cloud platforms, containers, deployments and CI/CD pipelines." },
      { title: "AI-assisted engineering", text: "Use coding assistants and engineering agents across development, from exploring an approach to reviewing and maintaining code." },
      { title: "AI applications & governance", text: "Build or integrate LLM-powered workflows with retrieval, tool calling, safeguards and human review. Assess model selection, performance, cost and responsible use." },
    ],
  },
  de: {
    title: "Technologie passend zu Ihrer Aufgabe.",
    intro: "Von der Anwendung für Ihre Kundschaft bis zu den Systemen im Hintergrund verbinden wir Entwicklung und Beratung rund um Ihre Anforderungen.",
    stackTitle: "Technologien, mit denen wir arbeiten",
    stackNote: "Die passenden Werkzeuge hängen von Ihrem Projekt und Ihren bestehenden Systemen ab.",
    items: [
      { title: "Full-Stack-Entwicklung", text: "Webanwendungen mit React, JavaScript, TypeScript, Node.js, ASP.NET und Python entwickeln und über REST-APIs anbinden." },
      { title: "Architektur & Integration", text: "Verbundene Systeme, Microservices und verteilte Anwendungen entwerfen, die mit Ihren Anforderungen wachsen können." },
      { title: "Daten & Einblicke", text: "Mit relationalen und NoSQL-Datenbanken arbeiten und Betriebsdaten für Visualisierungen und Analysen nutzbar machen." },
      { title: "Cloud & Bereitstellung", text: "Anwendungen mit Cloud-Plattformen, Containern, Deployments und CI/CD-Pipelines für den Betrieb vorbereiten." },
      { title: "KI-gestützte Entwicklung", text: "Coding-Assistenten und Engineering-Agenten in der Entwicklung einsetzen, von der Lösungsfindung bis zur Prüfung und Wartung von Code." },
      { title: "KI-Anwendungen & Governance", text: "LLM-gestützte Abläufe mit Retrieval, Tool-Aufrufen, Schutzmechanismen und menschlicher Prüfung entwickeln oder integrieren. Modellauswahl, Leistung, Kosten und verantwortungsvollen Einsatz bewerten." },
    ],
  },
} satisfies Record<Locale, {
  title: string;
  intro: string;
  stackTitle: string;
  stackNote: string;
  items: { title: string; text: string }[];
}>;

const technologies = ["React", "JavaScript", "TypeScript", "Node.js", "ASP.NET", "Python", "REST APIs", "SQL", "NoSQL", "CI/CD"];

export function DigitalCapabilities({ locale }: { locale: Locale }) {
  const t = copy[locale];

  return (
    <section id="capabilities" aria-labelledby="capabilities-title" className="scroll-mt-24 bg-slate-50 py-20 sm:py-28">
      <div className="mx-auto max-w-7xl px-5 sm:px-8">
        <div className="grid gap-5 md:grid-cols-2 md:items-end md:gap-16">
          <h2 id="capabilities-title" className="max-w-2xl font-[family-name:var(--font-display)] text-3xl font-bold tracking-tight text-slate-950 sm:text-4xl">{t.title}</h2>
          <p className="max-w-xl text-base leading-7 text-slate-600">{t.intro}</p>
        </div>
        <div className="mt-12 grid gap-12 lg:grid-cols-[minmax(0,1fr)_18rem] lg:gap-16">
          <div className="grid gap-x-10 md:grid-cols-2">
            {t.items.map((item, index) => {
              const Icon = icons[index];
              return (
                <article className="border-t border-slate-200 py-6" key={item.title}>
                  <Icon aria-hidden className="size-6 text-sky-700" strokeWidth={1.6} />
                  <h3 className="mt-4 font-[family-name:var(--font-display)] text-lg font-bold text-slate-950">{item.title}</h3>
                  <p className="mt-2 max-w-md text-sm leading-7 text-slate-600">{item.text}</p>
                </article>
              );
            })}
          </div>
          <aside className="h-fit rounded-2xl border border-sky-100 bg-white p-6 sm:p-8">
            <div aria-hidden className="h-1 w-10 rounded-full bg-sky-700" />
            <h3 className="mt-5 font-[family-name:var(--font-display)] text-lg font-bold text-slate-950">{t.stackTitle}</h3>
            <ul className="mt-5 flex flex-wrap gap-2">
              {technologies.map((technology) => <li className="rounded-md border border-slate-200 bg-slate-50 px-3 py-1.5 text-xs font-semibold text-slate-700" key={technology}>{technology}</li>)}
            </ul>
            <p className="mt-5 text-sm leading-6 text-slate-600">{t.stackNote}</p>
          </aside>
        </div>
      </div>
    </section>
  );
}
