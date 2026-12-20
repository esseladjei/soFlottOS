# Shared service invoicing

The shared billing module uses approved, completed **selling-side work** rather
than internal costs as its invoice source. It extends the existing invoice
aggregate; historical order invoices remain accessible in the legacy screens.

## Billing workflow

In the admin application, open **Finance / Billing**:

1. Complete or record the service and its actual quantities, service period and
   completion/acceptance evidence in **Ready to invoice**.
2. Select the saved Express or Digital agreement. Its approved price snapshot
   supplies the selling price. A manual adjustment requires an explicit reason;
   never copy internal labour, vehicle or supplier costs into invoice lines.
3. Review tax treatment and approval evidence, then approve the work. Held items,
   incoming self-billing items and already-reserved work cannot be invoiced.
4. Select approved work for one payer and one tax treatment. Enter payment terms
   and the customer's buyer reference (the actual Leitweg-ID for public buyers).
   Creating a draft reserves its work. Voiding the draft releases that reservation.
5. Review the draft, then issue it. Issuance reserves a consecutive shared-billing
   number and freezes seller, buyer, service lines and totals. Both structured
   profiles and the final PDF must validate before the transaction commits.
6. Download the archived XML or PDF. Use the PDF for printing and postal delivery.
   Explicitly send it by email when appropriate, then inspect dispatch status.
   Issuance is not an email-delivery confirmation.
7. Record payments against the outstanding amount. Correct an issued invoice by
   creating and issuing a linked full correction; do not overwrite the original.

For route executions and subcontract assignments, invoice the actual quantities
from the agreed effective rate, not the route contract's estimated total.
For time-based Digital work, approve the actual hours. For a fixed milestone,
record acceptance and its agreed amount. For recurring maintenance, record each
covered service period under a unique work reference; a contract's existence
does not prove that the period was delivered.

**Prepare drafts** batches eligible approved work through the selected date,
separating payers and tax treatments. Repeating preparation does not reserve the
same work twice. Supply a genuine common buyer reference only when it applies;
otherwise fill each draft's reference individually before issuance.

For on-demand deliveries, explicitly set
`Invoicing__UseCompletedWorkBilling=true` to stop creating legacy invoices at
booking. Existing already-invoiced orders are excluded from completed-work
billing. Synchronizing deliveries captures only delivered orders with POD and
no existing invoice; the resulting work still needs approval.

Optional controlled automation is **disabled by default**:

```bash
BillingAutomation__Enabled=true
BillingAutomation__PollingIntervalSeconds=900
BillingAutomation__PaymentTermsDays=14
```

The worker captures completed deliveries and prepares drafts from already
approved work. It does not approve work, invent customer references, issue
invoices or send email. Concurrent workers use the same reservation safeguards
as manual preparation. Recurring periods must still be recorded and approved;
there is no unattended contract-to-invoice recurring scheduler.

In a partner self-billing arrangement, record the incoming partner voucher and
reconcile its amount and evidence against the work. Do not also issue an outgoing
invoice for it. An incoming German *Gutschrift* is distinct from an outgoing
invoice correction.

## Supported scope and review

- Currency: EUR. No implicit foreign-exchange conversion.
- Tax categories: German standard VAT (S), approved EU B2B reverse charge (AE),
  and approved services outside German VAT scope (O). These treatments must not
  be inferred solely from an address or mixed in one shared draft.
- Cross-border tax decisions require evidence. VAT-ID/VIES and place-of-supply
  review remain the operator's responsibility; entering a VAT ID is not a VIES
  verification. This module does not claim an automatic live VIES check.
- Full linked invoice corrections are supported. Advance/final invoice
  settlement, partial credits, payment refunds, VAT exemptions beyond the
  supported categories and non-EUR billing are not supported workflows.
- Buyer references and full company/register/contact/payment information must
  be configured before issuance. For category O, EN 16931 forbids seller/buyer
  VAT identifiers in the structured invoice; tax number and legal register
  information remain available instead.

Have the company's tax adviser approve the actual service descriptions, tax
decisions and operational process before go-live. Technical format validation
does not certify that the underlying commercial or tax facts are correct.

## Issuer settings and immutable documents

**Billing settings** stores versioned issuer details in the database.
`Invoicing` configuration supplies the initial defaults only. Replace all demo
identity, tax and bank values; include the UG's register court, register number
and managing director. Updating settings must not change previously issued
documents.

Issuance archives two `BillingArtifact` rows with their exact bytes, SHA-256
digest and validator report:

| Artifact | Contents |
| --- | --- |
| XML | CII XRechnung 3.0 profile, based on EN 16931 |
| PDF | Branded A4 PDF/A-3 with embedded Factur-X/ZUGFeRD EN 16931 CII XML |

Both use the same frozen line and monetary model, including grouped VAT
rounding. Credit aggregates are negative internally; structured type 381
correction documents correctly express positive credit amounts and reference
the original invoice number.

Downloads return archived bytes after a digest check, never regenerated files.
Legacy invoices are not retroactively converted from today's company data.
Only admins and the linked customer account can download an issued invoice;
drivers and unrelated customers cannot. Dispatch controls are admin-only.

PDF postal delivery does not replace legally required structured electronic
delivery. Do not describe a normal PDF alone as an EN 16931 electronic invoice.
Customers must retain the structured original as well as any printed copy.

## Deployment

Invoice generation and validation run **locally**, not through a document SaaS.
The API Dockerfile installs Java 21 and downloads Mustang CLI **2.26.0**, pinned
to SHA-256
`42d7868cb68264874a7b8cab4c3587b03b23ccc7cd72373da917f66758bb9736`.
The Apache-licensed CLI contains the independent CII/XRechnung/EN 16931 validator,
FOP renderer, embedded fonts and veraPDF PDF/A validation.

For a non-container API installation, install Java 21 and the same verified JAR,
then configure the API process:

```bash
BillingDocuments__JavaPath=/absolute/path/to/java
BillingDocuments__MustangJarPath=/absolute/path/to/Mustang-CLI-2.26.0.jar
BillingDocuments__TimeoutSeconds=120
```

The default JAR path is `/opt/billing/Mustang-CLI-2.26.0.jar`. Missing runtime,
timeouts, generation failures or invalid reports block issuance. There is no
unvalidated fallback. Temporary directories are private and removed after
processing; monitor cleanup errors. Generation is bounded to two concurrent
jobs per API process; reserve memory for Java alongside .NET and PostgreSQL.
Upgrade the pinned validator deliberately and rerun the real validation tests
before accepting new output.

Apply the billing EF migrations before enabling the new workflow. Back up
invoice snapshots, source work, number counters, artifacts, validation reports
and payment records together. Database persistence and immutability through the
application are not, on their own, a complete GoBD archive: configure restricted
access, backups, audit/retention policies and recovery drills for accounting.

## Email delivery

Configure the existing transactional-email outbox as documented in
`../Email/README.md`. `Email:Enabled=false` explicitly blocks manual dispatch
rather than claiming success. The email attaches the exact archived PDF and
XRechnung XML; it does not render a second, potentially different invoice.
The email uses the frozen issuer and the linked account's German/English locale.

One dispatch is staged per invoice and normalized recipient. Repeating the same
request returns that dispatch, without creating another message. Background
retries retain the original payload and provider idempotency key.

`Pending` and `Processing` mean queued/in progress. `Sent` means accepted by the
email provider, **not delivered to the inbox**. Failed dispatches require
operator review of provider history before any manual recovery; repeated send
clicks do not bypass the idempotency safeguard. Webhook delivery/bounce tracking
and Peppol transport are not included.

## Verification

The regular API suite tests reservations, frozen snapshots, corrections,
payments, document authorization/integrity and immutable outbox attachments.
The real document-engine test also validates all supported tax treatments,
credits, itemized rate-card pricing with allowances/minimums, negative discount
quantities, unit-price precision and a multi-page invoice with Mustang and veraPDF.

```bash
BILLING_TEST_POSTGRES='Host=localhost;Database=billing_test_invoicing;Username=testuser;Password=testpassword' \
BILLING_TEST_JAVA=/absolute/path/to/java \
BILLING_TEST_MUSTANG=/absolute/path/to/Mustang-CLI-2.26.0.jar \
  npm run test:api
```

PostgreSQL tests migrate and write only to an explicitly configured database
whose name starts with `billing_test_`. Use a disposable test instance, not a
production connection. They verify competing work reservations and numbering
rollback/retry against the actual PostgreSQL provider.
Without these environment variables, the external-engine and PostgreSQL tests
are skipped. `.github/workflows/billing.yml` provides both in CI.
Optional `BILLING_TEST_ARTIFACTS` writes **synthetic test data only** to the named
directory for visual inspection; do not use production customer data in tests.
