import styles from './Alert.module.css';
import type { ReactNode } from 'react';

type AlertProps = {
  children: ReactNode;
  variant?: 'error' | 'success';
};

export function Alert({ children, variant = 'error' }: AlertProps) {
  return <div className={`${styles.alert} ${styles[variant]}`} role="alert">{children}</div>;
}
