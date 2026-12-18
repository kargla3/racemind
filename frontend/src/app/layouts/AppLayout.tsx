import { Outlet } from 'react-router-dom';
import { appConfig } from '../../config/app.config';
import { AppNavigation } from '../navigation/AppNavigation';
import styles from './AppLayout.module.css';

export function AppLayout() {
  return (
    <div className={styles.shell}>
      <header className={styles.header}>
        <div className={`layout-container ${styles.bar}`}>
          <span className="wordmark">{appConfig.productName}</span>
          <AppNavigation />
        </div>
      </header>
      <main className={`layout-container ${styles.content}`}>
        <Outlet />
      </main>
    </div>
  );
}
