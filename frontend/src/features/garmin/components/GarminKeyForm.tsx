import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { z } from 'zod';
import { ApiError } from '../../../shared/api/ApiError';
import { Alert, Button, PasswordField } from '../../../shared/ui';
import { useAuth } from '../../auth/model/useAuth';
import { saveGarminApiKey } from '../api/garmin.api';
import { useGarminConnection } from '../model/useGarminConnection';
import styles from './GarminKeyForm.module.css';

const schema = z.object({
  apiKey: z.string().trim().min(1, 'Podaj klucz API Garmin.').max(512, 'Klucz może mieć do 512 znaków.'),
});

type Fields = z.infer<typeof schema>;

export function GarminKeyForm() {
  const { http } = useAuth();
  const { reload } = useGarminConnection();
  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<Fields>({
    resolver: zodResolver(schema),
    defaultValues: { apiKey: '' },
  });

  async function submit({ apiKey }: Fields) {
    try {
      await saveGarminApiKey(http, apiKey);
      reset();
      reload();
    } catch (error) {
      const rateLimited = error instanceof ApiError && error.status === 429;
      setError('root', {
        message: rateLimited
          ? 'Zbyt wiele prób połączenia z Garmin. Spróbuj ponownie później.'
          : 'Nie udało się zapisać klucza Garmin. Sprawdź klucz lub spróbuj ponownie.',
      });
    }
  }

  return (
    <form className={styles.form} noValidate onSubmit={handleSubmit(submit)}>
      <PasswordField
        label="Klucz API Garmin"
        autoComplete="off"
        autoCapitalize="none"
        spellCheck={false}
        maxLength={512}
        readOnly={isSubmitting}
        error={errors.apiKey?.message}
        required
        {...register('apiKey')}
      />
      {errors.root?.message && <Alert>{errors.root.message}</Alert>}
      <Button type="submit" disabled={isSubmitting}>
        {isSubmitting ? 'Zapisywanie…' : 'Zapisz klucz'}
      </Button>
    </form>
  );
}
