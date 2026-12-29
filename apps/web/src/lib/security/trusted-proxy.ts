import { createHash, timingSafeEqual } from "node:crypto";
import { isIP } from "node:net";

export function trustedProxyHeaders(request: Request): Record<string, string> {
  const secret = process.env.TURNSTILE_PROXY_SECRET;
  const adapterSecret = process.env.TURNSTILE_ADAPTER_SECRET;
  if (!secret || !adapterSecret || secret.length < 32 || adapterSecret.length < 32 || secret === adapterSecret) return {};
  const supplied = request.headers.get("x-soflott-proxy-key") ?? "";
  const hash = (value: string) => createHash("sha256").update(value).digest();
  if (!timingSafeEqual(hash(secret), hash(supplied))) {
    console.warn("Trusted visitor-IP forwarding rejected: missing or invalid origin credential.");
    return {};
  }
  const address = request.headers.get("cf-connecting-ip") ?? "";
  if (!isIP(address)) {
    console.warn("Trusted visitor-IP forwarding rejected: malformed client IP.");
    return {};
  }
  return { "X-Soflott-Adapter-Key": adapterSecret, "X-Soflott-Client-IP": address };
}

export function validTurnstileToken(value: unknown): value is { turnstileToken: string } {
  return typeof value === "object" && value !== null && "turnstileToken" in value &&
    typeof value.turnstileToken === "string" && value.turnstileToken.trim().length > 0 && value.turnstileToken.length <= 2048;
}

export function verificationFailure(request: Request) {
  console.warn("Turnstile rejected.", { reason: "missing_or_malformed_token", path: new URL(request.url).pathname, requestId: crypto.randomUUID() });
  return Response.json({ title: "Forbidden", detail: "Security verification failed. Please complete a new challenge.", status: 403 },
    { status: 403, headers: { "cache-control": "no-store" } });
}

export function originAllowed(request: Request, origin: string | null): boolean {
  if (!origin) return true;
  const configured: string[] = [];
  for (const [name, value] of [
    ["SOFLOTT_ALLOWED_ORIGINS", process.env.SOFLOTT_ALLOWED_ORIGINS],
    ["NEXT_PUBLIC_SITE_URL", process.env.NEXT_PUBLIC_SITE_URL],
  ] as const) {
    for (const entry of (value ?? "").split(",").map((item) => item.trim()).filter(Boolean)) {
      try {
        const url = new URL(entry);
        if (!["http:", "https:"].includes(url.protocol)) throw new Error("Invalid origin protocol");
        configured.push(url.origin);
      } catch {
        console.error("Enquiry origin configuration contains an invalid URL.", { setting: name });
      }
    }
  }
  const allowed = configured.length > 0 || process.env.NODE_ENV === "production" ? configured : [new URL(request.url).origin];
  if (configured.length === 0 && process.env.NODE_ENV === "production") {
    console.warn("Enquiry origin configuration is missing or invalid; rejecting requests with an Origin header. Set NEXT_PUBLIC_SITE_URL and SOFLOTT_ALLOWED_ORIGINS to public origins.");
  }
  if (allowed.includes(origin)) return true;
  let receivedOrigin = "invalid";
  try {
    const url = new URL(origin);
    if (origin.length <= 2048 && ["http:", "https:"].includes(url.protocol)) receivedOrigin = url.origin;
  } catch {
    // Do not log untrusted malformed headers.
  }
  console.warn("Enquiry origin rejected: add the public origin to SOFLOTT_ALLOWED_ORIGINS or correct NEXT_PUBLIC_SITE_URL.", {
    receivedOrigin, allowedOrigins: allowed,
  });
  return false;
}

export async function readLimitedText(request: Request, maxBytes: number): Promise<string | null> {
  const declared = Number(request.headers.get("content-length"));
  if (Number.isFinite(declared) && declared > maxBytes) {
    await request.body?.cancel();
    return null;
  }
  if (!request.body) return "";
  const reader = request.body.getReader();
  const decoder = new TextDecoder();
  let received = 0;
  let text = "";
  for (;;) {
    const { done, value } = await reader.read();
    if (done) break;
    received += value.byteLength;
    if (received > maxBytes) {
      await reader.cancel();
      return null;
    }
    text += decoder.decode(value, { stream: true });
  }
  return text + decoder.decode();
}
