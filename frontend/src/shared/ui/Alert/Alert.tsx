import styles from './Alert.module.css';
import type { ReactNode } from 'react';

export function Alert({ children }: { children: ReactNode }) {
  return <div className={styles.alert} role="alert">{children}</div>;
}
