import { NextResponse } from "next/server";
import { z } from "zod";
import { forwardPublicPrivacyCall } from "@/lib/api/backend";
import { originAllowed, readLimitedText, trustedProxyHeaders, validTurnstileToken, verificationFailure } from "@/lib/security/trusted-proxy";
import { ENQUIRY_BACKEND_TIMEOUT_MS, ENQUIRY_MAX_BODY_BYTES } from "@/features/marketing/lib/enquiry-limits";

const schema = z.object({
  kind: z.enum(["contact", "digital-proposal"]),
  topic: z.enum(["general", "express", "digital"]),
  expressType: z.enum(["direct", "routes", "subcontracting"]),
  values: z.record(z.string().max(30), z.string().max(5000)),
  consent: z.literal(true),
  turnstileToken: z.string(),
  submissionId: z.uuid(),
});

export async function POST(request: Request) {
  const headers = { "cache-control": "no-store" };
  const origin = request.headers.get("origin");
  if (!originAllowed(request, origin)) {
    return NextResponse.json({ title: "Cross-origin enquiry rejected", code: "ENQUIRY_ORIGIN_REJECTED", status: 403 }, { status: 403, headers });
  }
  const body = await readLimitedText(request, ENQUIRY_MAX_BODY_BYTES);
  if (body === null) {
    return NextResponse.json({ title: "Enquiry is too large", status: 413 }, { status: 413, headers });
  }
  let input: unknown;
  try {
    input = JSON.parse(body);
  } catch (error) {
    if (!(error instanceof SyntaxError)) throw error;
    return NextResponse.json({ title: "Invalid enquiry JSON", status: 400 }, { status: 400, headers });
  }
  const payload = schema.safeParse(input);
  if (!validTurnstileToken(input)) return verificationFailure(request);
  if (!payload.success) {
    return NextResponse.json({ title: "Invalid enquiry", status: 400 }, { status: 400, headers });
  }
  return forwardPublicPrivacyCall("/api/enquiries", {
    method: "POST",
    signal: AbortSignal.timeout(ENQUIRY_BACKEND_TIMEOUT_MS),
    headers: trustedProxyHeaders(request),
    body: JSON.stringify({ ...payload.data, division: "digital" }),
  });
}
