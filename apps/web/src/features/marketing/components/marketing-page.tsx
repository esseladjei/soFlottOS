// ---------------------------------------------------------------------------
// One component renders every public page:
//
//   division sub-navigation (Express / Digital pages only)
//   hero with breadcrumb, headline, intro, key points and CTAs
//   the page's content blocks, in order
//   closing call to action
//   JSON-LD: breadcrumb, Service (division service pages) and FAQ
//
// The look follows the division: orange for soFlott Express, sky blue for
// soFlott Digital, neutral stone for the corporate pages.
// ---------------------------------------------------------------------------

import {CheckCircle2, Info} from "lucide-react";
import type {MarketingContent} from "@/content/marketing/types";
import {ContentBlocks, CtaLink} from "@/features/marketing/components/blocks";
import {Breadcrumb} from "@/features/marketing/components/breadcrumb";
import {getDigitalVisual} from "@/features/marketing/components/digital-visual";
import {ExpressVisual, getExpressVisual} from "@/features/marketing/components/express-visual";
import {LandingHero} from "@/features/marketing/components/landing-hero";
import {CustomerAccess} from "@/features/marketing/components/customer-access";
import {navLabel} from "@/features/marketing/components/marketing-nav";
import {MarketingVisual} from "@/features/marketing/components/marketing-visual";
import {Section} from "@/features/marketing/components/section";
import {ServiceAreaMap} from "@/features/marketing/components/service-area-map";
import {
    BreadcrumbJsonLd,
    FaqJsonLd,
    ServiceJsonLd,
} from "@/features/marketing/components/structured-data";
import {divisionThemes} from "@/features/marketing/lib/theme";
import type {Locale} from "@/i18n/config";
import {pageDivision, pageTrail, type MarketingPage} from "@/i18n/routes";
import {siteConfig} from "@/lib/site";
import {cn} from "@/lib/utils";

/** Pages that describe a service and therefore get Service JSON-LD. */
const servicePages: readonly MarketingPage[] = [
    "express/direct-b2b-delivery",
    "express/logistics-subcontracting",
    "express/contracted-delivery-routes",
    "digital/it-consulting",
    "digital/software-development",
    "digital/api-integration",
    "digital/application-modernisation",
    "digital/contract-software-engineering",
    "digital/support-and-maintenance",
];

export function MarketingPageView({
                                      locale,
                                      page,
                                      content,
                                  }: {
    locale: Locale;
    page: MarketingPage;
    content: MarketingContent;
}) {
    const data = content.pages[page];
    const division = pageDivision(page);
    const theme = divisionThemes[division];
    const isHome = page === "home";
    const trail = pageTrail(page).map((key) => ({page: key, label: navLabel(content, key)}));
    const faqs = data.blocks.flatMap((block) => (block.kind === "faq" ? block.items : []));
    const showLegalDraft = page.startsWith("legal/") && !siteConfig.legal.reviewed;
    const hasExpressVisual = division === "express" && getExpressVisual(locale, page) !== null;
    const digitalVisual = division === "digital" ? getDigitalVisual(locale, page) : undefined;
    const hasHeroVisual = hasExpressVisual || digitalVisual !== undefined;

    return (
        <>
            {page === "home" || page === "digital" ? (
                <LandingHero
                    breadcrumbLabel={content.common.breadcrumbLabel}
                    divisionOf={content.common.divisionOf}
                    hero={data.hero}
                    homeLabel={content.pages.home.label}
                    locale={locale}
                    page={page}
                    pageLabel={data.label}
                />
            ) : (
                <div className={page === "express" ? "overflow-hidden bg-[radial-gradient(ellipse_at_85%_15%,var(--color-orange-100),transparent_50%),linear-gradient(145deg,var(--color-white),var(--color-orange-50))]" : theme.hero}>
                    <div
                        className={cn(
                            "mx-auto w-full max-w-6xl px-4 pb-14 pt-8 sm:px-6 md:pb-20 md:pt-10",
                            hasHeroVisual && "grid max-w-7xl items-center gap-8 lg:grid-cols-[minmax(0,0.9fr)_minmax(20rem,1.1fr)] lg:gap-10",
                        )}
                    >
                        {!isHome && page !== "express" ? (
                            <div className={hasHeroVisual ? "lg:col-span-2" : undefined}>
                                <Breadcrumb items={trail} label={content.common.breadcrumbLabel} locale={locale}/>
                            </div>
                        ) : null}

                        <div className={cn("min-w-0 max-w-3xl", isHome ? "pt-6 md:pt-12" : "pt-8", page === "express" && "landing-hero-content")}>
                            <p className={cn("text-sm font-semibold", theme.accent)}>{data.hero.eyebrow}</p>
                            {data.hero.descriptor ? (
                                <p className="mt-1 text-sm font-medium text-stone-600">{data.hero.descriptor}</p>
                            ) : null}
                            <h1 className="mt-3 text-balance font-[family-name:var(--font-display)] text-4xl font-extrabold tracking-tight text-stone-950 md:text-5xl">
                                {data.hero.title}
                            </h1>
                            <p className="mt-5 text-lg leading-8 text-stone-700">{data.hero.intro}</p>

                            {division !== "corporate" && page === division ? (
                                <p className="mt-3 text-sm text-stone-500">{content.common.divisionOf}</p>
                            ) : null}

                            {data.hero.points?.length ? (
                                <ul className="mt-6 grid gap-2 sm:grid-cols-2">
                                    {data.hero.points.map((point) => (
                                        <li className="flex gap-2 text-sm font-semibold text-stone-800" key={point}>
                                            <CheckCircle2 aria-hidden
                                                          className={cn("mt-0.5 size-4 shrink-0", theme.accent)}/>
                                            {point}
                                        </li>
                                    ))}
                                </ul>
                            ) : null}

                            {data.hero.primaryCta || data.hero.secondaryCta ? (
                                <div className="mt-8 flex flex-wrap gap-3">
                                    {data.hero.primaryCta ?
                                        <CtaLink link={data.hero.primaryCta} locale={locale} theme={theme}/> : null}
                                    {data.hero.secondaryCta ? (
                                        <CtaLink link={data.hero.secondaryCta} locale={locale} theme={theme}
                                                 variant="secondary"/>
                                    ) : null}
                                </div>
                            ) : null}
                        </div>

                        {hasHeroVisual ? (
                            <div
                                className={cn(
                                    "relative mx-auto w-full max-w-[40rem] overflow-hidden rounded-[2rem] border border-white/80 bg-stone-200 shadow-2xl shadow-stone-900/10",
                                    page === "express" && "landing-hero-artwork max-w-[38rem] bg-gradient-to-br from-orange-200 via-orange-50 to-white p-3 sm:p-4",
                                )}>
                                <div className={page === "express" ? "overflow-hidden rounded-[1.4rem]" : undefined}>
                                {digitalVisual ? (
                                    <MarketingVisual division="digital" locale={locale} src={digitalVisual} priority
                                                     sizes="(min-width: 1280px) 640px, (min-width: 1024px) 55vw, 100vw"/>
                                ) : (
                                    <ExpressVisual locale={locale} page={page} priority
                                                   sizes="(min-width: 1280px) 640px, (min-width: 1024px) 55vw, 100vw"/>
                                )}
                                </div>
                                <div aria-hidden
                                     className="pointer-events-none absolute inset-0 ring-1 ring-inset ring-white/15"/>
                            </div>
                        ) : null}

                        {showLegalDraft ? (
                            <p className="mt-8 flex max-w-3xl gap-2 rounded-xl border border-amber-200 bg-amber-50 p-4 text-sm text-amber-900"
                               role="note">
                                <Info aria-hidden className="mt-0.5 size-4 shrink-0"/>
                                {content.common.legalDraft}
                            </p>
                        ) : null}
                    </div>
                </div>

            )}

            {page === "express/direct-b2b-delivery" ? <CustomerAccess locale={locale}/> : null}
            {page === "express" || page === "express/service-areas" ? (
                <ServiceAreaMap isServiceAreaPage={page === "express/service-areas"} locale={locale}/>
            ) : null}

            <ContentBlocks blocks={data.blocks} ctx={{locale, page, division, theme, content}}/>

            {data.cta ? (
                <Section className="bg-stone-950" labelledBy="page-cta">
                    <div className="flex flex-col gap-6 md:flex-row md:items-center md:justify-between">
                        <div className="max-w-2xl">
                            <h2 className="font-[family-name:var(--font-display)] text-2xl font-extrabold tracking-tight text-white md:text-3xl"
                                id="page-cta">
                                {data.cta.title}
                            </h2>
                            <p className="mt-3 text-base leading-7 text-stone-300">{data.cta.description}</p>
                        </div>
                        <div className="flex shrink-0 flex-wrap gap-3">
                            <CtaLink className="focus-visible:ring-offset-stone-950" link={data.cta.primaryCta}
                                     locale={locale} theme={theme}/>
                            {data.cta.secondaryCta ? (
                                <CtaLink
                                    className="border-stone-600 bg-transparent text-white hover:bg-stone-800"
                                    link={data.cta.secondaryCta}
                                    locale={locale}
                                    theme={theme}
                                    variant="secondary"
                                />
                            ) : null}
                        </div>
                    </div>
                </Section>
            ) : null}

            {!isHome && page !== "express" ? <BreadcrumbJsonLd items={trail} locale={locale}/> : null}
            {servicePages.includes(page) && division !== "corporate" ? (
                <ServiceJsonLd
                    areaServed={division === "express" ? siteConfig.serviceArea : undefined}
                    brand={siteConfig.divisions[division].name}
                    description={data.meta.description}
                    locale={locale}
                    name={data.label}
                    page={page}
                />
            ) : null}
            {faqs.length ? <FaqJsonLd items={faqs}/> : null}
        </>
    );
}
