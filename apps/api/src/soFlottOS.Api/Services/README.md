# Services — "the business rules"

The layer that decides *what may happen*. Endpoints and controllers call these;
services use repositories or `AppDbContext` as appropriate.

* `AuthService` — login and self-service signup.
* `ClientService` — the CRM (customer records and negotiated rates).
* `OrderService` — quoting, booking, dispatching and cancelling. Booking creates
  a legacy invoice unless completed-work billing is enabled.
* `DriverService` — availability state machine, start transit, proof of delivery.
* `InvoiceService` — consecutive invoice numbers, status changes, printable detail.
* `ConsentService` — minimal cookie-consent evidence (idempotent) and its decision history.
* `PrivacyRequestService` — GDPR data-subject requests, status workflow and notification emails.
* `DataRetentionService` — background sweep that deletes expired consent records and resolved requests.
* `AdminService` — the dashboard KPIs.
* `PricingService` — base fee + km rate, minimum charge, 19% German VAT.
* `RoutingService` — distance between two points (straight line, or OpenRouteService).
* `Mapping.cs` — converts entities into the DTOs the frontend receives.
* `Security/` — password hashing (BCrypt) and JWT creation.
* `Notifications/` — outbox queue, sender and the background worker that drains it.
* `Email/` — typed transactional templates, recipient policy, durable email outbox,
  Resend transport and retrying worker. See its README for configuration and extensions.
* `BillingDocuments/` — validated invoice document generation and delivery.
* Express and Digital contract services, billing services and `Pricing/` —
  commercial agreements, completed work and pricing. See the [API guide](../../../README.md#shared-billing).
