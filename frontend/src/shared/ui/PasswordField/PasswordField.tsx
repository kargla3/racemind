import { forwardRef, useState } from 'react';
import type { InputHTMLAttributes } from 'react';
import { Button } from '../Button/Button';
import styles from './PasswordField.module.css';

type PasswordFieldProps = InputHTMLAttributes<HTMLInputElement> & { label: string; error?: string };

export const PasswordField = forwardRef<HTMLInputElement, PasswordFieldProps>(function PasswordField(
  { label, error, id, ...props },
  ref,
) {
  const [visible, setVisible] = useState(false);
  const inputId = id || props.name;
  return <label className={styles.field} htmlFor={inputId}>
    <span>{label}</span>
    <span className={styles.control}>
      <input ref={ref} id={inputId} type={visible ? 'text' : 'password'} aria-invalid={Boolean(error)} {...props} />
      <Button type="button" variant="ghost" className={styles.toggle} onClick={() => setVisible((value) => !value)}>
        {visible ? 'Ukryj' : 'Pokaż'}
      </Button>
    </span>
    {error && <small className={styles.error}>{error}</small>}
  </label>;
});
