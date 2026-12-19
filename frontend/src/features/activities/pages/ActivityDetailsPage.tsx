import type { ReactNode } from 'react';
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom';
import { useApiRead } from '../../../shared/api/useApiRead';
import { formatDistance, formatDuration, formatInteger, formatLocalDateTime, formatNumber } from '../../../shared/lib/format';
import { Card, Icon, Metric, RequestState } from '../../../shared/ui';
import type { ActivityDetails } from '../api/activityDetails.contracts';
import { useAuth } from '../../auth/model/useAuth';
import { PredictionSection } from '../../predictions/PredictionSection';
import styles from './ActivityDetailsPage.module.css';

function paceFromSpeed(speed: number | null | undefined) {
  return speed != null && Number.isFinite(speed) && speed > 0 ? formatDuration(1000 / speed) : null;
}

function paceFromDuration(duration: number | null | undefined, distance: number | null | undefined) {
  return duration != null && distance != null && duration >= 0 && distance > 0
    ? formatDuration(duration / (distance / 1000))
    : null;
}

function sportLabel(typeKey: string | null | undefined) {
  const key = typeKey?.toLowerCase();
  if (key?.includes('run')) return 'Bieg';
  if (key?.includes('walk')) return 'Spacer';
  if (key?.includes('bike') || key?.includes('cycling')) return 'Rower';
  if (key?.includes('hike')) return 'Wędrówka';
  return typeKey || 'Aktywność';
}

function MetricGrid({ children }: { children: ReactNode }) {
  return <dl className={styles.metrics}>{children}</dl>;
}

function PaceSection({ activity }: { activity: ActivityDetails }) {
  return <Card>
    <h2 className="section-title">Czas i tempo</h2>
    <MetricGrid>
      <Metric label="Czas całkowity" value={formatDuration(activity.time?.elapsedDurationSeconds)} />
      <Metric label="Czas stopera" value={formatDuration(activity.time?.timerDurationSeconds)} />
      <Metric label="Czas w ruchu" value={formatDuration(activity.time?.movingDurationSeconds)} />
      <Metric label="Tempo całkowite" value={paceFromDuration(activity.time?.elapsedDurationSeconds, activity.distanceMeters)} unit="min/km" />
      <Metric label="Tempo w ruchu" value={paceFromSpeed(activity.speed?.averageMovingMetersPerSecond)} unit="min/km" />
      <Metric label="Najszybsze tempo" value={paceFromSpeed(activity.speed?.maxMetersPerSecond)} unit="min/km" />
      <Metric label="Tempo skorygowane o nachylenie" value={paceFromSpeed(activity.speed?.gradeAdjustedAverageMetersPerSecond)} unit="min/km" />
    </MetricGrid>
    {activity.speed?.gradeAdjustedAverageMetersPerSecond != null && <p className={styles.note}>GAP to tempo uwzględniające nachylenie terenu.</p>}
  </Card>;
}

function HeartRateSection({ activity }: { activity: ActivityDetails }) {
  const heartRate = activity.heartRate;
  const minimum = heartRate?.minBpm;
  const average = heartRate?.averageBpm;
  const maximum = heartRate?.maxBpm;
  const values = [minimum, average, maximum];
  if (!values.some((value) => value != null)) return null;
  const complete = values.every((value): value is number => value != null);
  const position = complete && maximum !== minimum
    ? ((average - minimum) / (maximum - minimum)) * 100
    : null;
  return <Card>
    <h2 className="section-title">Tętno</h2>
    <MetricGrid>
      <Metric label="Minimalne" value={formatInteger(heartRate?.minBpm)} unit="bpm" />
      <Metric label="Średnie" value={formatInteger(heartRate?.averageBpm)} unit="bpm" prominent accent />
      <Metric label="Maksymalne" value={formatInteger(heartRate?.maxBpm)} unit="bpm" />
    </MetricGrid>
    {position != null && <div className={styles.heartScale} aria-label="Zakres tętna od minimalnego do maksymalnego"><span className={styles.heartMarker} style={{ left: `${Math.min(100, Math.max(0, position))}%` }} /></div>}
  </Card>;
}

function RunningDynamicsSection({ activity }: { activity: ActivityDetails }) {
  const running = activity.running;
  const hasData = [running?.averageCadenceStepsPerMinute, running?.maxCadenceStepsPerMinute, running?.averageStrideLengthMeters, running?.averageVerticalOscillationMeters, running?.steps].some((value) => value != null);
  if (!hasData) return null;
  return <Card>
    <h2 className="section-title">Dynamika biegu</h2>
    <MetricGrid>
      <Metric label="Średnia kadencja" value={formatInteger(running?.averageCadenceStepsPerMinute)} unit="kroków/min" />
      <Metric label="Maksymalna kadencja" value={formatInteger(running?.maxCadenceStepsPerMinute)} unit="kroków/min" />
      <Metric label="Długość kroku" value={formatNumber(running?.averageStrideLengthMeters)} unit="m" />
      <Metric label="Oscylacja pionowa" value={formatNumber(running?.averageVerticalOscillationMeters == null ? null : running.averageVerticalOscillationMeters * 100)} unit="cm" />
      <Metric label="Liczba kroków" value={formatInteger(running?.steps)} unit="kroki" />
    </MetricGrid>
  </Card>;
}

function ElevationSection({ activity }: { activity: ActivityDetails }) {
  const elevation = activity.elevation;
  const hasData = [elevation?.gainMeters, elevation?.lossMeters, elevation?.minMeters, elevation?.maxMeters, elevation?.averageMeters].some((value) => value != null);
  if (!hasData) return null;
  return <Card>
    <h2 className="section-title">Wysokość i teren</h2>
    <div className={styles.elevationHighlights}>
      <Metric label={<><Icon name="up" /> Podejścia</>} value={formatNumber(elevation?.gainMeters)} unit="m" />
      <Metric label={<><Icon name="down" /> Zejścia</>} value={formatNumber(elevation?.lossMeters)} unit="m" />
    </div>
    <MetricGrid>
      <Metric label="Minimalna wysokość" value={formatNumber(elevation?.minMeters)} unit="m" />
      <Metric label="Maksymalna wysokość" value={formatNumber(elevation?.maxMeters)} unit="m" />
      <Metric label="Średnia wysokość" value={formatNumber(elevation?.averageMeters)} unit="m" />
    </MetricGrid>
  </Card>;
}

function PowerSection({ activity }: { activity: ActivityDetails }) {
  const power = activity.power;
  const hasData = [power?.averageWatts, power?.minWatts, power?.maxWatts].some((value) => value != null);
  if (!hasData) return null;
  return <Card><h2 className="section-title">Moc biegowa</h2><MetricGrid>
    <Metric label="Średnia" value={formatInteger(power?.averageWatts)} unit="W" prominent />
    <Metric label="Minimalna" value={formatInteger(power?.minWatts)} unit="W" />
    <Metric label="Maksymalna" value={formatInteger(power?.maxWatts)} unit="W" />
  </MetricGrid></Card>;
}

function AdditionalMetrics({ activity }: { activity: ActivityDetails }) {
  const metrics = [
    <Metric key="calories" label="Spalone kalorie" value={formatNumber(activity.energy?.caloriesKilocalories)} unit="kcal" />,
    <Metric key="loss" label="Szacowana utrata płynów" value={formatNumber(activity.hydration?.estimatedLossMilliliters)} unit="ml" />,
    <Metric key="consumed" label="Spożyte płyny" value={formatNumber(activity.hydration?.consumedMilliliters)} unit="ml" />,
    <Metric key="battery" label="Zmiana Body Battery" value={formatInteger(activity.bodyBattery?.change)} unit="pkt" />,
    <Metric key="moderate" label="Intensywność umiarkowana" value={formatNumber(activity.intensity?.moderateMinutes)} unit="min" />,
    <Metric key="vigorous" label="Intensywność wysoka" value={formatNumber(activity.intensity?.vigorousMinutes)} unit="min" />,
    <Metric key="laps" label="Liczba okrążeń" value={formatInteger(activity.device?.lapCount)} />,
    <Metric key="device" label="Urządzenie" value={activity.device?.manufacturer ?? null} />,
  ].filter((metric) => metric.props.value !== null);
  if (metrics.length === 0 && !activity.description) return null;
  return <Card><details><summary className="section-title">Dodatkowe informacje</summary>
    {activity.description && <p className={styles.description}>{activity.description}</p>}
    {metrics.length > 0 && <MetricGrid>{metrics}</MetricGrid>}
  </details></Card>;
}

export function ActivityDetailsPage() {
  const { activityId } = useParams();
  const { http } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const { result, retry } = useApiRead<ActivityDetails>(http, activityId ? `/activities/${encodeURIComponent(activityId)}/details` : null);
  const activity = result.status === 'ready' ? result.data : null;
  const isRun = /running|_run$|^run$/i.test(activity?.sport?.typeKey ?? '');

  return <section>
    <Link className={styles.back} to="/timeline" onClick={(event) => {
      if (location.state?.fromTimeline && !event.metaKey && !event.ctrlKey && !event.shiftKey && !event.altKey) {
        event.preventDefault();
        navigate(-1);
      }
    }}><Icon name="back" /> Wróć do treningów</Link>
    {result.status === 'loading' && (
      <div className={styles.detailLoader} role="status" aria-label="Wczytywanie treningu">
        <span className={styles.spinner} aria-hidden="true" />
      </div>
    )}
    {result.status === 'error' && (result.code === 404 ? <h1 className="page-title">Nie znaleziono treningu</h1> : <RequestState message="Nie udało się wczytać treningu." retry={retry} />)}
    {activity && <>
      <header className={styles.header}>
        <div><p className={styles.activityType}>{sportLabel(activity.sport?.typeKey)}</p><h1 className="page-title">{activity.name?.trim() || (isRun ? 'Bieg' : 'Trening')}</h1><p className={styles.date}>{activity.time?.startedAtUtc && <time dateTime={activity.time.startedAtUtc}>{formatLocalDateTime(activity.time.startedAtUtc)}</time>}{activity.location?.name && <span>{activity.location.name}</span>}</p></div>
        <div className={styles.badges}>{activity.flags?.isPersonalRecord && <span className={styles.badge}>Rekord życiowy</span>}{activity.event?.typeKey?.toLowerCase().includes('race') && <span className={styles.badge}>Zawody</span>}</div>
      </header>
      <div className={styles.sections}>
        <Card><MetricGrid><Metric label="Dystans" value={formatDistance(activity.distanceMeters)} unit="km" prominent /><Metric label="Czas całkowity" value={formatDuration(activity.time?.elapsedDurationSeconds)} /><Metric label="Tempo całkowite" value={paceFromDuration(activity.time?.elapsedDurationSeconds, activity.distanceMeters)} unit="min/km" /><Metric label="Śr. tętno" value={formatInteger(activity.heartRate?.averageBpm)} unit="bpm" accent /><Metric label="Przewyższenie" value={formatNumber(activity.elevation?.gainMeters)} unit="m" /></MetricGrid></Card>
        <div className={styles.twoColumns}><PaceSection activity={activity} /><HeartRateSection activity={activity} /></div>
        <RunningDynamicsSection activity={activity} />
        <div className={styles.twoColumns}><ElevationSection activity={activity} /><PowerSection activity={activity} /></div>
        <AdditionalMetrics activity={activity} />
        {isRun && activityId ? <PredictionSection activityId={activityId} /> : <Card><p>Predykcja jest dostępna dla treningów biegowych.</p></Card>}
      </div>
    </>}
  </section>;
}
