import type { PropsWithChildren } from 'react';
import styles from './AuthLayout.module.css';

export function AuthLayout({ children }: PropsWithChildren) {
  return <main className={styles.page}><div className={styles.brand}>RaceMind</div>{children}</main>;
}
