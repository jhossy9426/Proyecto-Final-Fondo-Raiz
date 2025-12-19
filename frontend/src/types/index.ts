export interface Client {
  id: string;
  documentId: string;

  // En algunos endpoints el backend devuelve fullName (adapter en ApiGateway)
  fullName?: string;

  // En formularios se usa firstName/lastName
  firstName: string;
  lastName: string;

  birthDate: string;
  employmentType: 'Employee' | 'Self-employed' | 'Other';
  monthlyIncome: number;
  monthlyExpenses: number;
  email?: string;
  phone?: string;
}

export interface Property {
  id: string;
  clientId: string;
  alias: string;

  // El backend puede devolver "propertyType" o "type" (según servicio).
  // Deja ambos para no romper UI.
  propertyType?: 'Apartment' | 'House' | 'Land' | 'Other';
  type?: 'Apartment' | 'House' | 'Land' | 'Other' | null;

  city: string;
  country: string;
  value: number;
}

export interface QuoteEvent {
  id: string;
  quoteId: string;
  eventType: string;
  timestamp: string;
  data?: Record<string, any>;
}

export interface Quote {
  id: string;
  clientId: string;
  propertyId: string;

  // monto del préstamo (autocalculado en backend)
  amount: number;

  termYears: number;
  currency: 'PEN' | 'USD';
  rateType: 'FIXED' | 'VARIABLE';

  interestRate?: number;
  tcea?: number;
  monthlyPayment?: number;

  ltv?: number;

  riskScore?: number;
  riskSegment?: 'LOW' | 'MEDIUM' | 'HIGH';
  status: 'REQUESTED' | 'RISK_EVALUATED' | 'PRICED' | 'COMPLETED' | 'REJECTED';
  createdAt: string;

  client?: Client;
  property?: Property;
  events?: QuoteEvent[];
}

export interface CreateClientPayload {
  documentId: string;
  firstName: string;
  lastName: string;
  birthDate: string;
  employmentType: string;
  monthlyIncome: number;
  monthlyExpenses: number;
  email?: string;
  phone?: string;
}

export interface CreatePropertyPayload {
  alias: string;
  propertyType: string;
  city: string;
  country: string;
  value: number;
}

export interface CreateQuotePayload {
  clientId: string;
  propertyId: string;

  // NUEVO: % de inicial (mín. 20)
  downPaymentPercent: number;

  // Se manda para que el backend calcule el préstamo de forma directa
  // (aunque también puede validar/consultar en ClientsService).
  propertyValue: number;

  termYears: number;
  currency: string;
  rateType: string;

  idempotencyKey?: string;
}
