import { useCallback, useEffect, useMemo, useState } from 'react';
import { formatDistance, formatDuration, formatInteger, formatShortUtcDate } from '../../../shared/lib/format';
import { Card, Metric, RequestState } from '../../../shared/ui';
import { useAuth } from '../../auth/model/useAuth';
import type { ActivityListItem } from '../api/activities.contracts';
import { listRunsInRange } from '../api/activities.api';
import { getWeekStartUtc } from '../../statistics/statisticsRange';
import styles from './WeeklyTrainingSummary.module.css';

type WeeklyStatistics = {
  activityCount: number;
  distanceMeters: number;
  totalDurationSeconds: number | null;
  weightedAveragePaceSecondsPerKilometer: number | null;
};

type VolumeChange = {
  currentWeek: WeeklyStatistics;
  previousWeek: WeeklyStatistics;
};

type DailySummary = {
  label: string;
  date: Date;
  distanceMeters: number;
  activityCount: number;
  isToday: boolean;
  isFuture: boolean;
};

function createDays(from: Date, now: Date): DailySummary[] {
  const labels = ['Pon', 'Wt', 'Śr', 'Czw', 'Pt', 'Sob', 'Nd'];
  return labels.map((label, index) => {
    const date = new Date(from);
    date.setUTCDate(date.getUTCDate() + index);
    const next = new Date(date);
    next.setUTCDate(next.getUTCDate() + 1);
    return {
      label,
      date,
      distanceMeters: 0,
      activityCount: 0,
      isToday: now >= date && now < next,
      isFuture: now < date,
    };
  });
}

function summarizeDays(items: ActivityListItem[], from: Date, now: Date) {
  const days = createDays(from, now);
  for (const item of items) {
    if (!item.activity.startedAtUtc || item.activity.distanceMeters == null) continue;
    const startedAt = new Date(item.activity.startedAtUtc);
    const index = Math.floor((startedAt.getTime() - from.getTime()) / 86_400_000);
    if (index < 0 || index >= days.length) continue;
    days[index].distanceMeters += Math.max(0, item.activity.distanceMeters);
    days[index].activityCount += 1;
  }
  return days;
}

async function loadAllRuns(http: ReturnType<typeof useAuth>['http'], from: string, toExclusive: string, signal: AbortSignal) {
  const items: ActivityListItem[] = [];
  let cursor: string | null = null;
  for (;;) {
    const page = await listRunsInRange(http, from, toExclusive, cursor, signal);
    items.push(...page.items);
    if (!page.nextCursor || page.nextCursor === cursor) return items;
    cursor = page.nextCursor;
  }
}

export function WeeklyTrainingSummary() {
  const { http } = useAuth();
  const [attempt, setAttempt] = useState(0);
  const [summary, setSummary] = useState<{ volume: VolumeChange; days: DailySummary[] } | null>(null);
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading');
  const [now] = useState(() => new Date());
  const range = useMemo(() => {
    const from = getWeekStartUtc(now);
    const toExclusive = new Date(from);
    toExclusive.setUTCDate(toExclusive.getUTCDate() + 7);
    return { from, toExclusive };
  }, [now]);
  const load = useCallback(async (signal: AbortSignal) => {
    setStatus('loading');
    try {
      const [volume, activities] = await Promise.all([
        http.request<VolumeChange>('/statistics/volume-change', { signal }),
        loadAllRuns(http, range.from.toISOString(), range.toExclusive.toISOString(), signal),
      ]);
      if (signal.aborted) return;
      setSummary({ volume, days: summarizeDays(activities, range.from, now) });
      setStatus('ready');
    } catch {
      if (!signal.aborted) setStatus('error');
    }
  }, [http, now, range.from, range.toExclusive]);

  useEffect(() => {
    const controller = new AbortController();
    void load(controller.signal);
    return () => controller.abort();
  }, [attempt, load]);

  if (status === 'loading') {
    return <Card><div className={styles.skeleton} aria-label="Wczytywanie podsumowania tygodnia" /></Card>;
  }
  if (status === 'error') {
    return <Card><RequestState message="Nie udało się wczytać podsumowania tygodnia." retry={() => setAttempt((value) => value + 1)} /></Card>;
  }
  if (!summary) return null;

  const current = summary.volume.currentWeek;
  const maxDistance = Math.max(1, ...summary.days.map((day) => day.distanceMeters));
  return <Card variant="feature">
    <div className={styles.layout}>
      <div>
        <div className={styles.headingRow}>
          <div>
            <h2 className="section-title">Ten tydzień</h2>
            <p className={styles.period}>{formatShortUtcDate(range.from)} – {formatShortUtcDate(new Date(range.toExclusive.getTime() - 1))}</p>
          </div>
        </div>
        <div className={styles.metrics}>
          <Metric label="Dystans" value={formatDistance(current.distanceMeters)} unit="km" prominent />
          <Metric label="Treningi" value={formatInteger(current.activityCount)} />
          <Metric label="Czas" value={formatDuration(current.activityCount === 0 ? 0 : current.totalDurationSeconds)} />
          <Metric label="Śr. tempo" value={formatDuration(current.weightedAveragePaceSecondsPerKilometer)} unit="min/km" />
        </div>
      </div>
      <div>
        <p className={styles.chartTitle}>Dystans dziennie</p>
        <div className={styles.chart}>
          {summary.days.map((day) => {
            const height = day.distanceMeters > 0 ? Math.max(6, day.distanceMeters / maxDistance * 100) : 0;
            const description = `${day.label}: ${formatDistance(day.distanceMeters) ?? 0} km, ${day.activityCount} treningów`;
            return <div className={`${styles.day} ${day.isToday ? styles.today : ''} ${day.isFuture ? styles.future : ''}`} key={day.label}>
              <span className={styles.barArea} title={description}><span className={styles.bar} style={{ height: `${height}%` }} /></span>
              <span className={styles.dayLabel}>{day.label}</span>
            </div>;
          })}
        </div>
      </div>
    </div>
  </Card>;
}
