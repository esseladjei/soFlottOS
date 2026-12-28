import assert from "node:assert/strict";
import test from "node:test";
import {
  ENQUIRY_BACKEND_TIMEOUT_MS,
  ENQUIRY_BROWSER_TIMEOUT_MS,
  ENQUIRY_MAX_EMAIL_LENGTH,
  ENQUIRY_MAX_FIELD_CHARACTERS,
  ENQUIRY_MAX_BODY_BYTES,
  areEnquiryFieldLengthsValid,
  isEnquiryBodyWithinLimit,
  isEnquiryEmailLengthValid,
} from "./enquiry-limits.ts";

test("enquiry request byte limits and timeout budgets leave room for verification and delivery", () => {
  assert.equal(ENQUIRY_MAX_BODY_BYTES, 65_536);
  assert.equal(ENQUIRY_BACKEND_TIMEOUT_MS, 80_000);
  assert.equal(ENQUIRY_BROWSER_TIMEOUT_MS, 90_000);
  assert.equal(isEnquiryBodyWithinLimit("x".repeat(ENQUIRY_MAX_BODY_BYTES)), true);
  assert.equal(isEnquiryBodyWithinLimit("x".repeat(ENQUIRY_MAX_BODY_BYTES + 1)), false);
  assert.equal(isEnquiryBodyWithinLimit("é".repeat(ENQUIRY_MAX_BODY_BYTES / 2)), true);
  assert.equal(isEnquiryBodyWithinLimit("é".repeat(ENQUIRY_MAX_BODY_BYTES / 2 + 1)), false);
});

test("enquiry field validation enforces email and aggregate character limits", () => {
  assert.equal(ENQUIRY_MAX_EMAIL_LENGTH, 254);
  assert.equal(ENQUIRY_MAX_FIELD_CHARACTERS, 20_000);
  assert.equal(isEnquiryEmailLengthValid("x".repeat(254)), true);
  assert.equal(isEnquiryEmailLengthValid("x".repeat(255)), false);
  assert.equal(areEnquiryFieldLengthsValid({ name: "x".repeat(10_000), message: "x".repeat(10_000) }), true);
  assert.equal(areEnquiryFieldLengthsValid({ name: "x".repeat(10_000), message: "x".repeat(10_001) }), false);
});
