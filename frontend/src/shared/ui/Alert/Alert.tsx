import type { ReactNode } from 'react';
import { Icon } from '../Icon/Icon';
import styles from './Alert.module.css';

type AlertProps = {
  children: ReactNode;
  variant?: 'error' | 'success' | 'info';
};

export function Alert({ children, variant = 'error' }: AlertProps) {
  const icon = { error: 'alert', success: 'check', info: 'info' } as const;

  return (
    <div className={`${styles.alert} ${styles[variant]}`} role={variant === 'error' ? 'alert' : 'status'}>
      <Icon name={icon[variant]} />
      <div>{children}</div>
    </div>
  );
}
