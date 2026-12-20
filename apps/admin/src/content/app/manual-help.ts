import type { Locale } from "@/i18n/config";

export interface ManualSection {
  id: string;
  title: string;
  paragraphs: string[];
  links: { label: string; href: string }[];
}

interface ManualHelp {
  title: string;
  description: string;
  contents: string;
  search: string;
  searchHint: string;
  noResults: string;
  manual: string;
  pricing: string;
  sections: ManualSection[];
}

export const manualHelp: Record<Locale, ManualHelp> = {
  en: {
    title: "Help",
    description: "A practical guide to dispatch, contracts, pricing and billing.",
    contents: "On this page",
    search: "Search the guide",
    searchHint: "Search titles and text. Select a result to jump to that section.",
    noResults: "No matching sections. Try another word.",
    manual: "Application manual",
    pricing: "Costing and pricing guide",
    sections: [
      {
        id: "quick-start",
        title: "Quick start",
        paragraphs: [
          "Sign in with an administrator account. Create or check the customer, then book a direct delivery or record an Express or Digital agreement. Set up the agreed price before recording contract work.",
          "For completed work, review quantities and evidence in Ready to invoice, approve eligible work, create a draft and review it before issuing. Issuing and sending are separate actions.",
        ],
        links: [{ label: "Dashboard", href: "/" }, { label: "Customers", href: "/clients" }, { label: "Ready to invoice", href: "/billing/work" }],
      },
      {
        id: "dispatch",
        title: "Dashboard and direct deliveries",
        paragraphs: [
          "The dashboard shows active orders, driver availability, delivery counts and financial indicators. Choose an online or busy driver in the assignment selector; open the order number to inspect its details.",
          "For a new direct delivery, select the customer, enter pickup and drop-off contacts, cargo and instructions, review the route and quote, then book. Customers can also book and follow their orders in the separate client portal. Booking availability applies to customer bookings; admin dispatch is a separate workflow.",
          "The driver uses the separate driver portal to go online, mark pickup and submit proof of delivery with recipient and signature. The normal progression is pending, assigned, in transit and delivered; orders can also be cancelled. Open an order to check its status and proof. A delivered order with proof can be synced to billing when it has no existing invoice.",
        ],
        links: [{ label: "Dashboard and assignment", href: "/" }, { label: "Book a delivery", href: "/orders/new" }, { label: "Drivers", href: "/drivers" }],
      },
      {
        id: "customers-drivers",
        title: "Customers and driver accounts",
        paragraphs: [
          "Create a business partner in Customers; open its record to edit contact and billing address, tax ID, delivery instructions, default delivery charges and the tax-treatment override. Review country and tax details before billing. A CRM record alone is not a portal login.",
          "Drivers creates a driver account directly with name, email, password, phone and optional vehicle description. Share credentials securely. Drivers manage their online/offline status in their portal; assignment sets busy automatically. The screen shows workload and availability.",
          "Administrator accounts are provisioned by the system administrator, not through public registration or this console. This console has no invitation or account-disable control. Contact the system administrator for access changes; do not assume creating a customer sends an invitation or disables an existing login.",
        ],
        links: [{ label: "Customers", href: "/clients" }, { label: "Drivers", href: "/drivers" }],
      },
      {
        id: "booking-availability",
        title: "Booking availability and cutoffs",
        paragraphs: [
          "In Availability, busy pauses all customer bookings. Enable the weekly schedule to accept bookings only inside the listed windows. Times use Europe/Berlin; the start is inclusive and the end is exclusive. A day without a window is closed.",
          "Use 24-hour times, split overnight periods across two days and avoid overlapping windows. An enabled empty schedule blocks bookings. When the schedule is disabled, bookings are accepted at any time unless busy is on. These are booking cutoffs, not a driver shift schedule or route manifest.",
        ],
        links: [{ label: "Booking availability", href: "/availability" }],
      },
      {
        id: "express-contracts",
        title: "Express routes and subcontracting",
        paragraphs: [
          "In Contracted routes or Subcontracting, create the agreement with its business partner, service, dates, status and document reference. Status records the agreement state; it does not generate or stop jobs. The contracting partner is the payer.",
          "After saving, choose a pricing profile or enter custom agreed rates and effective dates. A profitability calculation is optional. Saved prices and cost configuration are frozen; use the saved contract calculator for the relevant service date. Close an open period and add a new period for a price change.",
          "Record amendments with a unique reference, effective date and description; a price change also needs a new pricing period. Record completed work separately in billing using the approved effective agreement. Automatic route schedules, manifests and carrier statement reconciliation are not implemented.",
        ],
        links: [{ label: "Contracted routes", href: "/express/contracted-routes" }, { label: "Subcontracting", href: "/express/subcontracting" }, { label: "Record completed work", href: "/billing/work/new" }],
      },
      {
        id: "digital-contracts",
        title: "Digital opportunities and contracts",
        paragraphs: [
          "Track an opportunity with its source, status, partners, expected value, proposed rate and notes. To progress it into a contract, create a contract in the contract register and select the opportunity; the opportunity itself is not an invoice or an automatically converted agreement.",
          "Enter the contracting party, scope, dates, billing method, status, currency and document reference. Assign an active compatible Digital pricing profile to an effective period. Saved rates are frozen; close the period and assign another for changes. Contract work is entered as a timesheet, milestone or recurring completed period. Billing uses the contract client as payer, not an intermediary or end client automatically.",
        ],
        links: [{ label: "Digital opportunities", href: "/digital/opportunities" }, { label: "Digital contracts", href: "/digital/contracts" }, { label: "Pricing profiles", href: "/pricing/profiles" }],
      },
      {
        id: "billing-work",
        title: "Record and review completed work",
        paragraphs: [
          "In Ready to invoice, sync eligible delivered orders with proof of delivery. For contract work choose Add completed work or start from the agreement. Select the service, work type and saved contract, then enter the service period, actual quantity and unit, reference, description and completion or acceptance evidence. The period cannot be in the future.",
          "For multi-component agreements enter actual quantities for each applicable component. The primary quantity is filled automatically and must match if entered again. Prices come from the approved effective EUR agreement, not the current editable profile. Manual work instead requires a net unit price and a reason.",
          "Select and review the tax treatment. Reverse charge requires an EU-format VAT ID and recorded verification evidence; third-country treatment also requires tax-decision evidence. Independently review the facts and validate VAT IDs: this application does not perform a live VIES check.",
          "Approve with evidence or hold with a reason; held work can be approved after review. Self-billed work cannot be put on an outgoing invoice. Once approved, record the incoming settlement reference, date, evidence and matching gross amount; hold any difference for external reconciliation.",
        ],
        links: [{ label: "Ready to invoice", href: "/billing/work" }, { label: "Add completed work", href: "/billing/work/new" }],
      },
      {
        id: "billing-invoices",
        title: "Draft, issue and send invoices",
        paragraphs: [
          "Select approved outgoing work for the same customer, service and tax treatment, enter payment terms and a buyer reference, then create a draft. A draft reserves its work; voiding it releases the work. Alternatively prepare draft batches through a date: eligible approved outgoing work is grouped by customer and tax treatment. Held, self-billed and already allocated work are excluded. Review each draft and add its own buyer reference if needed.",
          "Check the buyer and issuer, lines, service dates, tax and totals. Save the buyer reference, such as a purchase order or public buyer Leitweg-ID, before issuing. Draft party details are provisional. Issue creates the numbered invoice and freezes its details and documents. A draft print is a watermarked preview, not an issued invoice.",
          "Download the archived PDF or XML, or print the issued PDF. Issuing does not send it. Enter the billing email and send separately; check pending, processing, failed or accepted-by-provider status. Provider acceptance is not proof of delivery to the recipient. Email is disabled by default and requires configured delivery on the API.",
          "For eligible issued invoices, record partial or full payments with amount, reference and date. A correction creates a linked full credit draft with a reason; review and issue that draft separately. It is not an edit to the original or a partial adjustment. Review the balance and follow your external accounting process.",
        ],
        links: [{ label: "Billing invoices", href: "/billing/invoices" }, { label: "Ready to invoice", href: "/billing/work" }, { label: "Issuer settings", href: "/billing/settings" }],
      },
      {
        id: "billing-setup",
        title: "Issuer settings and legacy invoices",
        paragraphs: [
          "In Billing settings maintain the issuer name, address, contact, bank and registration details. Enter a tax number or VAT ID. The UG requires its contact details, IBAN, registration court and number, and managing director before issue. Issued invoices retain their own issuer snapshot.",
          "The API setting Invoicing:UseCompletedWorkBilling defaults to false. With it off, direct bookings retain legacy order invoice creation; when enabled, new bookings wait for completed-work billing. Sync excludes orders already invoiced. Existing legacy invoices remain in their separate view.",
          "Production issuance requires the configured local Java/Mustang document engine and its validation tools. A missing runtime or validation failure blocks issuance; ask the system administrator to repair the service rather than treating a draft as a compliant invoice.",
        ],
        links: [{ label: "Issuer settings", href: "/billing/settings" }, { label: "Legacy invoices", href: "/invoices" }, { label: "Billing invoices", href: "/billing/invoices" }],
      },
      {
        id: "checklists",
        title: "Daily and month-end checklists",
        paragraphs: [
          "Daily: check availability and active orders; assign drivers; review delivery status and proof; sync completed deliveries; record and review other completed work; hold exceptions with a reason.",
          "Month-end: check periods, actual quantities, customer details, tax evidence and self-billing settlements. Approve eligible work, prepare and review drafts, enter buyer references, issue, send and check provider status. Record payments and handle corrections where needed. Reconcile accounts and file taxes outside this application.",
        ],
        links: [{ label: "Dashboard", href: "/" }, { label: "Ready to invoice", href: "/billing/work" }, { label: "Invoices", href: "/billing/invoices" }],
      },
      {
        id: "troubleshooting",
        title: "Troubleshooting and boundaries",
        paragraphs: [
          "A delivery missing from billing: confirm it is delivered, has proof and has no legacy invoice, then sync again. A draft selection fails: check approval, payer, service and tax treatment; self-billed or reserved work cannot be selected. A contract price fails: check the service date, approved EUR pricing period and all actual quantities.",
          "Issue blocked: save the buyer reference and check issuer, customer, tax evidence and the document runtime. An email pending or failed: inspect dispatch status and ask the administrator to check the email configuration. An accepted status means the provider accepted it, not that the recipient read it.",
          "You do not need an ERP for the basic workflows in this guide. Pricing and simulator costs and profit are estimates, not actual bookkeeping. This sales and operations system does not provide purchase-receipt processing, a complete expense ledger, bank reconciliation, a general ledger, annual financial statements or tax filing. Work with your accountant separately. Contract route schedules, manifests and carrier statement reconciliation remain external.",
        ],
        links: [{ label: "Ready to invoice", href: "/billing/work" }, { label: "Invoice list", href: "/billing/invoices" }, { label: "Pricing audit", href: "/pricing/audit" }],
      },
      {
        id: "local-demo",
        title: "Local demo walkthrough",
        paragraphs: [
          "For a local development database only, follow the repository setup and run npm run seed:demo from the repository root. The command is restricted to Development and loopback soflott_db, soflott_demo or test databases. It preserves existing changes and can be rerun; a password mismatch stops it. It does not change issuer settings or booking availability.",
          "The generated credentials are in the gitignored .local/demo-credentials.json, protected with file mode 0600. Use admin.demo@example.test in the admin app, and customer.demo@example.test or driver.demo@example.test in the web portals. Treat the credentials as secrets and do not commit them.",
          "Find synthetic DEV-DEMO-* customers in Germany, Ireland and the UK, two Express and three Digital agreements, saved rates, client-scoped profiles, cost bundles and a route simulation. The five deliveries cover pending, assigned, in transit, delivered with proof, and cancelled. Use Sync deliveries to import the delivered order.",
          "In Ready to invoice inspect approved route work, a held parcel job, pending EU hours, approved UK API work, approved self-billing and a settled voucher. Open the draft holding maintenance work and check its periods, quantities, buyer reference and tax. Review the hold and self-billing paths without issuing.",
          "The seed creates drafts only, no issued invoices or payments, and starts no external messaging or document runtime. To test issuing, downloads, printing, payments and corrections locally, configure complete fictional TEST issuer details in Billing settings and the local Java/Mustang runtime. Any resulting demo document is for testing only: never send or use it for real trading or tax. Production requires actual, reviewed issuer and customer details.",
        ],
        links: [{ label: "Express contracts", href: "/express/contracted-routes" }, { label: "Digital contracts", href: "/digital/contracts" }, { label: "Ready to invoice", href: "/billing/work" }, { label: "Drafts", href: "/billing/invoices" }],
      },
      {
        id: "access-privacy",
        title: "Sign-in, language and privacy",
        paragraphs: [
          "The console requires an admin account. When running locally, open localhost:3001 for admin, localhost:3000/client for the customer portal or localhost:3000/driver for the driver portal. Use Forgot password on the login screen; the same response is shown whether an account exists or not. Reset links expire after 30 minutes and can be used once. Password recovery email requires configured email delivery; when email is disabled no reset message is sent.",
          "Use the language switcher for English or German. Limit access to customer data, delivery signatures, billing details and evidence to authorised staff. Privacy requests are handled through the public privacy process; this console does not expose a privacy-request management screen.",
        ],
        links: [{ label: "Sign in", href: "/login" }, { label: "Forgot password", href: "/forgot-password" }],
      },
    ],
  },
  de: {
    title: "Hilfe",
    description: "Ein praktischer Leitfaden für Disposition, Verträge, Kalkulation und Abrechnung.",
    contents: "Auf dieser Seite",
    search: "Leitfaden durchsuchen",
    searchHint: "Titel und Texte durchsuchen. Ein Ergebnis führt zum Abschnitt.",
    noResults: "Keine passenden Abschnitte. Versuchen Sie einen anderen Begriff.",
    manual: "Anwendungshandbuch",
    pricing: "Leitfaden für Kosten und Preise",
    sections: [
      {
        id: "quick-start",
        title: "Schnellstart",
        paragraphs: [
          "Melden Sie sich mit einem Administratorkonto an. Legen Sie den Kunden an oder prüfen Sie ihn. Buchen Sie eine Direktlieferung oder erfassen Sie eine Express- oder Digital-Vereinbarung. Vereinbaren und speichern Sie den Preis vor der Leistungserfassung.",
          "Prüfen Sie abgeschlossene Leistungen mit Mengen und Nachweisen in der Abrechnungsübersicht. Geben Sie geeignete Leistungen frei, erstellen und prüfen Sie einen Entwurf und stellen Sie ihn aus. Ausstellung und Versand sind getrennte Schritte.",
        ],
        links: [{ label: "Dashboard", href: "/" }, { label: "Kunden", href: "/clients" }, { label: "Abrechnungsübersicht", href: "/billing/work" }],
      },
      {
        id: "dispatch",
        title: "Dashboard und Direktlieferungen",
        paragraphs: [
          "Das Dashboard zeigt aktive Aufträge, Fahrerverfügbarkeit, Lieferzahlen und Finanzkennzahlen. Weisen Sie über die Auswahl einen verfügbaren oder beschäftigten Fahrer zu. Über die Auftragsnummer öffnen Sie die Details.",
          "Für eine Direktlieferung wählen Sie den Kunden und erfassen Abhol- und Zustellkontakte, Fracht und Hinweise. Prüfen Sie Route und Angebot und buchen Sie. Kunden können im separaten Kundenportal selbst buchen und ihre Aufträge verfolgen. Die Buchungsverfügbarkeit betrifft Kundenbuchungen; die Disposition durch Admins ist ein eigener Ablauf.",
          "Im separaten Fahrerportal meldet sich der Fahrer online, bestätigt die Abholung und erfasst den Zustellnachweis mit Empfänger und Unterschrift. Der normale Ablauf ist ausstehend, zugewiesen, unterwegs und zugestellt; Aufträge können auch storniert werden. Im Auftrag sehen Sie Status und Nachweis. Zugestellte Aufträge mit Nachweis können ohne bestehende Rechnung in die Abrechnung synchronisiert werden.",
        ],
        links: [{ label: "Dashboard und Zuweisung", href: "/" }, { label: "Lieferung buchen", href: "/orders/new" }, { label: "Fahrer", href: "/drivers" }],
      },
      {
        id: "customers-drivers",
        title: "Kunden und Fahrerkonten",
        paragraphs: [
          "Legen Sie Geschäftspartner unter Kunden an. Im Datensatz bearbeiten Sie Kontakt und Rechnungsanschrift, Steuer-ID, Lieferhinweise, Standard-Lieferpreise und die abweichende Steuerbehandlung. Prüfen Sie Land und Steuerdaten vor der Abrechnung. Ein CRM-Datensatz allein ist kein Portalzugang.",
          "Unter Fahrer erstellen Sie direkt ein Fahrerkonto mit Name, E-Mail, Passwort, Telefon und optionaler Fahrzeugbeschreibung. Übermitteln Sie Zugangsdaten sicher. Fahrer steuern im Portal ihren Online-/Offline-Status; eine Zuweisung setzt automatisch beschäftigt. Die Übersicht zeigt Auslastung und Verfügbarkeit.",
          "Administratorkonten werden durch die Systemadministration eingerichtet, nicht über die öffentliche Registrierung oder diese Konsole. Diese Konsole bietet keine Einladung und keine Kontodeaktivierung. Wenden Sie sich für Zugangsänderungen an die Systemadministration. Die Kundenanlage versendet keine Einladung und deaktiviert keinen bestehenden Zugang.",
        ],
        links: [{ label: "Kunden", href: "/clients" }, { label: "Fahrer", href: "/drivers" }],
      },
      {
        id: "booking-availability",
        title: "Buchungsverfügbarkeit und Annahmeschluss",
        paragraphs: [
          "Unter Verfügbarkeit pausiert Auslastung alle Kundenbuchungen. Mit aktiviertem Wochenplan sind Buchungen nur innerhalb der Zeitfenster möglich. Die Zeiten gelten für Europe/Berlin; der Beginn zählt zum Fenster, das Ende nicht. Tage ohne Fenster sind geschlossen.",
          "Verwenden Sie das 24-Stunden-Format, teilen Sie Nachtzeiten auf zwei Tage und vermeiden Sie Überschneidungen. Ein aktivierter leerer Plan sperrt alle Buchungen. Ist der Plan deaktiviert, sind Buchungen jederzeit möglich, sofern Auslastung nicht aktiviert ist. Dies sind Buchungsgrenzen, kein Schichtplan oder Tourmanifest.",
        ],
        links: [{ label: "Buchungsverfügbarkeit", href: "/availability" }],
      },
      {
        id: "express-contracts",
        title: "Express-Touren und Subunternehmer",
        paragraphs: [
          "Erfassen Sie unter Vertragstouren oder Subunternehmerleistungen den Vertrag mit Geschäftspartner, Leistung, Daten, Status und Dokumentreferenz. Der Status dokumentiert den Vertragsstand und erzeugt oder stoppt keine Aufträge. Der Vertragspartner ist Rechnungsempfänger.",
          "Wählen Sie nach dem Speichern ein Preisprofil oder individuelle vereinbarte Preise und den Gültigkeitszeitraum. Die Wirtschaftlichkeitsprüfung ist optional. Gespeicherte Preise und Kostenkonfiguration sind festgeschrieben; verwenden Sie den Vertragsrechner für den Leistungstag. Beenden Sie einen offenen Zeitraum und legen Sie für Preisänderungen einen neuen an.",
          "Erfassen Sie Änderungen mit eindeutiger Referenz, Gültigkeitsdatum und Beschreibung. Eine Preisänderung benötigt zusätzlich einen neuen Preiszeitraum. Abgeschlossene Leistungen erfassen Sie separat zur freigegebenen gültigen Vereinbarung in der Abrechnung. Automatische Tourpläne, Manifeste und die Abstimmung von Abrechnungen des Auftraggebers sind nicht implementiert.",
        ],
        links: [{ label: "Vertragstouren", href: "/express/contracted-routes" }, { label: "Subunternehmerleistungen", href: "/express/subcontracting" }, { label: "Leistung erfassen", href: "/billing/work/new" }],
      },
      {
        id: "digital-contracts",
        title: "Digital-Verkaufschancen und Verträge",
        paragraphs: [
          "Verwalten Sie eine Verkaufschance mit Quelle, Status, Partnern, erwartetem Wert, vorgeschlagenem Satz und Notizen. Erstellen Sie für die Weiterführung einen Vertrag im Vertragsregister und wählen Sie die Verkaufschance aus. Die Verkaufschance ist weder Rechnung noch automatisch umgewandelter Vertrag.",
          "Erfassen Sie Vertragspartner, Umfang, Daten, Abrechnungsmodell, Status, Währung und Dokumentreferenz. Weisen Sie ein aktives passendes Digital-Preisprofil für einen Gültigkeitszeitraum zu. Gespeicherte Preise bleiben unverändert; für Änderungen den Zeitraum beenden und einen neuen zuweisen. Leistungen erfassen Sie als Stundennachweis, Meilenstein oder abgeschlossenen wiederkehrenden Zeitraum. Rechnungsempfänger ist der Vertragspartner, nicht automatisch Vermittler oder Endkunde.",
        ],
        links: [{ label: "Digital-Verkaufschancen", href: "/digital/opportunities" }, { label: "Digital-Verträge", href: "/digital/contracts" }, { label: "Preisprofile", href: "/pricing/profiles" }],
      },
      {
        id: "billing-work",
        title: "Abgeschlossene Leistungen erfassen und prüfen",
        paragraphs: [
          "Synchronisieren Sie in der Abrechnungsübersicht geeignete zugestellte Aufträge mit Zustellnachweis. Für Vertragsleistungen wählen Sie Leistung erfassen oder starten beim Vertrag. Wählen Sie Leistung, Leistungsart und gespeicherten Vertrag. Erfassen Sie Leistungszeitraum, tatsächliche Menge und Einheit, Referenz, Beschreibung und Leistungs- oder Abnahmenachweis. Der Zeitraum darf nicht in der Zukunft liegen.",
          "Bei mehreren Preiskomponenten erfassen Sie die tatsächlichen Mengen je Komponente. Die Hauptmenge wird automatisch übernommen und muss bei erneuter Eingabe übereinstimmen. Preise stammen aus der freigegebenen gültigen EUR-Vereinbarung, nicht aus dem aktuell bearbeitbaren Profil. Manuelle Leistungen benötigen einen Netto-Einzelpreis und einen Grund.",
          "Wählen und prüfen Sie die Steuerbehandlung. Reverse Charge benötigt eine USt-IdNr. im EU-Format und einen dokumentierten Prüfnachweis; bei Drittlandleistungen ist ebenfalls ein Nachweis der Steuerentscheidung nötig. Prüfen Sie Sachverhalt und USt-IdNr. unabhängig: Eine Live-VIES-Prüfung findet nicht statt.",
          "Geben Sie mit Nachweis frei oder stellen Sie mit Grund zurück; nach Prüfung kann eine zurückgestellte Leistung freigegeben werden. Gutschriftverfahren gehören nicht auf eine ausgehende Rechnung. Erfassen Sie nach Freigabe die eingegangene Gutschrift mit Referenz, Datum, Nachweis und passendem Bruttobetrag. Stellen Sie Abweichungen zur externen Klärung zurück.",
        ],
        links: [{ label: "Abrechnungsübersicht", href: "/billing/work" }, { label: "Leistung erfassen", href: "/billing/work/new" }],
      },
      {
        id: "billing-invoices",
        title: "Rechnungen entwerfen, ausstellen und senden",
        paragraphs: [
          "Wählen Sie freigegebene ausgehende Leistungen desselben Kunden, derselben Leistung und Steuerbehandlung. Geben Sie Zahlungsziel und Käuferreferenz ein und erstellen Sie den Entwurf. Der Entwurf reserviert die Leistungen; beim Verwerfen werden sie freigegeben. Alternativ bereiten Sie Entwürfe gesammelt bis zu einem Datum vor: Geeignete freigegebene ausgehende Leistungen werden nach Kunde und Steuerbehandlung gruppiert. Zurückgestellte, bereits zugeordnete und Gutschriftleistungen sind ausgeschlossen. Prüfen Sie jeden Entwurf und ergänzen Sie gegebenenfalls seine Käuferreferenz.",
          "Prüfen Sie Käufer, Rechnungssteller, Positionen, Leistungsdaten, Steuer und Summen. Speichern Sie vor Ausstellung die Käuferreferenz, etwa Bestellnummer oder Leitweg-ID. Parteidaten im Entwurf sind vorläufig. Die Ausstellung vergibt eine Rechnungsnummer und schreibt Daten und Dokumente fest. Der Ausdruck eines Entwurfs ist eine gekennzeichnete Vorschau, keine ausgestellte Rechnung.",
          "Laden Sie das archivierte PDF oder XML herunter oder drucken Sie das ausgestellte PDF. Die Ausstellung versendet nicht. Geben Sie die Rechnungs-E-Mail ein und senden Sie separat. Prüfen Sie den Status ausstehend, in Bearbeitung, fehlgeschlagen oder vom Anbieter angenommen. Die Annahme durch den Anbieter belegt keine Zustellung beim Empfänger. E-Mail ist standardmäßig deaktiviert und muss auf der API eingerichtet sein.",
          "Für geeignete ausgestellte Rechnungen erfassen Sie Teil- oder Vollzahlungen mit Betrag, Referenz und Datum. Eine Korrektur erstellt mit Grund einen verknüpften vollständigen Gutschriftentwurf; prüfen und stellen Sie diesen separat aus. Das Original wird nicht geändert, eine Teilkorrektur ist nicht vorgesehen. Prüfen Sie den offenen Betrag und folgen Sie Ihrem externen Buchhaltungsprozess.",
        ],
        links: [{ label: "Abrechnungsrechnungen", href: "/billing/invoices" }, { label: "Abrechnungsübersicht", href: "/billing/work" }, { label: "Rechnungssteller", href: "/billing/settings" }],
      },
      {
        id: "billing-setup",
        title: "Rechnungssteller und bisherige Rechnungen",
        paragraphs: [
          "Pflegen Sie in den Abrechnungseinstellungen Name, Anschrift, Kontakt-, Bank- und Registerdaten des Rechnungsstellers. Geben Sie Steuernummer oder USt-IdNr. an. Für die UG sind vor Ausstellung Kontakt, IBAN, Registergericht und -nummer sowie Geschäftsführung erforderlich. Ausgestellte Rechnungen behalten ihren gespeicherten Stand.",
          "Die API-Einstellung Invoicing:UseCompletedWorkBilling ist standardmäßig false. Dann erzeugen Direktbuchungen weiterhin bisherige Auftragsrechnungen; aktiviert warten neue Buchungen auf die Abrechnung abgeschlossener Leistungen. Bereits berechnete Aufträge werden nicht synchronisiert. Bisherige Rechnungen bleiben in ihrer eigenen Ansicht.",
          "Für die Ausstellung im Betrieb werden die konfigurierte lokale Java-/Mustang-Laufzeit und ihre Validierungswerkzeuge benötigt. Fehlt die Laufzeit oder schlägt die Prüfung fehl, ist die Ausstellung blockiert. Lassen Sie den Dienst durch die Systemadministration reparieren; ein Entwurf ist keine gültige ausgestellte Rechnung.",
        ],
        links: [{ label: "Rechnungssteller", href: "/billing/settings" }, { label: "Bisherige Rechnungen", href: "/invoices" }, { label: "Abrechnungsrechnungen", href: "/billing/invoices" }],
      },
      {
        id: "checklists",
        title: "Tages- und Monatsabschluss",
        paragraphs: [
          "Täglich: Verfügbarkeit und aktive Aufträge prüfen, Fahrer zuweisen, Status und Zustellnachweis prüfen, abgeschlossene Lieferungen synchronisieren, weitere Leistungen erfassen und prüfen sowie Ausnahmen mit Grund zurückstellen.",
          "Zum Monatsende: Zeiträume, tatsächliche Mengen, Kundendaten, Steuernachweise und Gutschriften prüfen. Geeignete Leistungen freigeben, Entwürfe vorbereiten und prüfen, Käuferreferenzen ergänzen, ausstellen, versenden und den Anbieterstatus prüfen. Zahlungen erfassen und Korrekturen bearbeiten. Kontenabstimmung und Steuererklärungen erfolgen außerhalb der Anwendung.",
        ],
        links: [{ label: "Dashboard", href: "/" }, { label: "Abrechnungsübersicht", href: "/billing/work" }, { label: "Rechnungen", href: "/billing/invoices" }],
      },
      {
        id: "troubleshooting",
        title: "Fehlerbehebung und Grenzen",
        paragraphs: [
          "Lieferung fehlt in der Abrechnung: Prüfen Sie Zustellung, Nachweis und das Fehlen einer bisherigen Rechnung und synchronisieren Sie erneut. Entwurfsauswahl scheitert: Prüfen Sie Freigabe, Rechnungsempfänger, Leistung und Steuerbehandlung. Gutschriftleistungen und reservierte Leistungen sind nicht auswählbar. Bei einem Preisfehler prüfen Sie Leistungstag, freigegebenen EUR-Preiszeitraum und tatsächliche Mengen.",
          "Ausstellung blockiert: Käuferreferenz speichern und Rechnungssteller, Kunde, Steuernachweise und Dokumentlaufzeit prüfen. E-Mail ausstehend oder fehlgeschlagen: Versandstatus prüfen und die Systemadministration um Prüfung der E-Mail-Konfiguration bitten. Angenommen bedeutet Annahme durch den Anbieter, nicht Lesen durch den Empfänger.",
          "Für die grundlegenden Abläufe dieses Leitfadens benötigen Sie kein ERP. Kosten und Gewinn in Kalkulation und Simulator sind Schätzungen, keine tatsächliche Buchhaltung. Das Vertriebs- und Betriebssystem bietet keine Eingangsbelegverarbeitung, kein vollständiges Ausgabenbuch, keinen Bankabgleich, kein Hauptbuch, keinen Jahresabschluss und keine Steuererklärung. Arbeiten Sie dafür gesondert mit Ihrer Steuerberatung zusammen. Tourpläne, Manifeste und die Abstimmung von Auftraggeberabrechnungen erfolgen extern.",
        ],
        links: [{ label: "Abrechnungsübersicht", href: "/billing/work" }, { label: "Rechnungsliste", href: "/billing/invoices" }, { label: "Preisänderungsprotokoll", href: "/pricing/audit" }],
      },
      {
        id: "local-demo",
        title: "Lokaler Demo-Rundgang",
        paragraphs: [
          "Nur für eine lokale Entwicklungsdatenbank: Folgen Sie der Repository-Einrichtung und führen Sie im Projektstamm npm run seed:demo aus. Der Befehl ist auf Development und lokale Loopback-Datenbanken soflott_db, soflott_demo oder Testdatenbanken beschränkt. Er erhält vorhandene Änderungen und kann wiederholt werden; bei abweichendem Passwort bricht er ab. Rechnungssteller und Buchungsverfügbarkeit bleiben unverändert.",
          "Die erzeugten Zugangsdaten liegen in der von Git ignorierten Datei .local/demo-credentials.json mit Dateimodus 0600. Verwenden Sie admin.demo@example.test in der Admin-App und customer.demo@example.test oder driver.demo@example.test in den Webportalen. Behandeln Sie die Zugangsdaten vertraulich und committen Sie sie nicht.",
          "Suchen Sie synthetische DEV-DEMO-*-Kunden in Deutschland, Irland und dem Vereinigten Königreich, zwei Express- und drei Digital-Verträge, gespeicherte Preise, kundenbezogene Profile, Kostenpakete und eine Tourensimulation. Die fünf Lieferungen sind ausstehend, zugewiesen, unterwegs, zugestellt mit Nachweis und storniert. Importieren Sie die zugestellte Lieferung über Lieferungen synchronisieren.",
          "Prüfen Sie in der Abrechnungsübersicht eine freigegebene Tour, eine zurückgestellte Paketsendung, ausstehende EU-Stunden, eine freigegebene UK-API-Leistung, ein freigegebenes Gutschriftverfahren und eine erfasste Gutschrift. Öffnen Sie den Entwurf mit reservierter Wartungsleistung und prüfen Sie Zeiträume, Mengen, Käuferreferenz und Steuer. Prüfen Sie Zurückstellung und Gutschriftverfahren ohne Ausstellung.",
          "Der Seed erstellt nur Entwürfe, keine ausgestellten Rechnungen oder Zahlungen, und startet weder externen Nachrichtenversand noch Dokumentlaufzeit. Für lokale Tests von Ausstellung, Download, Druck, Zahlungen und Korrekturen richten Sie vollständige fiktive TEST-Rechnungsstellerdaten in den Abrechnungseinstellungen und die lokale Java-/Mustang-Laufzeit ein. Entstehende Demodokumente dienen ausschließlich Tests: niemals für echten Geschäftsverkehr oder Steuerzwecke versenden oder verwenden. Im Produktivbetrieb sind echte, geprüfte Rechnungssteller- und Kundendaten erforderlich.",
        ],
        links: [{ label: "Express-Verträge", href: "/express/contracted-routes" }, { label: "Digital-Verträge", href: "/digital/contracts" }, { label: "Abrechnungsübersicht", href: "/billing/work" }, { label: "Entwürfe", href: "/billing/invoices" }],
      },
      {
        id: "access-privacy",
        title: "Anmeldung, Sprache und Datenschutz",
        paragraphs: [
          "Die Konsole benötigt ein Administratorkonto. Lokal öffnen Sie localhost:3001 für die Admin-App, localhost:3000/client für das Kundenportal oder localhost:3000/driver für das Fahrerportal. Nutzen Sie Passwort vergessen auf der Anmeldeseite. Die Antwort ist gleich, unabhängig davon, ob ein Konto existiert. Links sind 30 Minuten gültig und einmal verwendbar. Für Passwort-E-Mails muss der Versand eingerichtet sein; bei deaktivierter E-Mail wird keine Nachricht gesendet.",
          "Wechseln Sie über die Sprachauswahl zwischen Deutsch und Englisch. Beschränken Sie Zugriff auf Kundendaten, Zustellunterschriften, Rechnungsdaten und Nachweise auf berechtigte Personen. Datenschutzanfragen laufen über den öffentlichen Datenschutzprozess; diese Konsole bietet keine Verwaltungsseite für solche Anfragen.",
        ],
        links: [{ label: "Anmelden", href: "/login" }, { label: "Passwort vergessen", href: "/forgot-password" }],
      },
    ],
  },
};
