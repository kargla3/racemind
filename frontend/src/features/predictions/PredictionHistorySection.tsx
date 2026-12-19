import { useMemo, useState } from 'react';
import {
  Area,
  CartesianGrid,
  Line,
  LineChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import { useApiRead } from '../../shared/api/useApiRead';
import { formatDistance, formatDuration, formatShortUtcDate } from '../../shared/lib/format';
import { Card, Metric, RequestState } from '../../shared/ui';
import { useAuth } from '../auth/model/useAuth';
import styles from './PredictionHistorySection.module.css';

type HistoryPoint = {
  asOfUtc: string;
  asOfActivityId: string;
  targetDistanceMeters: number;
  status: string;
  predictedDurationSeconds: number | null;
  predictedPaceSecondsPerKilometer: number | null;
  referenceCount: number;
  warnings: { code: string }[];
};

type PredictionHistory = {
  status: string;
  historyDays: number;
  windowDays: number;
  points: HistoryPoint[];
};

const ranges = [
  { label: '3 mies.', days: 90 },
  { label: '6 mies.', days: 180 },
  { label: '12 mies.', days: 365 },
];

const targets = [
  { label: '5 km', meters: 5000 },
  { label: '10 km', meters: 10000 },
  { label: 'Półmaraton', meters: 21097.5 },
  { label: 'Maraton', meters: 42195 },
];

function formatChange(seconds: number | null) {
  if (seconds == null) {
    return null;
  }

  const absolute = formatDuration(Math.abs(seconds));
  return `${seconds > 0 ? '+' : seconds < 0 ? '−' : ''}${absolute}`;
}

function HistoryTooltip({
  active,
  payload,
}: {
  active?: boolean;
  payload?: Array<{ payload: HistoryPoint & { label: string } }>;
}) {
  if (!active || !payload?.length) {
    return null;
  }

  const point = payload[0].payload;
  return (
    <div className={styles.tooltip}>
      <strong>{point.label}</strong>
      <span>Czas: {formatDuration(point.predictedDurationSeconds) ?? 'Brak danych'}</span>
      <span>Tempo: {formatDuration(point.predictedPaceSecondsPerKilometer) ?? 'Brak danych'} min/km</span>
      <span>Źródła: {point.referenceCount}</span>
    </div>
  );
}

export function PredictionHistorySection() {
  const { http } = useAuth();
  const [historyDays, setHistoryDays] = useState(180);
  const [targetDistance, setTargetDistance] = useState(10000);
  const path = `/predictions/history?historyDays=${historyDays}&windowDays=90`;
  const { result, retry } = useApiRead<PredictionHistory>(http, path);
  const selectedTarget = targets.find((target) => target.meters === targetDistance) ?? targets[1];
  const points = result.status === 'ready'
    ? result.data.points
      .filter((point) => point.targetDistanceMeters === selectedTarget.meters
        && point.status === 'computed'
        && point.predictedDurationSeconds != null)
      .map((point) => ({
        ...point,
        label: formatShortUtcDate(point.asOfUtc),
      }))
    : [];
  const chartDomain = useMemo<[number, number]>(() => {
    if (points.length === 0) {
      return [0, 1];
    }

    const values = points.map((point) => point.predictedDurationSeconds ?? 0);
    const minimum = Math.min(...values);
    const maximum = Math.max(...values);
    const padding = Math.max(30, (maximum - minimum) * 0.1);
    return [Math.max(1, minimum - padding), maximum + padding];
  }, [points]);
  const summary = useMemo(() => {
    if (points.length === 0) {
      return { latest: null, best: null, change: null, changePercent: null };
    }

    const first = points[0].predictedDurationSeconds;
    const latest = points[points.length - 1].predictedDurationSeconds;
    const best = Math.min(...points.map((point) => point.predictedDurationSeconds ?? Infinity));
    const change = first != null && latest != null ? latest - first : null;
    return {
      latest,
      best: Number.isFinite(best) ? best : null,
      change,
      changePercent: first && change != null ? (change / first) * 100 : null,
    };
  }, [points]);

  return (
    <Card>
      <section>
        <h2 className="section-title">Historia predykcji</h2>
        <div className={styles.controls}>
          <div className={styles.controlGroup} aria-label="Dystans predykcji">
            {targets.map((target) => (
              <button
                className={target.meters === selectedTarget.meters ? styles.selected : styles.control}
                key={target.meters}
                onClick={() => setTargetDistance(target.meters)}
                type="button"
              >
                {target.label}
              </button>
            ))}
          </div>
          <div className={styles.controlGroup} aria-label="Zakres historii">
            {ranges.map((range) => (
              <button
                className={range.days === historyDays ? styles.selected : styles.control}
                key={range.days}
                onClick={() => setHistoryDays(range.days)}
                type="button"
              >
                {range.label}
              </button>
            ))}
          </div>
        </div>
        {result.status === 'loading' && <RequestState message="Wczytywanie historii predykcji…" />}
        {result.status === 'error' && (
          <RequestState message="Nie udało się wczytać historii predykcji." retry={retry} />
        )}
        {result.status === 'ready' && points.length === 0 && (
          <p className={styles.muted}>Brak wystarczających danych do pokazania historii dla tego dystansu.</p>
        )}
        {result.status === 'ready' && points.length > 0 && (
          <>
            <div className={styles.summary}>
              <Metric label="Ostatnia predykcja" value={formatDuration(summary.latest)} prominent />
              <Metric label="Najlepsza predykcja" value={formatDuration(summary.best)} prominent />
              <div className={styles.summaryMetric}>
                <dt>Zmiana od początku okresu</dt>
                <dd className={summary.change != null && summary.change < 0 ? styles.improvement : undefined}>
                  {formatChange(summary.change) ?? 'Brak danych'}
                  {summary.changePercent != null && (
                    <span className={styles.detail}>
                      {summary.changePercent > 0 ? '+' : ''}{summary.changePercent.toFixed(1)}%
                    </span>
                  )}
                </dd>
              </div>
            </div>
            <div className={styles.chart}>
              <ResponsiveContainer width="100%" height={280}>
                <LineChart data={points} margin={{ top: 12, right: 16, bottom: 8, left: 8 }}>
                  <CartesianGrid stroke="var(--color-chart-grid)" strokeDasharray="3 3" />
                  <XAxis dataKey="label" tick={{ fill: 'var(--color-text-secondary)', fontSize: 12 }} />
                  <YAxis
                    dataKey="predictedDurationSeconds"
                    domain={chartDomain}
                    reversed
                    tickFormatter={(value: number) => formatDuration(value) ?? ''}
                    tick={{ fill: 'var(--color-text-secondary)', fontSize: 12 }}
                    width={58}
                  />
                  <Tooltip content={<HistoryTooltip />} />
                  <Area dataKey="predictedDurationSeconds" fill="var(--color-accent-soft)" stroke="none" type="linear" />
                  <Line
                    dataKey="predictedDurationSeconds"
                    dot={{ fill: 'var(--color-chart-distance)', r: 3 }}
                    name={`${formatDistance(selectedTarget.meters)} km`}
                    stroke="var(--color-chart-distance)"
                    strokeWidth={2}
                    type="linear"
                  />
                </LineChart>
              </ResponsiveContainer>
            </div>
          </>
        )}
        <p className={styles.note}>
          Historia przedstawia zmiany szacowanych możliwości biegowych na podstawie zarejestrowanych treningów,
          a nie rzeczywiście osiągnięte wyniki zawodów.
        </p>
      </section>
    </Card>
  );
}
