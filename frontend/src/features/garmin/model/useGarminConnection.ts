import { createContext, useContext } from 'react';

type GarminConnectionContextValue = {
  status: 'loading' | 'missing' | 'present' | 'error';
  reload: () => void;
};

export const GarminConnectionContext = createContext<GarminConnectionContextValue | null>(null);

export function useGarminConnection() {
  const connection = useContext(GarminConnectionContext);
  if (!connection) {
    throw new Error('useGarminConnection wymaga GarminConnectionProvider.');
  }
  return connection;
}
