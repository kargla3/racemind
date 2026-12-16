import { z } from 'zod';

export const loginSchema = z.object({
  email: z.string().email('Podaj poprawny adres e-mail.'),
  password: z.string().min(1, 'Podaj hasło.'),
});

export const registerSchema = z
  .object({
    email: z.string().email('Podaj poprawny adres e-mail.'),
    password: z.string().min(6, 'Hasło musi mieć co najmniej 6 znaków.'),
    confirmPassword: z.string().min(1, 'Powtórz hasło.'),
  })
  .refine((value) => value.password === value.confirmPassword, {
    message: 'Hasła muszą być takie same.',
    path: ['confirmPassword'],
  });
