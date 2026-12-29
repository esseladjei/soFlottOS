import type { PageContent } from "@/content/marketing/types";
import type { Locale } from "@/i18n/config";

export const careersContent = {
  en: {
    label: "Careers",
    meta: {
      title: "Careers at soFlott",
      description: "Explore careers at soFlott UG and check for opportunities across soFlott Express and soFlott Digital.",
    },
    hero: {
      eyebrow: "Careers at soFlott",
      title: "Work that keeps businesses moving.",
      intro: "From logistics and mobility to software and IT, soFlott brings together different kinds of work with a shared focus on practical solutions and reliable service.",
      primaryCta: { label: "Get to know soFlott", page: "about" },
    },
    blocks: [
      {
        kind: "text",
        title: "Open positions",
        paragraphs: [
          "There are currently no open positions at soFlott.",
          "Thank you for your interest in working with us. Please check this page again for future opportunities.",
        ],
      },
      {
        kind: "text",
        title: "Our work",
        paragraphs: [
          "soFlott Express supports businesses with courier services, deliveries and vehicle transfers. soFlott Digital works on software, IT consulting and connecting business systems.",
          "Across both divisions, we value clear communication, responsibility and a practical approach to the work in front of us.",
        ],
      },
    ],
  },
  de: {
    label: "Karriere",
    meta: {
      title: "Karriere bei soFlott",
      description: "Erfahren Sie mehr über Karriere bei der soFlott UG und Stellenangebote bei soFlott Express und soFlott Digital.",
    },
    hero: {
      eyebrow: "Karriere bei soFlott",
      title: "Arbeit, die Unternehmen in Bewegung hält.",
      intro: "Von Logistik und Mobilität bis zu Software und IT: Bei soFlott kommen unterschiedliche Aufgaben zusammen. Dabei geht es uns um praktische Lösungen und verlässlichen Service.",
      primaryCta: { label: "soFlott kennenlernen", page: "about" },
    },
    blocks: [
      {
        kind: "text",
        title: "Offene Stellen",
        paragraphs: [
          "Aktuell gibt es bei soFlott keine offenen Stellen.",
          "Vielen Dank für Ihr Interesse an einer Zusammenarbeit. Schauen Sie gerne wieder auf dieser Seite vorbei.",
        ],
      },
      {
        kind: "text",
        title: "Unsere Arbeit",
        paragraphs: [
          "soFlott Express unterstützt Unternehmen mit Kurierdiensten, Zustellungen und Fahrzeugüberführungen. soFlott Digital arbeitet an Software, IT-Beratung und der Verbindung von Geschäftssystemen.",
          "In beiden Geschäftsbereichen legen wir Wert auf klare Kommunikation, Verantwortung und einen praktischen Umgang mit unseren Aufgaben.",
        ],
      },
    ],
  },
} satisfies Record<Locale, PageContent>;
