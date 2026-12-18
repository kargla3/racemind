import type { PropsWithChildren } from 'react';
import { appConfig } from '../../config/app.config';
import styles from './AuthLayout.module.css';

export function AuthLayout({ children }: PropsWithChildren) {
  return (
    <main className={styles.page}>
      <div className={styles.body}>
        <div className="wordmark">{appConfig.productName}</div>
        {children}
      </div>
    </main>
  );
}
