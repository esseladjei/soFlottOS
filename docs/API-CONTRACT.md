# soFlottOS API contract (v1 MVP)

This document is the single source of truth shared by the C# backend (`apps/api`) and the
Next.js frontend (`apps/web`). Every endpoint below is implemented by a controller in
`apps/api/src/soFlottOS.Api/Controllers` and consumed by a typed client in
`apps/web/src/lib/api`.

* Base URL: `http://localhost:5235` (configured through `SOFLOTT_API_BASE_URL`).
* Auth: `Authorization: Bearer <jwt>`. The browser never sees the JWT - the Next.js
  server stores it in an HTTP-only cookie and forwards it through `/api/proxy/*`.
* Errors: RFC 7807 problem details (`{ title, detail, status, traceId, errors? }`).
* Enums are serialized as strings.
* User-facing email and SMS messages support German (`de`, default) and English (`en`).
  The Next.js proxy forwards the signed-in workspace language to the API.

## Enums

| Enum | Values |
| --- | --- |
| `UserRole` | `Admin`, `Client`, `Driver` |
| `DriverAvailability` | `Offline`, `Online`, `Busy` |
| `OrderStatus` | `Pending`, `Assigned`, `InTransit`, `Delivered`, `Cancelled` |
| `InvoiceStatus` | `Draft`, `Sent`, `Paid`, `Overdue` |
| `PaymentMethod` | `BankTransfer`, `PayPal` |
| `CargoCategory` | `Document`, `SmallBox`, `AutoPart`, `Oversized` |
| `ServiceType` | `B2BDelivery` (DLV), `ContractedRoute` (RTE), `Subcontracting` (SUB), `Recurring` (REC), `SoftwareDevelopment` (SWD), `ApiIntegration` (API), `Consulting` (CON), `DataExchange` (DTX), `Support` (SUP) |
| `TaxTreatment` | `StandardGermanVat` (19 %), `ReverseChargeEu` (0 %, §13b UStG), `NonTaxableThirdCountry` (0 %, §3a Abs. 2 UStG) |
| `CostType` | `Fixed`, `Variable`, `SemiVariable`, `OneTime` |
| `AllocationMethod` | `PerHour`, `PerKilometre`, `PerDelivery`, `PerRoute`, `PerProject`, `PerWorkingDay`, `PerStop`, `PerParcel`, `PerMonth`, `WholeAmount` |
| `PricingStrategy` | `CostPlus`, `TargetMargin`, `FixedPrice`, `RateCard` |
| `PricingUnit` | `Fixed`, `Kilometre`, `Hour`, `Day`, `Delivery`, `Stop`, `Parcel`, `Route`, `Project`, `Month` |
| `RiskAllowanceMethod` | `None`, `FixedAmount`, `PercentageOfDirectCosts`, `PercentageOfTotalCosts` |
| `CalculationStatus` | `Ok`, `Warning`, `Error` |
| `PricingAuditAction` | `Created`, `Updated`, `Deactivated`, `NewVersion`, `ManualOverride` |

## Auth - `/api/auth` (anonymous unless stated)

| Method | Route | Body | Response |
| --- | --- | --- | --- |
| POST | `/api/auth/login` | `LoginRequest` | `AuthResponse` |
| POST | `/api/auth/register/client` | `RegisterClientRequest` | `AuthResponse` |
| POST | `/api/auth/forgot-password` | `ForgotPasswordRequest` | `204` (same response whether or not the account exists) |
| POST | `/api/auth/reset-password` | `ResetPasswordRequest` | `204` |
| GET | `/api/auth/me` *(any role)* | - | `CurrentUserResponse` |

Driver accounts are created by administrators through `POST /api/admin/drivers`;
drivers cannot register themselves.

## Express contracts - `/api/admin/express/contracts` (Admin only)

| Method | Route | Body / query | Response |
| --- | --- | --- | --- |
| GET | `/api/admin/express/contracts` | `?serviceType=ContractedRoute` or `Subcontracting` | `ExpressContract[]` |
| POST | `/api/admin/express/contracts` | `SaveExpressContractRequest` | `ExpressContract` |
| PUT | `/api/admin/express/contracts/{id}` | `SaveExpressContractRequest` | `ExpressContract` |
| POST | `/api/admin/express/contracts/{id}/amendments` | reference, description, effectiveDate, signedDate, physicalReference | `ExpressContract` |
| POST | `/api/admin/express/contracts/{id}/rates/review` | pricingProfileId, effectiveFrom, effectiveTo, quantities, pricingSource | `ExpressRateReviewResponse` |
| POST | `/api/admin/express/contracts/{id}/rates` | review request fields, reviewToken, approvalReason | `ExpressContract` |
| PUT | `/api/admin/express/contracts/{id}/rates/{rateId}/end` | effectiveTo | `ExpressContract` |

Rates are non-overlapping, effective-dated snapshots of existing pricing profiles
and their rate lines. `pricingSource` is `SoFlottProfile` or `CustomerProposed`;
partner prices must be configured in a compatible pricing profile first. A review
calculates the scenario with costs effective on the rate's start date. At least
one positive quantity is required. Assigning a rate requires its review token;
the server recalculates and rejects it if the profile or result changed. Approval
requires a reason when costs are zero, the estimate is loss-making or below the
profile's minimum margin, or the calculation has warnings. Saved reviews preserve
the quantities, result, price source, approver, date and reason. Older rates have
no review. The calculation is an estimate, not a billing calculation; editing a
profile does not alter a stored snapshot. Open-ended periods may be
closed only from today onward, in Berlin time. The contract's partner and
service cannot be changed after pricing is assigned.
Direct B2B deliveries use the existing order booking endpoints, not contracts.
For recovery, GET also accepts `OnDemandDelivery` to read any records created by
the earlier implementation, but creating B2B contracts and adding amendments or
pricing to them is rejected. Existing records are not deleted.

## Clients (CRM) - `/api/clients`

| Method | Route | Roles | Response |
| --- | --- | --- | --- |
| GET | `/api/clients` | Admin | `ClientSummary[]` |
| POST | `/api/clients` | Admin | `ClientDetail` |
| GET | `/api/clients/me` | Client | `ClientDetail` |
| GET | `/api/clients/{id}` | Admin, owning Client | `ClientDetail` |
| PUT | `/api/clients/{id}` | Admin, owning Client | `ClientDetail` |

## Orders - `/api/orders`

| Method | Route | Roles | Body | Response |
| --- | --- | --- | --- | --- |
| POST | `/api/orders/quote` | Admin, Client | `QuoteOrderRequest` | `OrderQuote` |
| POST | `/api/orders` | Admin, Client | `CreateOrderRequest` | `Order` (invoice auto-created) |
| GET | `/api/orders` | Admin | `?status=` optional | `Order[]` |
| GET | `/api/orders/mine` | Client | - | `Order[]` |
| GET | `/api/orders/{id}` | Admin, owning Client, assigned Driver | - | `Order` |
| PUT | `/api/orders/{id}/assign` | Admin | `AssignOrderRequest` | `Order` |
| PUT | `/api/orders/{id}/cancel` | Admin, owning Client | - | `Order` |

## Driver - `/api/driver` (Driver role)

| Method | Route | Body | Response |
| --- | --- | --- | --- |
| GET | `/api/driver/me` | - | `DriverProfile` |
| PUT | `/api/driver/availability` | `UpdateAvailabilityRequest` | `DriverProfile` |
| GET | `/api/driver/jobs` | - | `Order[]` |
| PUT | `/api/driver/jobs/{id}/start` | - | `Order` |
| POST | `/api/driver/jobs/{id}/pod` | `ProofOfDeliveryRequest` | `Order` |

Availability rules: assigning an order sets the driver to `Busy`; submitting proof of
delivery releases the driver back to `Online` when no active jobs remain. A driver may
switch between `Online` and `Offline`, never into `Busy` manually.

## Invoices - `/api/invoices`

| Method | Route | Roles | Response |
| --- | --- | --- | --- |
| GET | `/api/invoices` | Admin (`?status=`) | `Invoice[]` |
| GET | `/api/invoices/mine` | Client | `Invoice[]` |
| GET | `/api/invoices/{id}` | Admin, owning Client | `InvoiceDetail` (printable German Rechnung) |
| PUT | `/api/invoices/{id}/status` | Admin | `Invoice` |

Changing an invoice to `Paid` stages a payment-confirmation email; changing it to
`Overdue` stages a payment reminder. `Sent`, `Paid` and `Overdue` are displayed with
distinct status indicators in the admin and client workspaces. The invoice detail
page can be printed or saved as PDF from the browser.

### Invoice numbering and tax

Invoice numbers are `{Prefix}-{SERVICE}-{Year}-{Seq}` (e.g. `SOFLOTT-DLV-2026-0007`), where
`SERVICE` is the three-letter code of the `ServiceType` in the enum table above, so the
service an invoice belongs to is visible in the number itself. Sequences are per
service and year. `Invoice` / `InvoiceDetail` carry `serviceCode`, `serviceLabel`,
`taxTreatment`, `vatRate` and `taxNote` (the legal note printed under the totals).

Tax treatment is resolved per client from the billing country unless the client has a
`taxTreatmentOverride`:

| Billing country | Treatment | VAT |
| --- | --- | --- |
| Germany | `StandardGermanVat` | 19 % |
| Ireland / other EU member state | `ReverseChargeEu` | 0 % – "Steuerschuldnerschaft des Leistungsempfängers (§13b UStG)" |
| United Kingdom, UAE, other third countries | `NonTaxableThirdCountry` | 0 % – not taxable in Germany (§3a Abs. 2 UStG) |

## Booking availability - `/api/booking-availability`

| Method | Route | Roles | Body / response |
| --- | --- | --- | --- |
| GET | `/api/booking-availability` | Admin, Client | `BookingAvailabilityResponse` |
| PUT | `/api/booking-availability` | Admin only | `SaveBookingAvailabilityRequest` / `BookingAvailabilityResponse` |

Save body: `{ scheduleEnabled: boolean, isBusy: boolean, windows: [{ dayOfWeek: number, startTime: "HH:mm", endTime: "HH:mm" }] }`.
Days are `0` (Sunday) through `6` (Saturday). Up to 28 same-day, non-overlapping
windows are supported; adjacent windows and split shifts are allowed. Start must
precede end; end can be `24:00`. Split overnight windows across two days.
Malformed/overlapping windows return `400` without modifying saved settings.

The response includes the saved fields plus `timeZone: "Europe/Berlin"`,
`canBook: boolean`, `unavailableReason: "Busy" | "OutsideHours" | null` and
`evaluatedAt` (an offset-bearing instant). Availability is evaluated by the server
using German local time, including DST. Window start is inclusive; end is exclusive.
Busy overrides all windows. An enabled empty schedule blocks all customer bookings.
The default disabled schedule and busy-off preserve existing behavior.

Customer `POST /api/orders/quote` and `POST /api/orders` return `409` with a
localized soFlott busy/unavailable notice when closed. No order, invoice or
notification is created. Admin quote/booking bypasses this restriction.
The booking form refreshes status every 15 seconds and on focus, and rechecks
before submission; server-side enforcement remains authoritative.
These windows control immediate booking acceptance, not future pickup appointments.

## Admin - `/api/admin` (Admin role)

| Method | Route | Response |
| --- | --- | --- |
| GET | `/api/admin/dashboard` | `AdminDashboard` |
| GET | `/api/admin/drivers` | `DriverProfile[]` |
| POST | `/api/admin/drivers` | `RegisterDriverRequest` | `DriverProfile` |

Admin-created orders use the same `POST /api/orders` endpoint as client bookings and
must include `clientId`; admin quote requests should include the same `clientId` to
apply the client's negotiated rates. Pickup and drop-off street, house number, postal code and city
are collected separately in the UI and saved as complete addresses. Both contact
names and phone numbers are required. All four coordinates may be omitted together;
in that case the quote contains the base fee only until address geocoding is available.
Driver profiles include completed delivery counts and gross revenue from delivered jobs.

## Cost & pricing engine - `/api/admin/pricing` (Admin role)

Centralised cost base and pricing profiles. Every entity has a `GET` list (`?includeInactive=`),
`POST` create and `PUT {id}` update; deactivation is a `PUT` with `isActive: false`. Changes are
written to the audit log.

| Method | Route | Response |
| --- | --- | --- |
| GET | `/api/admin/pricing/overview` | `PricingOverview` (counts, active profiles per service, recent calculations) |
| GET | `/api/admin/pricing/reference` | enum values + labels for UI selects |
| GET/POST/PUT | `/api/admin/pricing/cost-categories[/{id}]` | `CostCategory` |
| GET/POST/PUT | `/api/admin/pricing/cost-items[/{id}]` | `CostItem` (amount, `costType`, `allocationMethod`, validity window) |
| GET/POST/PUT | `/api/admin/pricing/vehicle-profiles[/{id}]` | `VehicleCostProfile` (derived `costPerKm`, `costPerHour`) |
| GET/POST/PUT | `/api/admin/pricing/labour-profiles[/{id}]` | `LabourCostProfile` (derived fully-loaded `costPerHour`) |
| GET/POST/PUT | `/api/admin/pricing/cost-profiles[/{id}]` | `ServiceCostProfile` (cost items + vehicle + labour bundled per service) |
| GET/POST/PUT | `/api/admin/pricing/profiles[/{id}]` | `PricingProfile` (strategy, margin, overhead %, risk allowance, min charge, unit rates, optional `clientId`) |
| POST | `/api/admin/pricing/calculate` | `PricingCalculation` – persisted calculation for a contract/order |
| POST | `/api/admin/pricing/simulate` | `PricingCalculation` – what-if, not persisted |
| GET | `/api/admin/pricing/calculations[/{id}]` | `PricingCalculation[]` – history with full breakdown |
| GET | `/api/admin/pricing/audit` | `PricingAuditEntry[]` |

Profile resolution when pricing an order or contract: a client-specific active profile for the
service type wins, otherwise the general active profile for the service type, otherwise the legacy
tariff (`max(minimumCharge, baseFee + km × ratePerKm)`). Pricing result =
direct costs (cost items + vehicle + labour × quantities) + overhead % + risk allowance → cost
base → margin per strategy → minimum charge → VAT per the client's tax treatment.

## Privacy - `/api/privacy` (GDPR / TDDDG)

Consent evidence and data-subject requests. Enums travel as strings. Consent
records carry a browser-generated random id and no IP address or user agent.
Both anonymous POST routes share a rate limit of 10 requests per minute per IP.

| Method | Route | Auth | Body / Response |
| --- | --- | --- | --- |
| POST | `/api/privacy/consent` | anonymous | `{id, previousId?, version, action: AcceptAll\|RejectOptional\|Custom, analytics, marketing, preferences}` → `204` |
| GET | `/api/privacy/consent/history` | Admin | consent records, newest first |
| POST | `/api/privacy/data-request` | anonymous | `{type: Access\|Deletion\|Correction\|Export\|Restriction\|Objection, email, fullName?, message?, locale}` → `201 {id, status, createdAt, dueAt}` |
| GET | `/api/privacy/data-request/{id}` | anonymous (id is the reference) | `{id, type, status, createdAt, dueAt, completedAt}` |
| GET | `/api/privacy/data-requests?status=` | Admin | list of requests |
| PUT | `/api/privacy/data-requests/{id}/status` | Admin | `{status: Received\|InProgress\|Completed\|Rejected, handlerNote?}` |

`dueAt` is one month after receipt (Art. 12 (3) GDPR). Consent evidence and
resolved requests are purged after `Privacy:ConsentEvidenceRetentionDays` /
`Privacy:CompletedRequestRetentionDays` (default 1095 days); open requests are
never purged. The browser reaches the anonymous routes through Next.js route
handlers under `/api/privacy/*`, which validate the payload first.

## Payload shapes

The exact TypeScript shape of every payload lives in
[`apps/web/src/types/api.ts`](../apps/web/src/types/api.ts) and mirrors the C# DTOs in
`apps/api/src/soFlottOS.Api/Dtos`.
