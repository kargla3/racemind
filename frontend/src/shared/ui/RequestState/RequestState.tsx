import { Alert } from '../Alert/Alert';
import { Button } from '../Button/Button';
import styles from './RequestState.module.css';

type Props = { message: string; retry?: () => void };

export function RequestState({ message, retry }: Props) {
  if (retry) {
    return (
      <div className={styles.error}>
        <Alert>{message}</Alert>
        <Button variant="secondary" onClick={retry}>Spróbuj ponownie</Button>
      </div>
    );
  }

  return (
    <p className={styles.loading} role="status">
      <span className={styles.spinner} aria-hidden="true" />
      {message}
    </p>
  );
}
