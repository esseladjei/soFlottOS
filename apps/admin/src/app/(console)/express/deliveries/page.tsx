import { redirect } from "next/navigation";

export default function DirectDeliveriesPage() {
  redirect("/orders/new");
}
