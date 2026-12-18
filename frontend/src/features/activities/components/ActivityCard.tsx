import { CardLink, Icon, Metric } from '../../../shared/ui';
import { formatDistance, formatDuration, formatInteger, formatLocalDateTime } from '../../../shared/lib/format';
import type { ActivityListItem } from '../api/activities.contracts';
import styles from './ActivityCard.module.css';

export function ActivityCard({ item }: { item: ActivityListItem }) {
  const { activityKey, activity } = item;
  const { name, startedAtUtc, distanceMeters, elapsedDurationSeconds, averageHeartRateBpm } = activity;
  const pace = elapsedDurationSeconds != null && distanceMeters != null && distanceMeters > 0
    ? elapsedDurationSeconds / (distanceMeters / 1000)
    : null;

  return (
    <article className={styles.activity}>
      <CardLink
        className={styles.card}
        to={`/activities/${encodeURIComponent(activityKey)}`}
        aria-labelledby={`title-${activityKey}`}
        state={{ fromTimeline: true }}
      >
        <div className={styles.heading}>
          <div className={styles.icon}><Icon name="run" /></div>
          <div className={styles.description}>
            <h3 id={`title-${activityKey}`}>{name?.trim() || 'Bieg'}</h3>
            {startedAtUtc && <time dateTime={startedAtUtc}>{formatLocalDateTime(startedAtUtc)}</time>}
          </div>
          <Icon className={styles.chevron} name="chevron" />
        </div>
        <dl className={styles.metrics}>
          <Metric label="Dystans" value={formatDistance(distanceMeters)} unit="km" prominent />
          <Metric label="Czas całkowity" value={formatDuration(elapsedDurationSeconds)} />
          <Metric label="Tempo całkowite" value={formatDuration(pace)} unit="min/km" />
          <Metric label="Śr. tętno" value={formatInteger(averageHeartRateBpm)} unit="bpm" accent />
        </dl>
      </CardLink>
    </article>
  );
}
