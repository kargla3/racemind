import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { Link, useNavigate } from 'react-router-dom';
import type { z } from 'zod';
import { ApiError } from '../../../shared/api/ApiError';
import { Alert, Button, PasswordField, TextField } from '../../../shared/ui';
import { useAuth } from '../model/useAuth';
import { registerSchema } from '../model/login.schema';
import styles from './AuthForm.module.css';

type Values = z.infer<typeof registerSchema>;

export function RegisterForm() {
  const { register: registerAccount } = useAuth();
  const navigate = useNavigate();
  const { register, handleSubmit, formState: { errors, isSubmitting }, setError } = useForm<Values>({
    resolver: zodResolver(registerSchema),
  });

  const onSubmit = async (values: Values) => {
    try {
      await registerAccount(values.email, values.password);
      navigate('/login', { state: { registered: true } });
    } catch (error) {
      if (error instanceof ApiError) {
        for (const [field, messages] of Object.entries(error.fieldErrors)) {
          if ((field === 'email' || field === 'password') && messages.length > 0) {
            setError(field, { message: messages[0] });
          }
        }
      }
      setError('root', { message: error instanceof ApiError && error.status === 409
        ? 'Konto z tym adresem już istnieje.'
        : 'Nie udało się utworzyć konta. Sprawdź dane i połączenie.' });
    }
  };

  return <section className={styles.card}>
    <h1>Utwórz konto</h1>
    <p className={styles.description}>Zacznij świadomie trenować.</p>
    {errors.root?.message && <Alert>{errors.root.message}</Alert>}
    <form noValidate onSubmit={handleSubmit(onSubmit)}>
      <TextField label="Adres e-mail" type="email" autoComplete="email" {...register('email')} error={errors.email?.message} />
      <PasswordField label="Hasło" autoComplete="new-password" {...register('password')} error={errors.password?.message} />
      <PasswordField label="Powtórz hasło" autoComplete="new-password" {...register('confirmPassword')} error={errors.confirmPassword?.message} />
      <Button type="submit" fullWidth disabled={isSubmitting}>{isSubmitting ? 'Tworzenie konta…' : 'Zarejestruj się'}</Button>
    </form>
    <p className={styles.link}>Masz już konto? <Link to="/login">Zaloguj się</Link></p>
  </section>;
}
