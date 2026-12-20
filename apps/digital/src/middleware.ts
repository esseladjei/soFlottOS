import { NextResponse, type NextRequest } from "next/server";
import { CONSENT_COOKIE_NAME, parseConsent } from "@/features/privacy/lib/consent-model";
import { defaultLocale, isLocale, LOCALE_COOKIE_MAX_AGE, LOCALE_COOKIE_NAME } from "@/i18n/config";

export function middleware(request: NextRequest) {
  const { pathname } = request.nextUrl;
  const mayRememberLocale = parseConsent(request.cookies.get(CONSENT_COOKIE_NAME)?.value)?.preferences === true;

  if (pathname === "/") {
    const saved = request.cookies.get(LOCALE_COOKIE_NAME)?.value;
    const locale = mayRememberLocale && isLocale(saved) ? saved : defaultLocale;
    const url = request.nextUrl.clone();
    url.pathname = `/${locale}`;
    return NextResponse.redirect(url);
  }

  const response = NextResponse.next();
  const locale = pathname.split("/")[1];
  if (mayRememberLocale && isLocale(locale)) {
    response.cookies.set(LOCALE_COOKIE_NAME, locale, {
      path: "/",
      maxAge: LOCALE_COOKIE_MAX_AGE,
      sameSite: "lax",
    });
  }
  return response;
}

export const config = {
  matcher: ["/((?!api|_next/static|_next/image|icons|.*\\..*).*)"],
};
