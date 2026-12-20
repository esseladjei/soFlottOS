import type { ReactNode } from "react";

export function Field({ label, children }: { label: string; children: ReactNode }) {
  return <label className="block space-y-1 text-sm font-semibold text-stone-700">
    <span>{label}</span>
    {children}
  </label>;
}

export function Detail({ label, value }: { label: string; value: ReactNode }) {
  return <div><dt className="text-stone-500">{label}</dt><dd className="whitespace-pre-wrap text-stone-900">{value ?? "—"}</dd></div>;
}

export const digitalLabels = {
  en: {
    sources: { DirectProspecting: "Direct prospecting", DirectInbound: "Inbound enquiry", Referral: "Referral", Agency: "Agency", ConsultancyPartnership: "Consultancy partnership", SystemsIntegrator: "Systems integrator", Tender: "Tender / procurement", ExistingCustomer: "Existing customer", Other: "Other" },
    opportunityStatuses: { New: "New", Researching: "Researching", Qualified: "Qualified", ProposalPreparation: "Proposal preparation", ProposalSubmitted: "Proposal submitted", Negotiation: "Negotiation", Won: "Won", Lost: "Lost", OnHold: "On hold" },
    services: { ItConsulting: "IT consulting", SoftwareDevelopment: "Software development", ApiIntegration: "API integration", DigitalTransformation: "Digital transformation", MaintenanceSupport: "Maintenance and support" },
    contractTypes: { ITServicesAgreement: "IT services agreement", FrameworkAgreement: "Framework agreement", StatementOfWork: "Statement of work", Assignment: "Assignment / work order", SubcontractorAgreement: "Subcontractor agreement", NDA: "NDA", DataProcessingAgreement: "Data processing agreement", MaintenanceSupport: "Maintenance and support agreement", Amendment: "Amendment" },
    billing: { TimeAndMaterials: "Time and materials", FixedPrice: "Fixed price", MonthlyRetainer: "Monthly retainer", SupportMaintenance: "Support and maintenance" },
    contractStatuses: { Draft: "Draft", PendingSignature: "Pending signature", Active: "Active", Suspended: "Suspended", Expired: "Expired", Terminated: "Terminated" },
  },
  de: {
    sources: { DirectProspecting: "Direktakquise", DirectInbound: "Direkte Anfrage", Referral: "Empfehlung", Agency: "Agentur", ConsultancyPartnership: "Beratungspartnerschaft", SystemsIntegrator: "Systemintegrator", Tender: "Ausschreibung / Vergabe", ExistingCustomer: "Bestandskunde", Other: "Sonstige" },
    opportunityStatuses: { New: "Neu", Researching: "In Recherche", Qualified: "Qualifiziert", ProposalPreparation: "Angebot in Vorbereitung", ProposalSubmitted: "Angebot eingereicht", Negotiation: "In Verhandlung", Won: "Gewonnen", Lost: "Verloren", OnHold: "Zurückgestellt" },
    services: { ItConsulting: "IT-Beratung", SoftwareDevelopment: "Softwareentwicklung", ApiIntegration: "API-Integration", DigitalTransformation: "Digitale Transformation", MaintenanceSupport: "Wartung und Support" },
    contractTypes: { ITServicesAgreement: "IT-Dienstleistungsvertrag", FrameworkAgreement: "Rahmenvertrag", StatementOfWork: "Leistungsbeschreibung", Assignment: "Einzelauftrag", SubcontractorAgreement: "Subunternehmervertrag", NDA: "Geheimhaltungsvereinbarung", DataProcessingAgreement: "Auftragsverarbeitung", MaintenanceSupport: "Wartungs- und Supportvertrag", Amendment: "Vertragsänderung" },
    billing: { TimeAndMaterials: "Zeit und Material", FixedPrice: "Festpreis", MonthlyRetainer: "Monatliche Pauschale", SupportMaintenance: "Support und Wartung" },
    contractStatuses: { Draft: "Entwurf", PendingSignature: "Unterschrift ausstehend", Active: "Aktiv", Suspended: "Ausgesetzt", Expired: "Abgelaufen", Terminated: "Beendet" },
  },
} as const;

export function translatedLabel(labels: Readonly<Record<string, string>>, value: string): string {
  return labels[value] ?? value;
}
