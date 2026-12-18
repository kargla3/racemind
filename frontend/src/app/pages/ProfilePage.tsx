import { useAuth } from '../../features/auth/model/useAuth';
import { GarminKeyForm } from '../../features/garmin';
import { Button, Card, Icon } from '../../shared/ui';
import styles from './ProfilePage.module.css';

export function ProfilePage() {
  const { logout, user } = useAuth();
  const email = user?.email;

  return (
    <section aria-labelledby="profile-title">
      <h1 id="profile-title" className="page-title">Profil</h1>
      <div className={styles.grid}>
        <Card>
          <h2 className="section-title">Konto</h2>
          {email && (
            <div className={styles.account}>
              <span className={styles.avatar} aria-hidden="true">{Array.from(email)[0]?.toUpperCase()}</span>
              <p>{email}</p>
            </div>
          )}
        </Card>
        <Card>
          <h2 className="section-title">Garmin</h2>
          <p className={styles.status}><Icon name="check" /> Klucz API Garmin jest zapisany</p>
          <GarminKeyForm />
        </Card>
        <div className={styles.session}>
          <Card>
            <h2 className="section-title">Sesja</h2>
            <Button variant="danger" onClick={() => void logout()}>
              <Icon name="logout" /> Wyloguj
            </Button>
          </Card>
        </div>
      </div>
    </section>
  );
}
