import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { Link } from 'react-router-dom';
import type { z } from 'zod';
import { ApiError } from '../../../shared/api/ApiError';
import { Alert, Button, Card, PasswordField, TextField } from '../../../shared/ui';
import { useAuth } from '../model/useAuth';
import { loginSchema } from '../model/login.schema';
import styles from './AuthForm.module.css';

type Values = z.infer<typeof loginSchema>;

export function LoginForm() {
  const { login } = useAuth();
  const { register, handleSubmit, formState: { errors, isSubmitting }, setError } = useForm<Values>({
    resolver: zodResolver(loginSchema),
  });

  const onSubmit = async (values: Values) => {
    try {
      await login(values.email, values.password);
    } catch (error) {
      setError('root', { message: error instanceof ApiError && error.status === 429
        ? 'Zbyt wiele prób. Spróbuj później.'
        : 'Nie udało się zalogować. Sprawdź dane lub połączenie.' });
    }
  };

  return <Card variant="form">
    <h1 className={styles.heading}>Zaloguj się</h1>
    {errors.root?.message && <Alert>{errors.root.message}</Alert>}
    <form className={styles.form} noValidate onSubmit={handleSubmit(onSubmit)}>
      <TextField label="Adres e-mail" type="email" autoComplete="username" {...register('email')} error={errors.email?.message} />
      <PasswordField label="Hasło" autoComplete="current-password" {...register('password')} error={errors.password?.message} />
      <Button type="submit" fullWidth disabled={isSubmitting}>{isSubmitting ? 'Logowanie…' : 'Zaloguj się'}</Button>
    </form>
    <p className={styles.link}>Nie masz konta? <Link to="/register">Zarejestruj się</Link></p>
  </Card>;
}
