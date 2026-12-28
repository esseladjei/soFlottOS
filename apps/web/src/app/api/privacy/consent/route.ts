import { NextResponse } from "next/server";
import { consentEvidenceSchema } from "@/features/privacy/lib/schemas";
import { forwardPublicPrivacyCall } from "@/lib/api/backend";
import { trustedProxyHeaders } from "@/lib/security/trusted-proxy";

const invalid = () =>
  NextResponse.json({ title: "Invalid consent record", status: 400 }, { status: 400, headers: { "cache-control": "no-store" } });

// Stores the proof of a cookie decision without trusting browser-supplied IPs.
export async function POST(request: Request) {
  const payload = consentEvidenceSchema.safeParse(await request.json().catch(() => null));
  if (!payload.success) {
    return invalid();
  }

  return forwardPublicPrivacyCall("/api/privacy/consent", {
    method: "POST",
    headers: trustedProxyHeaders(request),
    body: JSON.stringify(payload.data),
  });
}
