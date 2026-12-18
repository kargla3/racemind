import type { PropsWithChildren } from 'react';
import { Link } from 'react-router-dom';
import type { LinkProps } from 'react-router-dom';
import styles from './Card.module.css';

type CardProps = PropsWithChildren<{
  variant?: 'default' | 'feature' | 'form';
}>;

export function Card({ children, variant = 'default' }: CardProps) {
  return <div className={`${styles.card} ${styles[variant] ?? ''}`}>{children}</div>;
}

export function CardLink({ className = '', ...props }: LinkProps) {
  return <Link {...props} className={`${styles.card} ${styles.link} ${className}`} />;
}
