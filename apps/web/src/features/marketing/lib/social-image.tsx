import { readFile } from "node:fs/promises";
import { join } from "node:path";
import { ImageResponse } from "next/og";
import type { Locale } from "@/i18n/config";

type SocialDivision = "express" | "digital" | "corporate";

// sRGB equivalents of the Tailwind 4 orange-700 and sky-700 theme tokens.
const accents: Record<SocialDivision, string> = {
  express: "#ca3500",
  digital: "#0069a8",
  corporate: "#44403b",
};

const copy: Record<SocialDivision, Record<Locale, { title: string; description: string }>> = {
  express: {
    de: { title: "soFlott Express", description: "Kurier und Logistik für Unternehmen." },
    en: { title: "soFlott Express", description: "Courier and logistics for businesses." },
  },
  digital: {
    de: { title: "soFlott Digital", description: "Softwareentwicklung und IT-Beratung." },
    en: { title: "soFlott Digital", description: "Software engineering and IT consulting." },
  },
  corporate: {
    de: { title: "soFlott", description: "Kurier und Logistik. Software und IT-Beratung." },
    en: { title: "soFlott", description: "Courier and logistics. Software and IT consulting." },
  },
};

export async function socialImage(division: SocialDivision, locale: Locale) {
  const logo = await readFile(join(process.cwd(), "public", "logo", "soFlott_arrow.png"));
  const logoUrl = `data:image/png;base64,${logo.toString("base64")}`;
  const { title, description } = copy[division][locale];
  const accent = accents[division];

  return new ImageResponse(
    (
      <div
        style={{
          display: "flex",
          width: "100%",
          height: "100%",
          backgroundColor: "#ffffff",
          color: "#0c0a09",
          position: "relative",
          alignItems: "center",
        }}
      >
        <div style={{ position: "absolute", left: 0, top: 0, bottom: 0, width: 14, backgroundColor: accent }} />
        <div style={{ display: "flex", flexDirection: "column", marginLeft: 88, width: 700 }}>
          <div style={{ fontSize: 64, fontWeight: 700, letterSpacing: -2 }}>{title}</div>
          <div style={{ width: 72, height: 6, backgroundColor: accent, marginTop: 26, marginBottom: 28 }} />
          <div style={{ fontSize: 31, lineHeight: 1.35, color: "#44403b", maxWidth: 650 }}>
            {description}
          </div>
          <div style={{ fontSize: 20, color: "#44403b", marginTop: 64 }}>
            soFlott UG (haftungsbeschränkt)
          </div>
        </div>
        {/* The source logo includes transparent padding; retain its proportions. */}
        {/* eslint-disable-next-line @next/next/no-img-element */}
        <img
          alt=""
          height={430}
          src={logoUrl}
          style={{ position: "absolute", right: 14, top: 98 }}
          width={430}
        />
      </div>
    ),
    { width: 1200, height: 630 },
  );
}
