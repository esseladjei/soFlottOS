# API helpers

Server-side backend/proxy helpers and browser `apiFetch` error handling.

Backend connection failures return a generic 503 response; diagnostic details
are recorded in server logs.

The backend adapter forwards the selected `soflott_locale` cookie as
`X-App-Locale` on all auth and proxied requests, with German as the default.
The API remembers supported selections for the authenticated account so future
transactional emails/SMS use the recipient's language even when another role
initiates the event. No booking page changes are required.
