import type { InputHTMLAttributes } from 'react';
import styles from './TextField.module.css';

type TextFieldProps = InputHTMLAttributes<HTMLInputElement> & { label: string; error?: string };

export function TextField({ label, error, id, ...props }: TextFieldProps) {
  const inputId = id || props.name;
  return <label className={styles.field} htmlFor={inputId}>
    <span>{label}</span>
    <input id={inputId} aria-invalid={Boolean(error)} {...props} />
    {error && <small className={styles.error}>{error}</small>}
  </label>;
}
