import { useMemo } from 'react';
import { useApiRead } from '../../shared/api/useApiRead';
import { formatDistance, formatDuration, formatInteger, formatShortUtcDate } from '../../shared/lib/format';
import { Card, Metric, RequestState } from '../../shared/ui';
import { useAuth } from '../auth/model/useAuth';
import { PredictionSection } from '../predictions/PredictionSection';
import { PredictionHistorySection } from '../predictions/PredictionHistorySection';
import styles from './StatisticsPage.module.css';

type Week = {
  weekStartUtc: string;
  activityCount: number;
  distanceMeters: number;
  totalDurationSeconds: number | null;
  weightedAveragePaceSecondsPerKilometer: number | null;
  hasIncompleteData: boolean;
};

type WeeklyStatistics = {
  fromUtc: string;
  toExclusiveUtc: string;
  weeks: Week[];
};

function weeklyPath() {
  const end = new Date();
  const daysSinceMonday = (end.getUTCDay() + 6) % 7;
  end.setUTCDate(end.getUTCDate() - daysSinceMonday + 7);
  end.setUTCHours(0, 0, 0, 0);
  const start = new Date(end);
  start.setUTCDate(start.getUTCDate() - 28);
  const query = new URLSearchParams({ from: start.toISOString(), toExclusive: end.toISOString() });
  return `/statistics/weekly?${query}`;
}

function WeeklySummary({ data }: { data: WeeklyStatistics }) {
  const { weeks, fromUtc, toExclusiveUtc } = data;
  const count = weeks.reduce((sum, week) => sum + week.activityCount, 0);
  const inclusiveEnd = new Date(new Date(toExclusiveUtc).getTime() - 1);
  const period = `${formatShortUtcDate(fromUtc)} – ${formatShortUtcDate(inclusiveEnd)} ${inclusiveEnd.getUTCFullYear()}`;

  if (!count) {
    return <Card><p className={styles.muted}>Brak treningów w okresie {period}.</p></Card>;
  }

  const totalMeters = weeks.reduce((sum, week) => sum + week.distanceMeters, 0);
  const duration = weeks.reduce((sum, week) => sum + (week.totalDurationSeconds ?? 0), 0);
  let timedKilometers = 0;
  let timedSeconds = 0;
  for (const week of weeks) {
    if (week.totalDurationSeconds && week.weightedAveragePaceSecondsPerKilometer) {
      timedSeconds += week.totalDurationSeconds;
      timedKilometers += week.totalDurationSeconds / week.weightedAveragePaceSecondsPerKilometer;
    }
  }
  const pace = timedKilometers > 0 ? timedSeconds / timedKilometers : null;
  const scaleKm = Math.max(1, Math.ceil(Math.max(...weeks.map((week) => week.distanceMeters)) / 5000) * 5);

  return (
    <>
      <p className={styles.period}>{period}</p>
      <div className={styles.kpis}>
        <Card><dl><Metric label="Aktywności" value={formatInteger(count)} prominent /></dl></Card>
        <Card><dl><Metric label="Dystans" value={formatDistance(totalMeters)} unit="km" prominent /></dl></Card>
        <Card><dl><Metric label="Czas stopera" value={formatDuration(duration || null)} prominent /></dl></Card>
        <Card><dl><Metric label="Śr. tempo stopera" value={formatDuration(pace)} unit="min/km" prominent /></dl></Card>
      </div>
      <div className={styles.weekly}>
        <Card>
          <h2 className="section-title">Dystans w tygodniach</h2>
          <div className={styles.chart} aria-hidden="true">
            <div className={styles.axis}><span>{scaleKm} km</span><span>0 km</span></div>
            {weeks.map((week) => (
              <div className={styles.column} key={week.weekStartUtc}>
                <div className={styles.plot}>
                  <span className={styles.bar} style={{ height: `${week.distanceMeters / (scaleKm * 10)}%` }} />
                </div>
                <span>{formatShortUtcDate(week.weekStartUtc)}</span>
              </div>
            ))}
          </div>
        </Card>
        <Card>
          <h2 className="section-title">Podsumowanie tygodniowe</h2>
          <table className={styles.table}>
            <thead><tr><th scope="col">Tydzień od</th><th scope="col">Dystans</th><th scope="col">Treningi</th></tr></thead>
            <tbody>
              {weeks.map((week) => (
                <tr key={week.weekStartUtc}>
                  <th scope="row">{formatShortUtcDate(week.weekStartUtc)}</th>
                  <td>{formatDistance(week.distanceMeters)} km</td>
                  <td>{formatInteger(week.activityCount)}</td>
                </tr>
              ))}
            </tbody>
          </table>
          {weeks.some((week) => week.hasIncompleteData) && (
            <p className={styles.note}>Część treningów ma niekompletne dane o czasie lub dystansie.</p>
          )}
        </Card>
      </div>
    </>
  );
}

export function StatisticsPage() {
  const { http } = useAuth();
  const path = useMemo(weeklyPath, []);
  const { result, retry } = useApiRead<WeeklyStatistics>(http, path);

  return (
    <section>
      <h1 className="page-title">Statystyki</h1>
      <div className={styles.sections}>
        {result.status === 'loading' && <RequestState message="Wczytywanie statystyk…" />}
        {result.status === 'error' && <RequestState message="Nie udało się wczytać statystyk." retry={retry} />}
        {result.status === 'ready' && <WeeklySummary data={result.data} />}
        <PredictionSection />
        <PredictionHistorySection />
      </div>
    </section>
  );
}
