import { socialImage } from "@/features/marketing/lib/social-image";
import { isLocale, locales } from "@/i18n/config";

export const dynamic = "force-static";
export const dynamicParams = false;

export function generateStaticParams() {
  return ["express", "digital"].flatMap((division) =>
    locales.map((locale) => ({ division, locale })),
  );
}

export async function GET(
  _request: Request,
  { params }: { params: Promise<{ division: string; locale: string }> },
) {
  const { division, locale } = await params;
  if ((division !== "express" && division !== "digital") || !isLocale(locale)) {
    return new Response("Not found", { status: 404 });
  }
  return socialImage(division, locale);
}
