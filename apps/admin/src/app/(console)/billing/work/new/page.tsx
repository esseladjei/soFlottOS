import { Suspense } from "react";
import { WorkForm } from "@/features/billing/work-form";
export default function Page() { return <Suspense fallback={<p>Loading…</p>}><WorkForm /></Suspense>; }
