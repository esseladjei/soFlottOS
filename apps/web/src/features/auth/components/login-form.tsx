"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { ArrowRight, Building2, LoaderCircle, PackageCheck } from "lucide-react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useMemo } from "react";
import { useForm } from "react-hook-form";
import { toast } from "sonner";
import { LanguageSwitcher } from "@/components/i18n/language-switcher";
import { Button, buttonVariants } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { LogoMark } from "@/components/ui/logo-mark";
import { useAppContent, useLocale } from "@/i18n/locale-provider";
import { apiFetch, ApiError } from "@/lib/api/client";
import { siteConfig } from "@/lib/site";
import { cn } from "@/lib/utils";
import type { LoginRequest, Session, UserRole } from "@/types/api";
import { createLoginSchema, type LoginFormValues } from "@/features/auth/schemas";
import { AuthNavigation } from "@/features/auth/components/auth-navigation";
import { localePath } from "@/i18n/routes";
import { Turnstile, useTurnstileForm, verificationFailureMessage } from "@/components/security/turnstile";

interface LoginFormProps {
  redirectTo?: string;
  showDemoAccounts?: boolean;
}

const demoAccounts = [
  { role: "Client", email: "client@soflott.local" },
  { role: "Driver", email: "driver@soflott.local" },
] as const;

const highlightIcons = [PackageCheck, Building2];

function roleHome(role: UserRole) {
  return role === "Client" ? "/client" : "/driver";
}

function safeRedirect(redirectTo: string | undefined, role: UserRole) {
  if (redirectTo?.startsWith(roleHome(role))) {
    return redirectTo;
  }
  return roleHome(role);
}

export function LoginForm({ redirectTo, showDemoAccounts = false }: LoginFormProps) {
  const router = useRouter();
  const queryClient = useQueryClient();
  const content = useAppContent();
  const locale = useLocale();
  const t = content.auth.login;
  const captcha = useTurnstileForm();
  const schema = useMemo(() => createLoginSchema(content.validation), [content.validation]);
  const form = useForm<LoginFormValues>({
    resolver: zodResolver(schema),
    defaultValues: {
      email: "",
      password: "",
    },
  });

  const loginMutation = useMutation({
    mutationFn: (values: LoginRequest) => apiFetch<Session>("/api/auth/login", { method: "POST", body: JSON.stringify(values) }),
    onSuccess: async (session) => {
      queryClient.setQueryData(["session"], session);
      toast.success(t.welcomeBack(session.fullName));
      router.replace(safeRedirect(redirectTo, session.role));
      router.refresh();
    },
    onSettled: () => captcha.reset(),
  });
  const loginError = loginMutation.error instanceof ApiError
    ? (loginMutation.error.status === 403 && loginMutation.error.problem?.title === "Admin console required" ? t.adminConsole : loginMutation.error.status === 403 ? verificationFailureMessage(locale) : loginMutation.error.message)
    : loginMutation.error ? t.failed : null;

  const fillDemoAccount = (email: string) => {
    form.setValue("email", email, { shouldDirty: true, shouldValidate: true });
  };

  return (
    <div className="mx-auto grid max-w-6xl grid-cols-1 gap-10 lg:grid-cols-[minmax(0,0.9fr)_minmax(0,1.1fr)] lg:items-center">
      <div className="space-y-8 lg:pr-12">
        <div className="flex items-center justify-between gap-4">
          <Link aria-label={content.auth.portal.backToWebsite} className="flex w-fit items-center gap-3 rounded-lg focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" href={localePath(locale, "express/direct-b2b-delivery")}>
            <LogoMark />
            <span className="font-[family-name:var(--font-display)] text-xl font-extrabold text-stone-950">{siteConfig.name}</span>
          </Link>
          <LanguageSwitcher label={content.common.languageLabel} locale={locale} mode="cookie" />
        </div>
        <div>
          <p className="text-sm font-bold text-orange-700">{t.eyebrow}</p>
          <h1 className="mt-3 break-words font-[family-name:var(--font-display)] text-4xl font-extrabold tracking-tight text-stone-950 sm:text-5xl">{t.heading}</h1>
          <p className="mt-4 max-w-md text-lg leading-8 text-stone-600">{t.intro}</p>
        </div>

      </div>

      <Card className="w-full max-w-md justify-self-center shadow-lg shadow-stone-900/[0.06] lg:col-start-2 lg:row-span-2 lg:row-start-1">
        <CardHeader className="p-5 pb-4 sm:p-6 sm:pb-4 [&>nav]:mb-4"><AuthNavigation current="login" /><CardTitle>{t.formTitle}</CardTitle><CardDescription>{t.formDescription}</CardDescription></CardHeader>
        <CardContent className="p-5 pt-0 sm:p-6 sm:pt-0">
          <form aria-busy={loginMutation.isPending} className="space-y-4" noValidate onSubmit={form.handleSubmit((values) => {
            const turnstileToken = captcha.takeToken();
            if (turnstileToken) loginMutation.mutate({ ...values, turnstileToken });
          })}>
            {loginError ? <p className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-sm text-rose-800" role="alert">{loginError}</p> : null}
            <div className="space-y-1.5"><label className="text-sm font-bold text-stone-700" htmlFor="email">{t.emailLabel}</label><Input autoComplete="username" aria-describedby={form.formState.errors.email ? "email-error" : undefined} aria-invalid={!!form.formState.errors.email} disabled={loginMutation.isPending} id="email" type="email" {...form.register("email")} />{form.formState.errors.email ? <p id="email-error" className="text-sm text-rose-700">{form.formState.errors.email.message}</p> : null}</div>
            <div className="space-y-1.5"><label className="text-sm font-bold text-stone-700" htmlFor="password">{t.passwordLabel}</label><Input autoComplete="current-password" aria-describedby={form.formState.errors.password ? "password-error" : undefined} aria-invalid={!!form.formState.errors.password} disabled={loginMutation.isPending} id="password" type="password" {...form.register("password")} />{form.formState.errors.password ? <p id="password-error" className="text-sm text-rose-700">{form.formState.errors.password.message}</p> : null}</div>
            <Link className="block rounded text-sm font-bold text-orange-700 underline-offset-4 hover:underline focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" href="/forgot-password">{t.forgotPassword}</Link>
            <Turnstile action="login" locale={locale} {...captcha.widgetProps} />
            <Button className="w-full bg-orange-700 hover:bg-orange-800" disabled={loginMutation.isPending || !captcha.token} type="submit">{loginMutation.isPending ? <><LoaderCircle aria-hidden className="size-4 animate-spin motion-reduce:animate-none" />{t.submitting}</> : <>{t.submit}<ArrowRight aria-hidden className="size-4" /></>}</Button>
          </form>
          <div className="mt-5 border-t border-stone-200 pt-4 text-sm text-stone-600"><p>{content.auth.portal.newCustomer}</p><Link className={cn(buttonVariants({ variant: "outline" }), "mt-2 h-auto min-h-11 w-full py-2 text-center")} href="/register">{t.createAccount}</Link></div>
          <p className="mt-4 text-sm leading-5 text-stone-600">{content.auth.portal.scopeNote} <Link className="rounded font-semibold text-orange-700 underline underline-offset-4 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" href={localePath(locale, "express/contact")}>{content.auth.portal.contact}</Link></p>
          <p className="mt-3 text-sm leading-5 text-stone-500">{content.auth.portal.driverNote}</p>
          <Link className="mt-3 inline-block rounded text-sm font-semibold text-stone-700 underline underline-offset-4 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" href={localePath(locale, "express/direct-b2b-delivery")}>{content.auth.portal.backToWebsite}</Link>
        </CardContent>
      </Card>
      <div className="space-y-6 lg:col-start-1 lg:row-start-2 lg:self-start">
        <div className="grid gap-4 md:grid-cols-2">
          {t.highlights.map((highlight, index) => {
            const Icon = highlightIcons[index] ?? PackageCheck;
            return (
              <div className="flex items-start gap-3" key={highlight.title}>
                <Icon aria-hidden className="mt-1 size-5 shrink-0 text-orange-700" />
                <div><p className="font-bold text-stone-900">{highlight.title}</p><p className="mt-1 text-sm leading-6 text-stone-600">{highlight.description}</p></div>
              </div>
            );
          })}
        </div>
        {showDemoAccounts ? (
          <Card>
            <CardHeader><CardTitle>{t.demoTitle}</CardTitle><CardDescription>{t.demoDescription}</CardDescription></CardHeader>
            <CardContent className="grid gap-3 sm:grid-cols-2">
              {demoAccounts.map((account) => (
                <button className="rounded-xl border border-stone-200 bg-stone-50 p-4 text-left transition hover:border-orange-300 hover:bg-orange-50 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-orange-700" key={account.role} onClick={() => fillDemoAccount(account.email)} type="button">
                  <p className="text-sm font-bold text-stone-900">{account.role}</p><p className="mt-1 text-sm text-stone-500">{account.email}</p>
                </button>
              ))}
            </CardContent>
          </Card>
        ) : null}
      </div>
    </div>
  );
}
