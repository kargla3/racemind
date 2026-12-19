import { Link, useLocation, useNavigate, useParams } from 'react-router-dom';
import { useApiRead } from '../../../shared/api/useApiRead';
import { formatDistance, formatDuration, formatInteger, formatLocalDateTime } from '../../../shared/lib/format';
import { Card, Icon, Metric, RequestState } from '../../../shared/ui';
import { useAuth } from '../../auth/model/useAuth';
import { PredictionSection } from '../../predictions/PredictionSection';
import styles from './ActivityDetailsPage.module.css';

type ActivityDetails = {
  name: string | null;
  description: string | null;
  distanceMeters: number | null;
  sport: { typeKey: string | null } | null;
  time: { startedAtUtc: string | null; elapsedDurationSeconds: number | null } | null;
  heartRate: { averageBpm: number | null; maxBpm: number | null } | null;
  bodyBattery: { change: number | null } | null;
  elevation: { gainMeters: number | null } | null;
  running: { averageCadenceStepsPerMinute: number | null; steps: number | null } | null;
  power: { averageWatts: number | null } | null;
  training: { load: number | null } | null;
};

export function ActivityDetailsPage() {
  const { activityId } = useParams();
  const { http } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const { result, retry } = useApiRead<ActivityDetails>(
    http, activityId ? `/activities/${encodeURIComponent(activityId)}/details` : null,
  );

  const activity = result.status === 'ready' ? result.data : null;
  const time = activity?.time?.elapsedDurationSeconds;
  const distance = activity?.distanceMeters;
  const pace = time != null && distance != null && distance > 0 ? time / (distance / 1000) : null;
  const type = activity?.sport?.typeKey ?? '';
  const isRun = /running|_run$|^run$/i.test(type);
  const extended = [
    { label: 'Maks. tętno', value: formatInteger(activity?.heartRate?.maxBpm), unit: 'bpm' },
    { label: 'Śr. kadencja', value: formatInteger(activity?.running?.averageCadenceStepsPerMinute), unit: 'kroków/min' },
    { label: 'Zmiana Body Battery', value: formatInteger(activity?.bodyBattery?.change), unit: 'pkt' },
    { label: 'Kroki', value: formatInteger(activity?.running?.steps) },
    { label: 'Śr. moc', value: formatInteger(activity?.power?.averageWatts), unit: 'W' },
    { label: 'Obciążenie', value: formatInteger(activity?.training?.load) },
  ].filter((metric) => metric.value !== null);

  return (
    <section>
      <Link
        className={styles.back}
        to="/timeline"
        onClick={(event) => {
          if (location.state?.fromTimeline && !event.metaKey && !event.ctrlKey && !event.shiftKey && !event.altKey) {
            event.preventDefault();
            navigate(-1);
          }
        }}
      ><Icon name="back" /> Wróć do treningów</Link>
      {result.status === 'loading' && <RequestState message="Wczytywanie treningu…" />}
      {result.status === 'error' && (
        result.code === 404 ? <h1 className="page-title">Nie znaleziono treningu</h1>
          : <RequestState message="Nie udało się wczytać treningu." retry={retry} />
      )}
      {activity && (
        <>
          <h1 className="page-title">{activity.name?.trim() || (isRun ? 'Bieg' : 'Trening')}</h1>
          {(isRun || activity.time?.startedAtUtc) && (
            <p className={styles.date}>
              {isRun && <span>Bieg</span>}
              {activity.time?.startedAtUtc && (
                <time dateTime={activity.time.startedAtUtc}>{formatLocalDateTime(activity.time.startedAtUtc)}</time>
              )}
            </p>
          )}
          <div className={styles.sections}>
            <Card>
              <dl className={styles.metrics}>
                <Metric label="Dystans" value={formatDistance(distance)} unit="km" prominent />
                <Metric label="Czas całkowity" value={formatDuration(time)} />
                <Metric label="Tempo całkowite" value={formatDuration(pace)} unit="min/km" />
                <Metric label="Śr. tętno" value={formatInteger(activity.heartRate?.averageBpm)} unit="bpm" accent />
                {activity.elevation?.gainMeters != null && (
                  <Metric label="Przewyższenie" value={formatInteger(activity.elevation.gainMeters)} unit="m" />
                )}
              </dl>
            </Card>
            {(activity.description || extended.length > 0) && (
              <Card>
                <h2 className="section-title">Szczegóły wysiłku</h2>
                {activity.description && <p className={styles.description}>{activity.description}</p>}
                {extended.length > 0 && (
                  <dl className={styles.metrics}>
                    {extended.map((metric) => <Metric key={metric.label} {...metric} />)}
                  </dl>
                )}
              </Card>
            )}
            {isRun && activityId ? <PredictionSection activityId={activityId} /> : (
              <Card><p>Predykcja jest dostępna dla treningów biegowych.</p></Card>
            )}
          </div>
        </>
      )}
    </section>
  );
}
