"use client";

import { AlertTriangle, CheckCircle2 } from "lucide-react";
import Link from "next/link";
import { useEffect, useId, useRef, useState, useSyncExternalStore, type FormEvent, type ReactNode } from "react";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import type { FormKind, FormsContent } from "@/content/marketing/types";
import { buttonBase, type DivisionTheme } from "@/features/marketing/lib/theme";
import { cn } from "@/lib/utils";
import type { Locale } from "@/i18n/config";
import { Turnstile, useTurnstileForm } from "@/components/security/turnstile";
import {
  areEnquiryFieldLengthsValid,
  ENQUIRY_BROWSER_TIMEOUT_MS,
  ENQUIRY_MAX_EMAIL_LENGTH,
  isEnquiryBodyWithinLimit,
  isEnquiryEmailLengthValid,
} from "@/features/marketing/lib/enquiry-limits";

type FieldKey = keyof FormsContent["fields"];
type Values = Partial<Record<FieldKey, string>>;
type ExpressType = "direct" | "routes" | "subcontracting";
const expressTypes: readonly ExpressType[] = ["direct", "routes", "subcontracting"];
type Topic = "express" | "digital" | "general";

interface FieldSpec {
  key: FieldKey;
  required?: boolean;
  type?: "text" | "email" | "tel" | "textarea" | "select";
  options?: string[];
  autoComplete?: string;
  wide?: boolean;
}

const noSubscribe = () => () => {};
/** Links such as ".../request-a-quote?type=subcontracting" or "?type=routes" preselect the type. */
const typeFromUrl = (): ExpressType => {
  const type = new URLSearchParams(window.location.search).get("type");
  return expressTypes.find((option) => option === type) ?? "direct";
};

const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

function fieldsFor(kind: FormKind, forms: FormsContent, expressType: ExpressType): FieldSpec[] {
  const contactFields: FieldSpec[] = [
    { key: "company", required: kind !== "contact", autoComplete: "organization" },
    { key: "name", required: true, autoComplete: "name" },
    { key: "email", required: true, type: "email", autoComplete: "email" },
    { key: "phone", type: "tel", autoComplete: "tel" },
  ];

  if (kind === "express-quote") {
    const details: FieldSpec[] =
      expressType === "direct"
        ? [
            { key: "pickup", required: true },
            { key: "delivery", required: true },
            { key: "date" },
            { key: "shipment", required: true, type: "textarea", wide: true },
          ]
        : expressType === "routes"
          ? [
              { key: "stops", required: true, type: "textarea", wide: true },
              { key: "schedule", required: true },
              { key: "startDate" },
              { key: "shipment", required: true, type: "textarea", wide: true },
            ]
          : [
            { key: "engagement", type: "select", options: forms.expressQuote.engagementOptions },
            { key: "startDate" },
            { key: "area", required: true, type: "textarea", wide: true },
            { key: "volume", required: true, wide: true },
          ];
    return [...contactFields, ...details, { key: "message", type: "textarea", wide: true }];
  }

  if (kind === "digital-proposal") {
    return [
      ...contactFields,
      { key: "country", autoComplete: "country-name" },
      { key: "engagement", type: "select", options: forms.digitalProposal.engagementOptions },
      { key: "timeline" },
      { key: "budget" },
      { key: "message", required: true, type: "textarea", wide: true },
    ];
  }

  return [...contactFields, { key: "message", required: true, type: "textarea", wide: true }];
}

export function EnquiryForm({
  kind,
  forms,
  locale,
  privacyHref,
  theme,
  title,
  intro,
  defaultTopic = "general",
}: {
  kind: FormKind;
  forms: FormsContent;
  locale: Locale;
  privacyHref: string;
  theme: DivisionTheme;
  title: string;
  intro?: ReactNode;
  /** Contact form on a division page starts with that division selected. */
  defaultTopic?: Topic;
}) {
  const uid = useId();
  const id = (name: string) => `${uid}-${name}`;
  // Read on the client so the page itself can stay statically generated.
  const urlType = useSyncExternalStore(noSubscribe, typeFromUrl, () => "direct" as const);
  const [chosenType, setExpressType] = useState<ExpressType | null>(null);
  const expressType = kind === "express-quote" ? (chosenType ?? urlType) : "direct";
  const [topic, setTopic] = useState<Topic>(defaultTopic);
  const [values, setValues] = useState<Values>({});
  const [consent, setConsent] = useState(false);
  const [errors, setErrors] = useState<Partial<Record<FieldKey | "consent", string>>>({});
  const [sentTo, setSentTo] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const sending = useRef(false);
  const submission = useRef<{ body: string; id: string } | null>(null);
  const [failure, setFailure] = useState<string | null>(null);
  const captcha = useTurnstileForm();
  const captchaToken = captcha.token;
  const [captchaError, setCaptchaError] = useState(false);
  const failureRef = useRef<HTMLDivElement>(null);
  const summaryRef = useRef<HTMLDivElement>(null);
  const successRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (sentTo) successRef.current?.focus();
  }, [sentTo]);

  const fields = fieldsFor(kind, forms, expressType);

  function validate() {
    const next: typeof errors = {};
    for (const field of fields) {
      const value = values[field.key]?.trim() ?? "";
      if (field.required && !value) next[field.key] = forms.errors.required;
      else if (field.type === "email" && !isEnquiryEmailLengthValid(value)) next[field.key] = forms.errors.emailTooLong;
      else if (field.type === "email" && value && !emailPattern.test(value)) next[field.key] = forms.errors.email;
    }
    if (!consent) next.consent = forms.errors.consent;
    return next;
  }

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (sending.current || sentTo) return;
    setFailure(null);
    const found = validate();
    setErrors(found);
    setCaptchaError(!captchaToken);

    if (Object.keys(found).length > 0 || !captchaToken) {
      requestAnimationFrame(() => summaryRef.current?.focus());
      return;
    }
    const submittedValues: Values = {};
    for (const field of fields) {
      const value = values[field.key]?.trim();
      if (value) submittedValues[field.key] = value;
    }
    if (!areEnquiryFieldLengthsValid(submittedValues)) {
      setFailure(forms.errors.fieldsTooLong);
      requestAnimationFrame(() => failureRef.current?.focus());
      return;
    }
    const payload = { kind, topic, expressType, values: submittedValues, consent };
    const body = JSON.stringify(payload);
    if (submission.current?.body !== body) submission.current = { body, id: crypto.randomUUID() };
    const requestBodyPreflight = JSON.stringify({ ...payload, turnstileToken: captchaToken, submissionId: submission.current.id });
    if (!isEnquiryBodyWithinLimit(requestBodyPreflight)) {
      setFailure(forms.errors.tooLarge);
      requestAnimationFrame(() => failureRef.current?.focus());
      return;
    }

    const token = captcha.takeToken();
    if (!token) return;
    const requestBody = JSON.stringify({ ...payload, turnstileToken: token, submissionId: submission.current.id });
    sending.current = true;
    setBusy(true);
    try {
      const response = await fetch("/api/enquiries", {
        method: "POST", headers: { "content-type": "application/json" },
        signal: AbortSignal.timeout(ENQUIRY_BROWSER_TIMEOUT_MS),
        body: requestBody,
      });
      if (!response.ok) {
        let failure = response.status === 413 ? forms.errors.tooLarge : response.status === 429 ? forms.errors.rateLimited : response.status === 400 ? forms.errors.rejected : forms.errors.unavailable;
        if (response.status === 403 && response.headers.get("content-type")?.includes("json")) {
          try {
            const problem: unknown = await response.json();
            if (problem && typeof problem === "object") {
              if ("code" in problem && problem.code === "ENQUIRY_ORIGIN_REJECTED") failure = forms.errors.origin;
              else if ("detail" in problem && problem.detail === "Security verification failed. Please complete a new challenge.") failure = forms.errors.captcha;
            }
          } catch (error) {
            if (!(error instanceof SyntaxError)) throw error;
            console.warn("Enquiry rejection returned invalid JSON.");
          }
        }
        setFailure(failure);
        return;
      }
      const result: unknown = await response.json();
      if (!result || typeof result !== "object" || !("recipient" in result) || typeof result.recipient !== "string" || !emailPattern.test(result.recipient)) {
        throw new Error("Invalid enquiry confirmation");
      }
      setSentTo(result.recipient);
    } catch (error) {
      console.error("Enquiry submission failed.", error);
      setFailure(forms.errors.unavailable);
    } finally {
      captcha.reset();
      sending.current = false;
      setBusy(false);
      requestAnimationFrame(() => failureRef.current?.focus());
    }
  }

  const update = (key: FieldKey, value: string) => {
    setValues((current) => ({ ...current, [key]: value }));
    if (errors[key]) setErrors((current) => ({ ...current, [key]: undefined }));
  };

  const errorList = Object.entries(errors).filter(([, message]) => Boolean(message)) as [string, string][];
  const headingId = id("title");

  return (
    <div className="rounded-3xl border border-stone-200 bg-white p-6 shadow-sm md:p-8">
      <h2
        className="font-[family-name:var(--font-display)] text-2xl font-extrabold tracking-tight text-stone-950"
        id={headingId}
      >
        {title}
      </h2>
      {intro ? <p className="mt-2 text-sm leading-6 text-stone-600">{intro}</p> : null}

      {sentTo ? (
        <div
          className="mt-6 rounded-2xl border border-emerald-200 bg-emerald-50 p-5 text-emerald-900 focus:outline-none"
          ref={successRef}
          role="status"
          tabIndex={-1}
        >
          <p className="flex items-center gap-2 font-bold">
            <CheckCircle2 aria-hidden className="size-5" />
            {forms.successTitle}
          </p>
          <p className="mt-2 text-sm leading-6">
            {forms.successText.replace("{email}", sentTo)}
          </p>
        </div>
      ) : null}

      {!sentTo ? <form aria-busy={busy} aria-labelledby={headingId} className="mt-6" noValidate onSubmit={onSubmit}>
        {failure ? (
          <div className="mb-6 rounded-2xl border border-red-200 bg-red-50 p-4 text-sm text-red-900 focus:outline-none" ref={failureRef} role="alert" tabIndex={-1}>
            <p className="flex items-center gap-2 font-bold"><AlertTriangle aria-hidden className="size-4" />{forms.failureTitle}</p>
            <p className="mt-2">{failure}</p>
          </div>
        ) : null}
        <fieldset className="min-w-0" disabled={busy}>
        {errorList.length > 0 || (captchaError && !captchaToken) ? (
          <div
            className="mb-6 rounded-2xl border border-red-200 bg-red-50 p-4 text-sm text-red-900 focus:outline-none"
            ref={summaryRef}
            role="alert"
            tabIndex={-1}
          >
            <p className="flex items-center gap-2 font-bold">
              <AlertTriangle aria-hidden className="size-4" />
              {forms.errors.summary}
            </p>
            <ul className="mt-2 list-disc space-y-1 pl-6">
              {captchaError && !captchaToken ? <li><a className="underline" href={`#${id("captcha")}`}>{forms.captchaLabel}: {forms.errors.captcha}</a></li> : null}
              {errorList.map(([key, message]) => (
                <li key={key}>
                  <a className="underline" href={`#${id(key)}`}>
                    {key === "consent" ? forms.privacyLink : forms.fields[key as FieldKey].label}: {message}
                  </a>
                </li>
              ))}
            </ul>
          </div>
        ) : null}

        {kind === "express-quote" ? (
          <fieldset className="mb-6">
            <legend className="text-sm font-bold text-stone-900">{forms.expressQuote.typeLegend}</legend>
            <div className="mt-3 grid gap-3 md:grid-cols-3">
              {expressTypes.map((type) => (
                <label
                  className={cn(
                    "flex cursor-pointer items-start gap-3 rounded-xl border p-4 text-sm font-semibold text-stone-800 transition",
                    expressType === type ? "border-orange-600 bg-orange-50" : "border-stone-300 hover:bg-stone-50",
                  )}
                  key={type}
                >
                  <input
                    checked={expressType === type}
                    className="mt-0.5 size-4 accent-orange-700"
                    name={id("type")}
                    onChange={() => {
                      setExpressType(type);
                      setErrors({});
                    }}
                    type="radio"
                    value={type}
                  />
                  {forms.expressQuote.types[type]}
                </label>
              ))}
            </div>
          </fieldset>
        ) : null}

        <div className="grid gap-5 sm:grid-cols-2">
          {kind === "contact" ? (
            <Field forms={forms} id={id("topic")} label={forms.fields.topic.label} required wide>
              <Select id={id("topic")} onChange={(event) => setTopic(event.target.value as Topic)} value={topic}>
                {(Object.keys(forms.contact.topicOptions) as Topic[]).map((option) => (
                  <option key={option} value={option}>
                    {forms.contact.topicOptions[option]}
                  </option>
                ))}
              </Select>
            </Field>
          ) : null}

          {fields.map((field) => {
            const fieldId = id(field.key);
            const text = forms.fields[field.key];
            const error = errors[field.key];
            const describedBy = [text.hint ? `${fieldId}-hint` : "", error ? `${fieldId}-error` : ""]
              .filter(Boolean)
              .join(" ") || undefined;
            const common = {
              "aria-describedby": describedBy,
              "aria-invalid": error ? true : undefined,
              "aria-required": field.required || undefined,
              id: fieldId,
              name: field.key,
              value: values[field.key] ?? "",
              className: cn(error && "border-red-500"),
            };

            return (
              <Field
                error={error}
                forms={forms}
                hint={text.hint}
                id={fieldId}
                key={field.key}
                label={text.label}
                required={field.required}
                wide={field.wide}
              >
                {field.type === "textarea" ? (
                  <Textarea {...common} maxLength={5000} onChange={(event) => update(field.key, event.target.value)} rows={4} />
                ) : field.type === "select" ? (
                  <Select {...common} onChange={(event) => update(field.key, event.target.value)}>
                    <option value="">-</option>
                    {field.options?.map((option) => (
                      <option key={option} value={option}>
                        {option}
                      </option>
                    ))}
                  </Select>
                ) : (
                  <Input
                    {...common}
                    autoComplete={field.autoComplete}
                    maxLength={field.type === "email" ? ENQUIRY_MAX_EMAIL_LENGTH : 5000}
                    onChange={(event) => update(field.key, event.target.value)}
                    type={field.type ?? "text"}
                  />
                )}
              </Field>
            );
          })}
        </div>

        <div className="mt-6">
          <label className="flex items-start gap-3 text-sm text-stone-700" htmlFor={id("consent")}>
            <input
              aria-describedby={errors.consent ? `${id("consent")}-error` : undefined}
              aria-invalid={errors.consent ? true : undefined}
              checked={consent}
              className="mt-0.5 size-4 shrink-0 accent-stone-900"
              id={id("consent")}
              onChange={(event) => {
                setConsent(event.target.checked);
                if (errors.consent) setErrors((current) => ({ ...current, consent: undefined }));
              }}
              type="checkbox"
            />
            <span>
              {forms.privacyConsent}{" "}
              <Link className="font-semibold underline" href={privacyHref}>
                {forms.privacyLink}
              </Link>
            </span>
          </label>
          {errors.consent ? (
            <p className="mt-1 pl-7 text-sm font-semibold text-red-700" id={`${id("consent")}-error`}>
              {errors.consent}
            </p>
          ) : null}
        </div>

        <div className="mt-6" id={id("captcha")}>
          <Turnstile action="contact" locale={locale} {...captcha.widgetProps} />
          {captchaToken === null ? (
            <p className="mt-2 text-sm text-red-700" role="alert">{forms.errors.captchaUnavailable}</p>
          ) : captchaError && !captchaToken ? (
            <p className="mt-2 text-sm text-red-700">{forms.errors.captcha}</p>
          ) : null}
        </div>
        <button className={cn(buttonBase, theme.button, theme.ring, "mt-6 w-full disabled:cursor-wait disabled:opacity-60 sm:w-auto")} disabled={busy || !captchaToken} type="submit">
          {busy ? forms.submitting : forms.submit}
        </button>
        </fieldset>
      </form> : null}
    </div>
  );
}

function Field({
  id,
  label,
  hint,
  error,
  required,
  wide,
  forms,
  children,
}: {
  id: string;
  label: string;
  hint?: string;
  error?: string;
  required?: boolean;
  wide?: boolean;
  forms: FormsContent;
  children: ReactNode;
}) {
  return (
    <div className={cn(wide && "sm:col-span-2")}>
      <label className="text-sm font-bold text-stone-900" htmlFor={id}>
        {label}{" "}
        <span className="font-normal text-stone-500">({required ? forms.required : forms.optional})</span>
      </label>
      {hint ? (
        <p className="mt-0.5 text-xs text-stone-500" id={`${id}-hint`}>
          {hint}
        </p>
      ) : null}
      <div className="mt-1.5">{children}</div>
      {error ? (
        <p className="mt-1 text-sm font-semibold text-red-700" id={`${id}-error`}>
          {error}
        </p>
      ) : null}
    </div>
  );
}
