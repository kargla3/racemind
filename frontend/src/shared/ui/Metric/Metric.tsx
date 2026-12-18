import type { ReactNode } from 'react';
import styles from './Metric.module.css';

type MetricProps = {
  label: ReactNode;
  value: string | null;
  unit?: string;
  detail?: string;
  prominent?: boolean;
  accent?: boolean;
};

export function Metric({ label, value, unit, detail, prominent = false, accent = false }: MetricProps) {
  return (
    <div className={styles.metric}>
      <dt className={accent ? styles.accent : undefined}>{label}</dt>
      <dd className={prominent ? styles.prominent : undefined}>
        {value === null ? (
          <><span aria-hidden="true">—</span><span className="sr-only">Brak danych</span></>
        ) : (
          <>{value}{unit && <> <span className={styles.unit}>{unit}</span></>}</>
        )}
        {detail && <span className={styles.detail}>{detail}</span>}
      </dd>
    </div>
  );
}
