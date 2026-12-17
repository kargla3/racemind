import { useLocation } from 'react-router-dom';
import { AuthLayout } from '../../../app/layouts/AuthLayout';
import { Alert } from '../../../shared/ui';
import { LoginForm } from '../components/LoginForm';

export function LoginPage() {
  const location = useLocation();
  const registered = (location.state as { registered?: boolean } | null)?.registered;

  return (
    <AuthLayout>
      {registered && (
        <Alert variant="success">Konto zostało utworzone. Możesz się teraz zalogować.</Alert>
      )}
      <LoginForm />
    </AuthLayout>
  );
}
