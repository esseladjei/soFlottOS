import { ArrowUpRight, Code2, Truck } from "lucide-react";
import { aboutContent } from "@/content/marketing/about";
import type { Locale } from "@/i18n/config";

export function AboutPage({ locale }: { locale: Locale }) {
  const copy = aboutContent[locale];

  return (
    <article>
      <section className="overflow-hidden bg-slate-50">
        <div className="mx-auto grid max-w-7xl items-center gap-12 px-5 py-16 sm:px-8 md:py-24 lg:grid-cols-[1.15fr_0.85fr] lg:gap-20">
          <div className="landing-hero-content">
            <p className="text-sm font-bold text-slate-600">soFlott UG (haftungsbeschränkt)</p>
            <h1 className="mt-5 max-w-3xl text-balance font-[family-name:var(--font-display)] text-4xl font-extrabold leading-[1.08] tracking-tight text-slate-950 sm:text-5xl lg:text-6xl">{copy.title}</h1>
            <p className="mt-6 max-w-2xl text-lg leading-8 text-slate-700">{copy.intro}</p>
            <a className="mt-8 inline-flex min-h-11 items-center gap-2 rounded-lg bg-slate-900 px-5 py-3 text-sm font-bold text-white hover:bg-slate-700 focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-slate-900" href="#divisions">{copy.identity}</a>
          </div>
          <div aria-hidden="true" className="landing-hero-artwork relative rounded-[2rem] border border-slate-200 bg-white p-6 shadow-xl shadow-slate-900/5 sm:p-9">
            <div className="rounded-2xl bg-slate-900 px-6 py-5 text-white">
              <span className="text-xl font-bold">soFlott UG</span>
              <span className="mt-1 block text-sm text-slate-300">{copy.identity}</span>
            </div>
            <div className="ml-8 h-8 border-l-2 border-slate-200" />
            <div className="space-y-3">
              <div className="flex items-center gap-4 rounded-2xl bg-orange-50 p-5 text-orange-900"><Truck className="size-6 shrink-0" /><span className="font-bold">soFlott Express</span></div>
              <div className="flex items-center gap-4 rounded-2xl bg-sky-50 p-5 text-sky-900"><Code2 className="size-6 shrink-0" /><span className="font-bold">soFlott Digital</span></div>
            </div>
          </div>
        </div>
      </section>

      <section aria-labelledby="about-divisions" className="mx-auto max-w-7xl px-5 py-20 sm:px-8 md:py-28" id="divisions">
        <div className="grid gap-5 md:grid-cols-[0.8fr_1.2fr] md:gap-16">
          <h2 className="max-w-md text-3xl font-bold tracking-tight text-slate-950 md:text-4xl" id="about-divisions">{copy.identity}</h2>
          <p className="max-w-2xl text-lg leading-8 text-slate-700">{copy.identityText}</p>
        </div>
        <div className="mt-12 grid gap-6 md:grid-cols-2">
          {copy.divisions.map((division, index) => {
            const Icon = index === 0 ? Truck : Code2;
            return (
              <div className={`flex flex-col rounded-3xl border p-7 sm:p-9 ${index === 0 ? "border-orange-200 bg-orange-50/60" : "border-sky-200 bg-sky-50/60"}`} key={division.name}>
                <Icon aria-hidden="true" className={`size-7 ${index === 0 ? "text-orange-700" : "text-sky-700"}`} />
                <p className="mt-8 text-sm font-semibold text-slate-600">{division.field}</p>
                <h3 className="mt-2 text-2xl font-bold text-slate-950">{division.name}</h3>
                <p className="mt-4 max-w-xl flex-1 leading-7 text-slate-700">{division.description}</p>
                <a className="mt-7 inline-flex w-fit items-center gap-2 rounded-sm font-bold text-slate-900 underline decoration-slate-400 underline-offset-4 hover:decoration-slate-900 focus-visible:outline-2 focus-visible:outline-offset-4 focus-visible:outline-slate-900" href={`${division.url}/${locale}`} target="_blank" rel="noopener noreferrer">
                  {division.link}<span className="sr-only"> ({copy.newTab})</span><ArrowUpRight aria-hidden="true" className="size-4" />
                </a>
              </div>
            );
          })}
        </div>
      </section>

      <section aria-labelledby="about-approach" className="bg-slate-900 text-white">
        <div className="mx-auto max-w-7xl px-5 py-20 sm:px-8 md:py-28">
          <div className="grid gap-6 md:grid-cols-[0.8fr_1.2fr] md:gap-16">
            <h2 className="text-3xl font-bold tracking-tight md:text-4xl" id="about-approach">{copy.approach}</h2>
            <p className="max-w-2xl text-lg leading-8 text-slate-200">{copy.approachText}</p>
          </div>
          <ul className="mt-12 grid gap-x-8 sm:grid-cols-2 lg:grid-cols-3">
            {copy.values.map((value) => (
              <li className="border-t border-slate-700 py-6" key={value.title}>
                <h3 className="text-lg font-bold">{value.title}</h3>
                <p className="mt-2 max-w-sm leading-7 text-slate-300">{value.description}</p>
              </li>
            ))}
          </ul>
        </div>
      </section>

      <section className="mx-auto grid max-w-7xl gap-12 px-5 py-20 sm:px-8 md:grid-cols-2 md:gap-20 md:py-28">
        <div>
          <h2 className="text-3xl font-bold tracking-tight text-slate-950">{copy.mission}</h2>
          <p className="mt-5 max-w-xl text-lg leading-8 text-slate-700">{copy.missionText}</p>
        </div>
        <div>
          <h2 className="text-3xl font-bold tracking-tight text-slate-950">{copy.vision}</h2>
          <p className="mt-5 max-w-xl text-lg leading-8 text-slate-700">{copy.visionText}</p>
        </div>
        <p className="border-t border-slate-200 pt-7 text-sm font-semibold text-slate-600 md:col-span-2">soFlott UG. {copy.tagline}</p>
      </section>
    </article>
  );
}
