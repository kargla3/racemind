import { Card, Metric, RequestState } from '../../shared/ui';
import { useApiRead } from '../../shared/api/useApiRead';
import { formatDistance, formatDuration, formatLocalDateTime } from '../../shared/lib/format';
import { useAuth } from '../auth/model/useAuth';
import styles from './PredictionSection.module.css';

type Target = {
  targetDistanceMeters: number;
  predictedDurationSeconds: number | null;
  predictedPaceSecondsPerKilometer: number | null;
  referenceCount: number;
  warnings: { code: string }[];
};

type Prediction = {
  status: string;
  asOfUtc: string;
  windowDays: number | null;
  referencesUsedCount: number;
  results: Target[];
};

export function PredictionSection({ activityId }: { activityId?: string }) {
  const { http } = useAuth();
  const path = activityId
    ? `/predictions/activities/${encodeURIComponent(activityId)}`
    : '/predictions/overview?windowDays=90';
  const { result, retry } = useApiRead<Prediction>(http, path);
  const title = activityId ? 'Predykcja z tego treningu' : 'Obecne możliwości';

  return (
    <Card variant={activityId ? 'default' : 'feature'}>
      <section>
        <h2 className="section-title">{title}</h2>
        {result.status === 'loading' && <RequestState message="Wczytywanie predykcji…" />}
        {result.status === 'error' && (
          result.code === 422 || result.code === 404
            ? <p className={styles.secondary}>
              {result.detail || 'Dane nie pozwalają wyliczyć predykcji.'}
            </p>
            : <RequestState
              message={result.detail || 'Nie udało się wczytać predykcji.'}
              retry={retry}
            />
        )}
        {result.status === 'ready' && (
          result.data.status === 'insufficientData' ? (
            <p className={styles.secondary}>Za mało danych z biegów, aby wyliczyć predykcję.</p>
          ) : (
            <>
              {!activityId && (
                <p className={styles.secondary}>
                  Ocena: {formatLocalDateTime(result.data.asOfUtc)}
                  {result.data.windowDays != null && ` · Okno: ${result.data.windowDays} dni`}
                </p>
              )}
              <dl className={styles.results}>
                {result.data.results.map((target) => {
                  const time = formatDuration(target.predictedDurationSeconds);
                  const pace = formatDuration(target.predictedPaceSecondsPerKilometer);
                  return (
                    <Metric
                      key={target.targetDistanceMeters}
                      label={`${formatDistance(target.targetDistanceMeters)} km`}
                      value={time}
                      detail={pace ? `${pace} min/km` : undefined}
                      prominent
                    />
                  );
                })}
              </dl>
              <p className={styles.secondary}>
                {activityId
                  ? 'Wynik odpowiada wysiłkowi z tego biegu. Spokojny trening zwykle daje niższą ocenę możliwości na zawodach.'
                  : 'Szacowane czasy na podstawie zarejestrowanych biegów.'}
              </p>
              {!activityId && (
                <details>
                  <summary>Źródła oceny</summary>
                  <p className={styles.secondary}>
                    Liczba wykorzystanych treningów: {result.data.referencesUsedCount}.
                    {result.data.results.some((target) => target.warnings.length > 0) &&
                      ' Dla części dystansów dane referencyjne są ograniczone.'}
                  </p>
                </details>
              )}
            </>
          )
        )}
      </section>
    </Card>
  );
}
