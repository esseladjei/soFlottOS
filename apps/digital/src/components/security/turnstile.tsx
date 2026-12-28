"use client";

import Script from "next/script";
import { createContext, useCallback, useContext, useEffect, useImperativeHandle, useRef, useState, type ReactNode, type Ref } from "react";
import type { Locale } from "@/i18n/config";

export type TurnstileAction = "login" | "signup" | "contact" | "password_reset";
export function verificationFailureMessage(locale: Locale) {
  return locale === "de" ? "Bitte führen Sie eine neue Sicherheitsprüfung durch und versuchen Sie es erneut."
    : "Please complete a new security verification and try again.";
}
interface TurnstileHandle { reset(): void }
interface TurnstileApi {
  render(container: HTMLElement, options: {
    sitekey: string; action: string; language: Locale; size: "flexible" | "compact"; retry: "never";
    callback: (token: string) => void;
    "expired-callback": () => void;
    "error-callback": (code: string) => void;
  }): string;
  remove(widget: string): void;
  reset(widget: string): void;
}
declare global { interface Window { turnstile?: TurnstileApi } }

const SiteKeyContext = createContext("");
export function TurnstileProvider({ siteKey, children }: { siteKey: string; children: ReactNode }) {
  return <SiteKeyContext.Provider value={siteKey}>{children}</SiteKeyContext.Provider>;
}

export function useTurnstileForm() {
  const [token, setToken] = useState<string | null>("");
  const tokenRef = useRef<string | null>("");
  const inFlight = useRef(false);
  const widgetRef = useRef<TurnstileHandle>(null);
  const onChange = useCallback((value: string | null) => {
    tokenRef.current = value;
    setToken(value);
  }, []);
  const takeToken = () => {
    if (inFlight.current || !tokenRef.current) return null;
    const current = tokenRef.current;
    inFlight.current = true;
    onChange("");
    return current;
  };
  const reset = () => {
    onChange("");
    widgetRef.current?.reset();
    inFlight.current = false;
  };
  return { token, takeToken, reset, widgetProps: { onChange, ref: widgetRef } };
}

export function Turnstile({ action, locale, onChange, ref }: {
  action: TurnstileAction; locale: Locale;
  onChange: (token: string | null) => void; ref?: Ref<TurnstileHandle>;
}) {
  const siteKey = useContext(SiteKeyContext);
  const container = useRef<HTMLDivElement>(null);
  const widgetId = useRef<string | null>(null);
  const [ready, setReady] = useState(false);
  const [failed, setFailed] = useState(false);
  const message = locale === "de"
    ? { label: "Sicherheitsprüfung", failed: "Die Sicherheitsprüfung ist fehlgeschlagen. Bitte versuchen Sie es erneut. Falls sie nicht lädt, prüfen Sie Ihre Verbindung und laden Sie die Seite neu.", retry: "Erneut versuchen", missing: "Die Sicherheitsprüfung ist derzeit nicht verfügbar. Bitte versuchen Sie es später erneut." }
    : { label: "Security verification", failed: "Security verification failed. Please retry. If it does not load, check your connection and refresh the page.", retry: "Retry verification", missing: "Security verification is currently unavailable. Please try again later." };

  const reset = useCallback(() => {
    onChange("");
    setFailed(false);
    if (widgetId.current && window.turnstile) window.turnstile.reset(widgetId.current);
  }, [onChange]);
  useImperativeHandle(ref, () => ({ reset }), [reset]);

  useEffect(() => {
    if (!siteKey || !ready || !container.current || !window.turnstile) return;
    const api = window.turnstile;
    const widget = api.render(container.current, {
      sitekey: siteKey, action, language: locale, retry: "never",
      size: container.current.clientWidth < 300 ? "compact" : "flexible",
      callback: (token) => { setFailed(false); onChange(token); },
      "expired-callback": () => { onChange(""); if (widgetId.current) api.reset(widgetId.current); },
      "error-callback": (code) => {
        if (["110200", "400021", "200500"].includes(code))
          console.error("Turnstile configuration or loading failure.", { code, action });
        else console.warn("Turnstile challenge failed.", { code, action });
        onChange(null);
        setFailed(true);
        if (["110600", "110620"].includes(code) && widgetId.current) api.reset(widgetId.current);
      },
    });
    widgetId.current = widget;
    return () => {
      onChange("");
      api.remove(widget);
      widgetId.current = null;
    };
  }, [siteKey, ready, action, locale, onChange]);

  return (
    <div className="min-w-0 space-y-2">
      <p className="text-sm font-bold">{message.label}</p>
      {siteKey ? <Script src="https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit"
        onReady={() => setReady(true)}
        onError={() => { console.error("Turnstile script could not be loaded."); onChange(null); setFailed(true); }} /> : null}
      <div ref={container} data-action={action} data-sitekey={siteKey} />
      {!siteKey || failed ? <p role="alert" className="text-sm text-rose-700">{siteKey ? message.failed : message.missing}</p> : null}
      {failed && ready ? <button className="rounded text-sm font-semibold underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" type="button" onClick={reset}>{message.retry}</button> : null}
    </div>
  );
}
