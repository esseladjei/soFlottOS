import type { Locale } from "@/i18n/config";

export const aboutContent = {
  en: {
    label: "About",
    meta: {
      title: "About soFlott UG | Express and Digital",
      description: "Meet soFlott UG, a German company bringing together logistics, mobility and digital technology through its Express and Digital divisions.",
    },
    title: "Practical solutions, delivered with care.",
    intro: "soFlott UG is a Germany-based company working across logistics, mobility and digital technology. We help businesses move goods and vehicles, support their operations and solve technology challenges.",
    identity: "One company, two divisions",
    identityText: "soFlott Express and soFlott Digital are divisions of soFlott UG (haftungsbeschränkt). Each has its own area of expertise, with the same focus on dependable service and clear communication.",
    divisions: [
      {
        name: "soFlott Express",
        field: "Logistics & mobility",
        description: "Courier and delivery services, vehicle transfers and flexible transport support for businesses and partners. We coordinate each job with care to make moving goods and vehicles simpler and more reliable.",
        link: "Visit soFlott Express",
        url: "https://soflott.de",
      },
      {
        name: "soFlott Digital",
        field: "IT & digital solutions",
        description: "Software engineering, IT consulting, system integration and digital modernisation. From tailored software and connected systems to maintaining existing applications, we focus on technology that addresses real business needs.",
        link: "Visit soFlott Digital",
        url: "https://soflott.com",
      },
    ],
    newTab: "opens in a new tab",
    approach: "How we work",
    approachText: "Good work starts with understanding what you need. We listen, agree on a practical way forward and take responsibility for what we deliver. Along the way, we keep communication straightforward and adapt when requirements change.",
    values: [
      { title: "Reliability", description: "We take responsibility for our work and follow through on our commitments." },
      { title: "Integrity", description: "We build trust through honest, clear communication." },
      { title: "Customer commitment", description: "We take time to understand the people and businesses we work with." },
      { title: "Practical innovation", description: "We look for useful ideas that address real requirements." },
      { title: "Continuous improvement", description: "We learn from experience and keep improving how we work." },
    ],
    mission: "Our mission",
    missionText: "To connect people, businesses and technology through reliable services and useful solutions that make everyday operations easier and more efficient.",
    vision: "Our vision",
    visionText: "To build a trusted, sustainable business known for reliability, practical innovation and solutions that create lasting value for businesses and their customers.",
    tagline: "When tomorrow is too late.",
  },
  de: {
    label: "Über uns",
    meta: {
      title: "Über die soFlott UG | Express und Digital",
      description: "Lernen Sie die soFlott UG kennen: ein deutsches Unternehmen mit den Geschäftsbereichen Express und Digital für Logistik, Mobilität und digitale Technologie.",
    },
    title: "Praktische Lösungen, mit Sorgfalt umgesetzt.",
    intro: "Die soFlott UG ist ein deutsches Unternehmen für Logistik, Mobilität und digitale Technologie. Wir unterstützen Unternehmen beim Transport von Waren und Fahrzeugen, im Geschäftsalltag und bei technischen Herausforderungen.",
    identity: "Ein Unternehmen, zwei Geschäftsbereiche",
    identityText: "soFlott Express und soFlott Digital sind Geschäftsbereiche der soFlott UG (haftungsbeschränkt). Jeder bringt seine eigene Expertise mit. Was beide verbindet, sind verlässlicher Service und klare Kommunikation.",
    divisions: [
      {
        name: "soFlott Express",
        field: "Logistik & Mobilität",
        description: "Kurier- und Zustelldienste, Fahrzeugüberführungen und flexible Transportunterstützung für Unternehmen und Partner. Wir koordinieren jeden Auftrag sorgfältig, damit Waren und Fahrzeuge einfacher und verlässlich ans Ziel kommen.",
        link: "soFlott Express besuchen",
        url: "https://soflott.de",
      },
      {
        name: "soFlott Digital",
        field: "IT & digitale Lösungen",
        description: "Softwareentwicklung, IT-Beratung, Systemintegration und digitale Modernisierung. Von individueller Software und vernetzten Systemen bis zur Betreuung bestehender Anwendungen entwickeln wir Lösungen für konkrete betriebliche Anforderungen.",
        link: "soFlott Digital besuchen",
        url: "https://soflott.com",
      },
    ],
    newTab: "öffnet sich in einem neuen Tab",
    approach: "So arbeiten wir",
    approachText: "Gute Arbeit beginnt damit, Ihre Anforderungen zu verstehen. Wir hören zu, vereinbaren einen praktikablen Weg und übernehmen Verantwortung für unsere Leistungen. Dabei kommunizieren wir offen und passen uns an, wenn sich Anforderungen ändern.",
    values: [
      { title: "Zuverlässigkeit", description: "Wir übernehmen Verantwortung und halten unsere Zusagen ein." },
      { title: "Integrität", description: "Durch ehrliche und klare Kommunikation schaffen wir Vertrauen." },
      { title: "Kundenorientierung", description: "Wir nehmen uns Zeit, die Menschen und Unternehmen zu verstehen, mit denen wir arbeiten." },
      { title: "Praktische Innovation", description: "Wir suchen nach nützlichen Ideen für konkrete Anforderungen." },
      { title: "Stetige Verbesserung", description: "Wir lernen aus Erfahrungen und entwickeln unsere Arbeitsweise weiter." },
    ],
    mission: "Unsere Mission",
    missionText: "Menschen, Unternehmen und Technologie durch verlässliche Leistungen und nützliche Lösungen verbinden, die den Arbeitsalltag einfacher und effizienter machen.",
    vision: "Unsere Vision",
    visionText: "Ein vertrauenswürdiges, nachhaltiges Unternehmen aufbauen, das für Zuverlässigkeit, praktische Innovation und Lösungen mit dauerhaftem Nutzen für Unternehmen und ihre Kunden steht.",
    tagline: "Wenn morgen zu spät ist.",
  },
} satisfies Record<Locale, {
  label: string;
  meta: { title: string; description: string };
  title: string;
  intro: string;
  identity: string;
  identityText: string;
  divisions: { name: string; field: string; description: string; link: string; url: string }[];
  newTab: string;
  approach: string;
  approachText: string;
  values: { title: string; description: string }[];
  mission: string;
  missionText: string;
  vision: string;
  visionText: string;
  tagline: string;
}>;
