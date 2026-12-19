import { useEffect, useMemo, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { useApiRead } from '../../shared/api/useApiRead';
import { formatDistance, formatDuration, formatInteger, formatShortUtcDate } from '../../shared/lib/format';
import { Card, Metric, RequestState } from '../../shared/ui';
import { PredictionSection } from '../predictions/PredictionSection';
import { PredictionHistorySection } from '../predictions/PredictionHistorySection';
import { useAuth } from '../auth/model/useAuth';
import { getStatisticsRange, getWeekStartUtc, statisticsWeekOptions } from './statisticsRange';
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

function selectedWeekCount(value: string | null) {
  const parsed = Number(value);
  return statisticsWeekOptions.includes(parsed as (typeof statisticsWeekOptions)[number]) ? parsed : 4;
}

function weeklyPath(weeks: number) {
  const range = getStatisticsRange(weeks);
  const query = new URLSearchParams({ from: range.from.toISOString(), toExclusive: range.toExclusive.toISOString() });
  return `/statistics/weekly?${query}`;
}

function periodLabel(fromUtc: string, toExclusiveUtc: string) {
  const end = new Date(new Date(toExclusiveUtc).getTime() - 1);
  return `${formatShortUtcDate(fromUtc)} – ${formatShortUtcDate(end)} ${end.getUTCFullYear()}`;
}

function WeeklySummary({ data }: { data: WeeklyStatistics }) {
  const count = data.weeks.reduce((sum, week) => sum + week.activityCount, 0);
  const totalMeters = data.weeks.reduce((sum, week) => sum + week.distanceMeters, 0);
  const duration = data.weeks.reduce((sum, week) => sum + (week.totalDurationSeconds ?? 0), 0);
  let timedKilometers = 0;
  let timedSeconds = 0;
  for (const week of data.weeks) {
    if (week.totalDurationSeconds != null && week.weightedAveragePaceSecondsPerKilometer != null
      && week.totalDurationSeconds > 0 && week.weightedAveragePaceSecondsPerKilometer > 0) {
      timedSeconds += week.totalDurationSeconds;
      timedKilometers += week.totalDurationSeconds / week.weightedAveragePaceSecondsPerKilometer;
    }
  }
  const pace = timedKilometers > 0 ? timedSeconds / timedKilometers : null;
  const maxDistance = Math.max(1, ...data.weeks.map((week) => week.distanceMeters));
  const currentWeekStart = getWeekStartUtc(new Date()).toISOString();

  return <>
    <p className={styles.period}>{periodLabel(data.fromUtc, data.toExclusiveUtc)}</p>
    {!count && <p className={styles.muted}>Brak treningów w wybranym okresie.</p>}
    <div className={styles.kpis}>
        <Card><dl><Metric label="Aktywności" value={formatInteger(count)} prominent /></dl></Card>
        <Card><dl><Metric label="Dystans" value={formatDistance(totalMeters)} unit="km" prominent /></dl></Card>
        <Card><dl><Metric label="Czas stopera" value={formatDuration(duration)} prominent /></dl></Card>
        <Card><dl><Metric label="Śr. tempo stopera" value={formatDuration(pace)} unit="min/km" prominent /></dl></Card>
      </div>
      <div className={styles.weekly}>
        <Card>
          <h2 className="section-title">Dystans w tygodniach</h2>
          <div className={styles.chart}>
            <ResponsiveContainer width="100%" height={280}>
              <LineChart data={data.weeks} margin={{ top: 12, right: 12, bottom: 8, left: 8 }}>
                <CartesianGrid stroke="var(--color-chart-grid)" strokeDasharray="3 3" />
                <XAxis
                  dataKey="weekStartUtc"
                  interval={data.weeks.length > 12 ? Math.ceil(data.weeks.length / 8) - 1 : 0}
                  padding={{ left: 8, right: 8 }}
                  scale="point"
                  tickFormatter={(value: string) => formatShortUtcDate(value)}
                  tick={{ fill: 'var(--color-text-secondary)', fontSize: 12 }}
                />
                <YAxis
                  domain={[0, Math.ceil(maxDistance * 1.1)]}
                  tickFormatter={(value: number) => `${formatDistance(value) ?? 0} km`}
                  tick={{ fill: 'var(--color-text-secondary)', fontSize: 12 }}
                  width={58}
                />
                <Tooltip
                  formatter={(value) => [`${formatDistance(Number(value)) ?? 0} km`, 'Dystans']}
                  labelFormatter={(value) => {
                    const week = data.weeks.find((item) => item.weekStartUtc === String(value));
                    return week
                      ? `${formatShortUtcDate(week.weekStartUtc)} · ${week.activityCount} treningów`
                      : value;
                  }}
                />
                <Line
                  dataKey="distanceMeters"
                  dot={{ fill: 'var(--color-chart-distance)', r: 4 }}
                  name="Dystans"
                  stroke="var(--color-chart-distance)"
                  strokeWidth={2}
                  type="linear"
                />
              </LineChart>
            </ResponsiveContainer>
          </div>
          <p className={styles.note}>Najedź na słupek, aby zobaczyć zakres tygodnia, dystans i liczbę treningów.</p>
        </Card>
        <Card>
          <h2 className="section-title">Podsumowanie tygodniowe</h2>
          <div className={styles.tableScroll}>
            <table className={styles.table}>
              <thead><tr><th scope="col">Tydzień od</th><th scope="col">Dystans</th><th scope="col">Treningi</th></tr></thead>
              <tbody>{data.weeks.map((week) => <tr key={week.weekStartUtc} className={week.weekStartUtc === currentWeekStart ? styles.currentRow : undefined}>
                <th scope="row">{formatShortUtcDate(week.weekStartUtc)}</th><td>{formatDistance(week.distanceMeters)} km</td><td>{formatInteger(week.activityCount)}</td>
              </tr>)}</tbody>
            </table>
          </div>
          {data.weeks.some((week) => week.hasIncompleteData || week.weekStartUtc === currentWeekStart) && <p className={styles.note}>Bieżący tydzień jest jeszcze niepełny. Część treningów może mieć niekompletne dane.</p>}
        </Card>
      </div>
  </>;
}

export function StatisticsPage() {
  const { http } = useAuth();
  const [searchParams, setSearchParams] = useSearchParams();
  const weeks = selectedWeekCount(searchParams.get('weeks'));
  const path = useMemo(() => weeklyPath(weeks), [weeks]);
  const { result, retry } = useApiRead<WeeklyStatistics>(http, path);
  const [displayedData, setDisplayedData] = useState<WeeklyStatistics | null>(null);

  useEffect(() => {
    if (result.status === 'ready') {
      setDisplayedData(result.data);
    }
  }, [result]);

  return <section>
    <h1 className="page-title">Statystyki</h1>
    <div className={styles.rangeControls} role="group" aria-label="Zakres statystyk">
      {statisticsWeekOptions.map((option) => <button
        className={option === weeks ? styles.rangeActive : styles.rangeButton}
        key={option}
        onClick={() => setSearchParams({ weeks: String(option) })}
        type="button"
      >{option} tygodnie</button>)}
    </div>
    <div className={styles.sections}>
      {result.status === 'loading' && !displayedData && <RequestState message="Wczytywanie statystyk…" />}
      {result.status === 'error' && !displayedData && <RequestState message="Nie udało się wczytać statystyk." retry={retry} />}
      {displayedData && <WeeklySummary data={displayedData} />}
      <PredictionSection />
      <PredictionHistorySection />
    </div>
  </section>;
}
