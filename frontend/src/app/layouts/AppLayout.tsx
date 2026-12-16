import type { PropsWithChildren } from 'react';
import { useAuth } from '../../features/auth/model/useAuth';
import { Button } from '../../shared/ui';
import styles from './AppLayout.module.css';

export function AppLayout({ children }: PropsWithChildren) {
  const { user, logout } = useAuth();
  return <div className={styles.shell}><header className={styles.header}><span>RaceMind</span><Button variant="ghost" onClick={() => void logout()}>Wyloguj</Button></header><main className={styles.content}>{children}<p className={styles.user}>{user?.email}</p></main></div>;
}
