import { forwardRef, useState } from 'react';
import type { ComponentPropsWithoutRef } from 'react';
import { Button } from '../Button/Button';
import { TextField } from '../TextField/TextField';
import styles from './PasswordField.module.css';

type Props = Omit<ComponentPropsWithoutRef<typeof TextField>, 'afterInput' | 'type'>;

export const PasswordField = forwardRef<HTMLInputElement, Props>(
  function PasswordField(props, ref) {
    const [visible, setVisible] = useState(false);

    return (
      <TextField
        {...props}
        ref={ref}
        type={visible ? 'text' : 'password'}
        afterInput={(inputId) => (
          <Button
            variant="ghost"
            className={styles.toggle}
            aria-controls={inputId}
            onClick={() => setVisible((value) => !value)}
          >
            {visible ? 'Ukryj' : 'Pokaż'}
          </Button>
        )}
      />
    );
  },
);
