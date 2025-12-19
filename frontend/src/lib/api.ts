import {
  Client,
  Property,
  Quote,
  CreateClientPayload,
  CreatePropertyPayload,
  CreateQuotePayload,
} from '@/types';

const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5000/api';
console.log('API_URL EN RUNTIME:', API_URL);

async function handleResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const error = await response.text();
    throw new Error(error || `HTTP error! status: ${response.status}`);
  }
  return response.json();
}

// Normaliza la fecha del cliente al formato yyyy-MM-dd
function normalizeClientPayload(payload: CreateClientPayload): CreateClientPayload {
  return {
    ...payload,
    birthDate: payload.birthDate
      ? payload.birthDate.split('T')[0] // "1986-08-29T00:00:00" -> "1986-08-29"
      : (null as any),
  };
}

export const api = {
  // Client endpoints
  async getClient(id: string): Promise<Client> {
    const response = await fetch(`${API_URL}/clients/${id}`);
    return handleResponse<Client>(response);
  },

  async createClient(payload: CreateClientPayload): Promise<Client> {
    const normalized = normalizeClientPayload(payload);

    const response = await fetch(`${API_URL}/clients`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(normalized),
    });
    return handleResponse<Client>(response);
  },

  async updateClient(id: string, payload: CreateClientPayload): Promise<Client> {
    const normalized = normalizeClientPayload(payload);

    const response = await fetch(`${API_URL}/clients/${id}`, {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(normalized),
    });
    return handleResponse<Client>(response);
  },

  // Property endpoints
  async getClientProperties(clientId: string): Promise<Property[]> {
    const response = await fetch(`${API_URL}/clients/${clientId}/properties`);
    return handleResponse<Property[]>(response);
  },

  async createProperty(clientId: string, payload: CreatePropertyPayload): Promise<Property> {
    const response = await fetch(`${API_URL}/clients/${clientId}/properties`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload),
    });
    return handleResponse<Property>(response);
  },

  // Quote endpoints
  async createQuote(payload: CreateQuotePayload): Promise<Quote> {
    const response = await fetch(`${API_URL}/quotes`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload),
    });
    return handleResponse<Quote>(response);
  },

  async getQuote(id: string): Promise<Quote> {
    const response = await fetch(`${API_URL}/quotes/${id}`);
    return handleResponse<Quote>(response);
  },

  async getQuotesByClient(clientId: string): Promise<Quote[]> {
    const response = await fetch(`${API_URL}/quotes?clientId=${clientId}`);
    return handleResponse<Quote[]>(response);
  },

  // ✅ IMPORTANT: el ApiGateway espera { toEmail, quote }
  async sendQuoteByEmail(
    quoteId: string,
    payload: { toEmail: string }
  ): Promise<any> {
    const response = await fetch(`${API_URL}/quotes/${quoteId}/send-email`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(payload),
    });
    return handleResponse<any>(response);
  }
  
};
