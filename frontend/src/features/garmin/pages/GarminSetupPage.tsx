import { Button, Card } from '../../../shared/ui';
import { useAuth } from '../../auth/model/useAuth';
import { GarminKeyForm } from '../components/GarminKeyForm';
import styles from './GarminSetupPage.module.css';

export function GarminSetupPage() {
  const { logout } = useAuth();

  return (
    <section className={styles.setup} aria-labelledby="setup-title">
      <Card variant="form">
        <h1 id="setup-title">Połącz Garmin</h1>
        <p>Podaj klucz Garmin Personal API, aby móc synchronizować treningi.</p>
        <GarminKeyForm />
        <Button type="button" variant="ghost" onClick={() => void logout()}>
          Wyloguj
        </Button>
      </Card>
    </section>
  );
}
