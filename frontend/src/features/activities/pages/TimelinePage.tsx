import { useEffect, useRef } from 'react';
import { appConfig } from '../../../config/app.config';
import { Button, Card, RequestState } from '../../../shared/ui';
import type { ActivityListItem } from '../api/activities.contracts';
import { ActivityCard } from '../components/ActivityCard';
import { WeeklyTrainingSummary } from '../components/WeeklyTrainingSummary';
import { useRunTimeline } from '../model/useRunTimeline';
import styles from './TimelinePage.module.css';

const monthFormat = new Intl.DateTimeFormat(appConfig.locale, { month: 'long', year: 'numeric' });

function groupRuns(items: ActivityListItem[]) {
  const groups: { month: string | null; items: ActivityListItem[] }[] = [];
  for (const item of items) {
    const date = item.activity.startedAtUtc ? new Date(item.activity.startedAtUtc) : null;
    const month = date && !Number.isNaN(date.getTime()) ? monthFormat.format(date) : null;
    const last = groups.at(-1);
    if (last?.month === month) last.items.push(item);
    else groups.push({ month, items: [item] });
  }
  return groups;
}

export function TimelinePage() {
  const { timeline, loadPage } = useRunTimeline();
  const { failedCursor, items, nextCursor, status } = timeline;
  const sentinel = useRef<HTMLDivElement>(null);
  const canObserve = typeof IntersectionObserver !== 'undefined';

  useEffect(() => {
    if (!canObserve || status !== 'ready' || !nextCursor || !sentinel.current) return;

    let active = true;
    const observer = new IntersectionObserver(
      (entries) => {
        if (active && entries.some((entry) => entry.isIntersecting)) {
          active = false;
          observer.disconnect();
          void loadPage(nextCursor);
        }
      },
      { rootMargin: '0px 0px 160px' },
    );
    observer.observe(sentinel.current);
    return () => {
      active = false;
      observer.disconnect();
    };
  }, [canObserve, loadPage, nextCursor, status]);

  return (
    <section>
      <h1 className="page-title">Treningi</h1>
      <WeeklyTrainingSummary />
      {items.length > 0 && (
        <div className={styles.groups}>
          {groupRuns(items).map((group) => (
            <section key={group.items[0].activityKey} aria-label={group.month ?? 'Treningi'}>
              {group.month && <h2 className={styles.groupTitle}>{group.month}</h2>}
              <ul className={styles.list} role="list">
                {group.items.map((item) => (
                  <li key={item.activityKey}><ActivityCard item={item} /></li>
                ))}
              </ul>
            </section>
          ))}
        </div>
      )}
      <div className={styles.feedback}>
        {status === 'loading' && (
          <RequestState message={items.length ? 'Wczytywanie starszych treningów…' : 'Wczytywanie treningów…'} />
        )}
        {status === 'ready' && !items.length && !nextCursor && (
          <Card><p>Nie masz jeszcze żadnych treningów biegowych.</p></Card>
        )}
        {status === 'error' && (
          <RequestState
            message={failedCursor ? 'Nie udało się wczytać starszych treningów.' : 'Nie udało się wczytać treningów.'}
            retry={() => void loadPage(failedCursor)}
          />
        )}
        {!canObserve && status === 'ready' && nextCursor && (
          <Button variant="secondary" onClick={() => void loadPage(nextCursor)}>
            Załaduj starsze treningi
          </Button>
        )}
      </div>
      {nextCursor && <div ref={sentinel} className={styles.sentinel} aria-hidden="true" />}
    </section>
  );
}
