import { useEffect, useState } from 'react';
import type { ContextType, PropsWithChildren } from 'react';
import { useAuth } from '../../auth/model/useAuth';
import { getGarminConnection } from '../api/garmin.api';
import { GarminConnectionContext } from './useGarminConnection';

type Connection = NonNullable<ContextType<typeof GarminConnectionContext>>;

export function GarminConnectionProvider({ children }: PropsWithChildren) {
  const { http } = useAuth();
  const [status, setStatus] = useState<Connection['status']>('loading');
  const [readVersion, setReadVersion] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    void getGarminConnection(http, controller.signal).then(
      ({ isConfigured }) => {
        if (!controller.signal.aborted) setStatus(isConfigured ? 'present' : 'missing');
      },
      () => {
        if (!controller.signal.aborted) setStatus('error');
      },
    );
    return () => controller.abort();
  }, [http, readVersion]);

  function reload() {
    setStatus('loading');
    setReadVersion((version) => version + 1);
  }

  return (
    <GarminConnectionContext.Provider value={{ status, reload }}>
      {children}
    </GarminConnectionContext.Provider>
  );
}
