"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";
import { useForm } from "react-hook-form";
import { toast } from "sonner";
import { LoaderCircle } from "lucide-react";
import { LanguageSwitcher } from "@/components/i18n/language-switcher";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { useAppContent, useLocale } from "@/i18n/locale-provider";
import { apiFetch, ApiError } from "@/lib/api/client";
import { AuthNavigation } from "@/features/auth/components/auth-navigation";
import { localePath } from "@/i18n/routes";
import type { RegisterClientRequest, Session } from "@/types/api";
import { Turnstile, useTurnstileForm, verificationFailureMessage } from "@/components/security/turnstile";
import {
  createRegisterClientSchema,
  type RegisterClientValues,
} from "@/features/auth/schemas";

export function RegisterForm() {
  const router = useRouter();
  const queryClient = useQueryClient();
  const content = useAppContent();
  const locale = useLocale();
  const t = content.auth.register;
  const captcha = useTurnstileForm();
  const clientSchema = useMemo(() => createRegisterClientSchema(content.validation), [content.validation]);
  const clientForm = useForm<RegisterClientValues>({ resolver: zodResolver(clientSchema), defaultValues: { country: "Deutschland" } });

  const fieldGroups = [
    { title: t.sections.account, fields: [
      { name: "email", type: "email", autoComplete: "username" },
      { name: "password", type: "password", autoComplete: "new-password" },
    ] },
    { title: t.sections.company, fields: [
      { name: "companyName", type: "text", autoComplete: "organization" },
      { name: "contactPerson", type: "text", autoComplete: "name" },
      { name: "phone", type: "tel", autoComplete: "tel" },
      { name: "taxIdNumber", type: "text", autoComplete: "off" },
    ] },
    { title: t.sections.billing, fields: [
      { name: "street", type: "text", autoComplete: "street-address" },
      { name: "postalCode", type: "text", autoComplete: "postal-code" },
      { name: "city", type: "text", autoComplete: "address-level2" },
      { name: "country", type: "text", autoComplete: "country-name" },
    ] },
  ] as const;

  const mutation = useMutation({
    mutationFn: (body: { role: "Client"; payload: RegisterClientRequest }) =>
      apiFetch<Session>("/api/auth/register", { method: "POST", body: JSON.stringify(body) }),
    onSuccess: (session) => {
      queryClient.setQueryData(["session"], session);
      toast.success(t.created);
      router.replace("/client");
      router.refresh();
    },
    onSettled: () => captcha.reset(),
  });
  const registrationError = mutation.error instanceof ApiError && mutation.error.status === 409 ? t.emailInUse
    : mutation.error instanceof ApiError && mutation.error.status === 403 ? verificationFailureMessage(locale)
    : mutation.error instanceof ApiError && mutation.error.problem?.errors?.Password ? content.validation.passwordPolicy
    : mutation.error ? t.failed : null;

  return (
    <Card className="mx-auto max-w-3xl">
      <CardHeader>
        <div className="flex items-start justify-between gap-4">
          <div className="min-w-0">
            <Link className="rounded text-sm font-semibold text-orange-700 underline underline-offset-4 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" href={localePath(locale, "express/direct-b2b-delivery")}>{content.auth.portal.backToWebsite}</Link>
          </div>
          <LanguageSwitcher className="shrink-0" label={content.common.languageLabel} locale={locale} mode="cookie" />
        </div>
        <AuthNavigation current="register" />
        <h1 className="break-words font-[family-name:var(--font-display)] text-3xl font-extrabold tracking-tight text-stone-950">{t.title}</h1>
        <CardDescription>{t.description}</CardDescription>
        <p className="text-sm leading-6 text-stone-600">{content.auth.portal.scopeNote} <Link className="rounded font-semibold text-orange-700 underline underline-offset-4 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" href={localePath(locale, "express/contact")}>{content.auth.portal.contact}</Link></p>
      </CardHeader>
      <CardContent>
        <form aria-busy={mutation.isPending} className="space-y-8" noValidate onSubmit={clientForm.handleSubmit((values) => {
          const turnstileToken = captcha.takeToken();
          if (turnstileToken) mutation.mutate({ role: "Client", payload: { ...values, taxIdNumber: values.taxIdNumber || null, turnstileToken } });
        })}>
          <p className="text-sm text-stone-600">{t.requiredHint}</p>
          {registrationError ? <p className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-sm text-rose-800" role="alert">{registrationError}</p> : null}
          {fieldGroups.map((group) => (
            <fieldset className="min-w-0 border-t border-stone-200 pt-4" disabled={mutation.isPending} key={group.title}>
              <legend className="pr-3 text-base font-bold text-stone-900">{group.title}</legend>
              <div className="grid gap-5 sm:grid-cols-2">
                {group.fields.map(({ name, type, autoComplete }) => {
                  const error = clientForm.formState.errors[name];
                  const describedBy = [
                    name === "password" && !error ? "client-password-policy" : "",
                    error ? `client-${name}-error` : "",
                  ].filter(Boolean).join(" ") || undefined;
                  return (
                    <div className="space-y-2" key={name}>
                      <label className="text-sm font-bold text-stone-700" htmlFor={`client-${name}`}>{t.fields[name]}</label>
                      <Input aria-describedby={describedBy} aria-invalid={!!error} autoComplete={autoComplete} id={`client-${name}`} required={name !== "taxIdNumber"} type={type} {...clientForm.register(name)} />
                      {name === "password" && !error ? <p className="text-sm leading-6 text-stone-600" id="client-password-policy">{content.validation.passwordPolicy}</p> : null}
                      {error ? <p className="text-sm text-rose-700" id={`client-${name}-error`}>{error.message}</p> : null}
                    </div>
                  );
                })}
              </div>
            </fieldset>
          ))}
          <div className="border-t border-stone-200 pt-6">
            <p className="mb-4 text-sm leading-6 text-stone-600">{t.nextStep}</p>
            <div className="mb-4"><Turnstile action="signup" locale={locale} {...captcha.widgetProps} /></div>
            <Button className="h-auto min-h-12 w-full bg-orange-700 py-3 hover:bg-orange-800" disabled={mutation.isPending || !captcha.token} size="lg" type="submit">{mutation.isPending ? <><LoaderCircle aria-hidden className="size-4 shrink-0 animate-spin motion-reduce:animate-none" />{t.submitting}</> : t.submitClient}</Button>
          </div>
        </form>
        <p className="mt-6 text-sm text-stone-600">{t.alreadyRegistered} <Link className="rounded font-bold text-orange-700 underline underline-offset-4 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" href="/login">{t.signIn}</Link></p>
        <p className="mt-4 text-sm leading-6 text-stone-500">{content.auth.portal.driverNote}</p>
      </CardContent>
    </Card>
  );
}
