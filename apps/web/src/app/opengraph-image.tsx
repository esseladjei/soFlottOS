import { socialImage } from "@/features/marketing/lib/social-image";

export const size = { width: 1200, height: 630 };
export const contentType = "image/png";
export const alt = "soFlott Express";

export default function OpenGraphImage() {
  return socialImage("express", "de");
}
