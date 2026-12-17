import { forwardRef } from 'react';
import type { InputHTMLAttributes } from 'react';
import styles from './TextField.module.css';

type TextFieldProps = InputHTMLAttributes<HTMLInputElement> & { label: string; error?: string };

export const TextField = forwardRef<HTMLInputElement, TextFieldProps>(function TextField(
  { label, error, id, ...props },
  ref,
) {
  const inputId = id || props.name;
  return <label className={styles.field} htmlFor={inputId}>
    <span>{label}</span>
    <input ref={ref} id={inputId} aria-invalid={Boolean(error)} {...props} />
    {error && <small className={styles.error}>{error}</small>}
  </label>;
});
