// ---------------------------------------------------------------------------
// The shape of every translation used INSIDE the signed-in application
// (login, register, admin, client and driver workspaces plus the global
// offline / 404 / error screens).
//
// The public website has its own dictionary in `content/marketing`.
//
// TypeScript enforces this shape, so a missing German or English string makes
// `npm run typecheck` fail instead of showing an empty label in production.
// ---------------------------------------------------------------------------

import type {
  CargoCategory,
  DriverAvailability,
  InvoiceStatus,
  OrderStatus,
  PaymentMethod,
} from "@/types/api";

/** Labels for the backend enums, so no raw API value is ever shown. */
export interface EnumLabels {
  orderStatus: Record<OrderStatus, string>;
  invoiceStatus: Record<InvoiceStatus, string>;
  paymentMethod: Record<PaymentMethod, string>;
  cargoCategory: Record<CargoCategory, string>;
  availability: Record<DriverAvailability, string>;
}

/** Messages produced by the Zod form schemas. */
export interface ValidationMessages {
  email: string;
  password: string;
  passwordPolicy: string;
  passwordConfirmation: string;
  companyName: string;
  contactPerson: string;
  fullName: string;
  phone: string;
  street: string;
  city: string;
  postalCode: string;
  country: string;
  recipientName: string;
  weight: string;
  pickupAddress: string;
  dropoffAddress: string;
  houseNumber: string;
}

export interface AppContent {
  bookingAvailability: {
    title: string;
    description: string;
    scheduleEnabled: string;
    busy: string;
    day: string;
    start: string;
    end: string;
    days: string[];
    add: string;
    remove: string;
    save: string;
    saved: string;
    hoursHint: string;
    unavailable: string;
    busyNotice: string;
    checkFailed: string;
    bookingHours: string;
    closed: string;
  };
  common: {
    languageLabel: string;
    signOut: string;
    signedOut: string;
    tryAgain: string;
    loading: string;
    none: string;
    status: string;
    requestFailed: string;
  };
  feedback: {
    orderCreated: string;
    orderCancelled: string;
    driverCreated: string;
    driverAssigned: string;
    clientCreated: string;
    clientSaved: string;
    invoiceStatusUpdated: string;
    availabilityUpdated: string;
    jobStarted: string;
    deliveryCompleted: string;
  };

  enums: EnumLabels;
  validation: ValidationMessages;

  auth: {
    portal: {
      title: string;
      description: string;
      signIn: string;
      signInAction: string;
      createAccount: string;
      newCustomer: string;
      driverNote: string;
      backToWebsite: string;
      scopeNote: string;
      contact: string;
    };
    login: {
      metaTitle: string;
      eyebrow: string;
      heading: string;
      intro: string;
      highlights: { title: string; description: string }[];
      demoTitle: string;
      demoDescription: string;
      formTitle: string;
      formDescription: string;
      emailLabel: string;
      passwordLabel: string;
      submit: string;
      submitting: string;
      adminConsole: string;
      noAccount: string;
      createAccount: string;
      welcomeBack: (name: string) => string;
      failed: string;
      forgotPassword: string;
    };
    register: {
      metaTitle: string;
      title: string;
      description: string;
      fields: {
        companyName: string;
        contactPerson: string;
        email: string;
        password: string;
        phone: string;
        street: string;
        city: string;
        postalCode: string;
        country: string;
        taxIdNumber: string;
      };
      submitClient: string;
      created: string;
      failed: string;
      alreadyRegistered: string;
      signIn: string;
      emailInUse: string;
      sections: { account: string; company: string; billing: string };
      requiredHint: string;
      nextStep: string;
      submitting: string;
    };
    recovery: {
      forgotTitle: string;
      forgotDescription: string;
      resetTitle: string;
      resetDescription: string;
      emailLabel: string;
      passwordLabel: string;
      confirmPasswordLabel: string;
      send: string;
      sending: string;
      reset: string;
      resetting: string;
      sent: string;
      success: string;
      signIn: string;
      requestAnother: string;
      invalidLink: string;
      failed: string;
      unavailable: string;
      rateLimited: string;
    };
  };

  shell: {
    client: {
      title: string;
      nav: { dashboard: string; newOrder: string; orders: string; invoices: string };
    };
    driver: { title: string; nav: { jobs: string } };
  };


  client: {
    dashboard: {
      title: string;
      description: string;
      bookDelivery: string;
      recentOrders: string;
      openInvoices: string;
      outstanding: string;
      emptyTitle: string;
      emptyDescription: string;
      latestOrders: string;
      columns: { order: string; status: string; route: string; created: string };
    };
    orders: {
      title: string;
      description: string;
      listTitle: string;
      emptyTitle: string;
      emptyDescription: string;
      detailTitle: (id: number) => string;
      cancel: string;
      deliveryTitle: string;
      driver: string;
      notAssigned: string;
      price: string;
      created: string;
      instructions: string;
      podTitle: string;
      recipient: string;
      delivered: string;
      signatureAlt: string;
      noPod: string;
    };
    invoices: {
      title: string;
      description: string;
      listTitle: string;
      emptyTitle: string;
      emptyDescription: string;
      due: (date: string) => string;
    };
    invoiceDetail: {
      heading: string;
      print: string;
      downloadPdf: string;
      downloadXml: string;
      issuer: string;
      customer: string;
      issuedAt: string;
      dueDate: string;
      paymentMethod: string;
      taxId: string;
      columns: { position: string; net: string; vat: string; gross: string };
      lineItem: (orderId: number, route: string) => string;
      netTotal: string;
      vatTotal: (percent: number) => string;
      grandTotal: string;
      paymentNotes: string;
      bankTransfer: (days: number, bank: string, iban: string, bic: string) => string;
      paypal: (handle: string) => string;
      fallbackBank: string;
      fallbackIban: string;
    };
    newOrder: {
      title: string;
      description: string;
      cardTitle: string;
      cardDescription: string;
      fields: {
        cargoCategory: string;
        weightKg: string;
        pickupAddress: string;
        pickupStreet: string;
        pickupHouseNumber: string;
        pickupPostalCode: string;
        pickupCity: string;
        pickupState: string;
        pickupContactName: string;
        pickupPhone: string;
        dropoffAddress: string;
        dropoffStreet: string;
        dropoffHouseNumber: string;
        dropoffPostalCode: string;
        dropoffCity: string;
        dropoffState: string;
        dropoffContactName: string;
        dropoffPhone: string;
        specialInstructions: string;
        externalReference: string;
        paymentMethod: string;
      };
      getQuote: string;
      quoteRequired: string;
      confirm: string;
      quoteTitle: string;
      quoteDescription: string;
      quoteEmptyTitle: string;
      quoteEmptyDescription: string;
      addressOnlyQuote: string;
      pickupSection: string;
      dropoffSection: string;
      mapTitle: string;
      mapPending: string;
      resolvedPickup: string;
      resolvedDropoff: string;
      minimumChargeApplied: string;
      routedBy: (source: string) => string;
      quote: {
        distance: string;
        eta: string;
        net: string;
        vat: string;
        gross: string;
        baseFee: string;
        ratePerKm: string;
        distanceCost: string;
      };
    };
  };

  driver: {
    home: {
      title: string;
      description: string;
      availabilityTitle: string;
      busyNote: string;
      goOnline: string;
      goOffline: string;
      emptyTitle: string;
      emptyDescription: string;
      orderLabel: (id: number) => string;
      created: (date: string) => string;
      openRun: string;
    };
    job: {
      title: (id: number) => string;
      openMaps: string;
      addressesTitle: string;
      pickup: string;
      dropoff: string;
      instructions: string;
      startTransit: string;
      podTitle: string;
      recipientName: string;
      captureGps: string;
      gpsCaptured: (lat: string, lng: string) => string;
      submitPod: string;
      noGeolocation: string;
      permissionDenied: string;
      signatureRequired: string;
      gpsRequired: string;
      signaturePadLabel: string;
      clearSignature: string;
    };
  };

  offline: {
    metaTitle: string;
    metaDescription: string;
    badge: string;
    title: string;
    description: string;
    backHome: string;
  };

  notFound: {
    badge: string;
    title: string;
    description: string;
    backHome: string;
  };

  error: {
    title: string;
    description: string;
    retry: string;
  };
}
