# Auth feature

Login and registration forms. The browser posts to Next.js route handlers, which call the backend server-side and store the JWT in an HTTP-only cookie.
Only business customers can register publicly; administrators create driver accounts in the admin console.

The public header and footer expose a discreet Direct B2B login link.
Registration prompts and the account panel belong only to the Direct B2B
delivery page; the Express overview introduces the account within that service's
card. Contracted routes, subcontracting and Digital keep their enquiry flows.
Login and registration explicitly describe this scope and link other Express
customers to the team. `PortalLink` carries the selected language into the
portal using the existing locale-cookie policy, including marketing CTAs.
Login and registration share explicit navigation; registration groups the
required fields into login details, company details and billing address.
API failures remain visible in the forms, and development accounts are only
filled when a development preset is selected.

`/forgot-password` and `/reset-password` are public for every role, including
visitors with an existing session. Recovery never signs the user in automatically.
The reset token is read from the URL fragment and sent only in the POST body;
successful reset clears the session cookie/cache and removes the fragment.
New-password forms share the backend's 8-character/72-UTF-8-byte complexity
policy and localized English/German hints, validation, feedback and confirmation.
Login continues to accept legacy passwords. Backend recovery tokens, encrypted
outbox content, session revocation and deployment requirements are documented in
`apps/api/src/soFlottOS.Api/Services/Security/README.md`.

Run focused schema tests with Node 22.18+ or 24+:
`node --test apps/web/src/features/auth/schemas.test.mjs`.
