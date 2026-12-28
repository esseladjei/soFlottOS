export const ENQUIRY_MAX_BODY_BYTES = 65_536;
export const ENQUIRY_BACKEND_TIMEOUT_MS = 80_000;
export const ENQUIRY_BROWSER_TIMEOUT_MS = 90_000;
export const ENQUIRY_MAX_EMAIL_LENGTH = 254;
export const ENQUIRY_MAX_FIELD_CHARACTERS = 20_000;

export function isEnquiryBodyWithinLimit(body: string) {
  return new TextEncoder().encode(body).byteLength <= ENQUIRY_MAX_BODY_BYTES;
}

export function isEnquiryEmailLengthValid(email: string) {
  return email.length <= ENQUIRY_MAX_EMAIL_LENGTH;
}

export function areEnquiryFieldLengthsValid(values: object) {
  const total = Object.values(values).reduce((length, value) => length + (typeof value === "string" ? value.length : 0), 0);
  return total <= ENQUIRY_MAX_FIELD_CHARACTERS;
}
