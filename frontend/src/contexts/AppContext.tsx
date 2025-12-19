import React, { createContext, useContext, useState, ReactNode } from 'react';
import { Client, Property } from '@/types';

interface AppContextType {
  currentClientId: string | null;
  setCurrentClientId: (id: string | null) => void;
  currentClient: Client | null;
  setCurrentClient: (client: Client | null) => void;
  clientProperties: Property[];
  setClientProperties: (properties: Property[]) => void;
}

const AppContext = createContext<AppContextType | undefined>(undefined);

export function AppProvider({ children }: { children: ReactNode }) {
  const [currentClientId, setCurrentClientId] = useState<string | null>(null);
  const [currentClient, setCurrentClient] = useState<Client | null>(null);
  const [clientProperties, setClientProperties] = useState<Property[]>([]);

  return (
    <AppContext.Provider
      value={{
        currentClientId,
        setCurrentClientId,
        currentClient,
        setCurrentClient,
        clientProperties,
        setClientProperties,
      }}
    >
      {children}
    </AppContext.Provider>
  );
}

export function useApp() {
  const context = useContext(AppContext);
  if (context === undefined) {
    throw new Error('useApp must be used within an AppProvider');
  }
  return context;
}
