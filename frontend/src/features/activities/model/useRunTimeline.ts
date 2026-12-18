import { useCallback, useEffect, useRef, useState } from 'react';
import { useAuth } from '../../auth/model/useAuth';
import { listRuns } from '../api/activities.api';
import type { ActivityPage } from '../api/activities.contracts';

type Timeline = ActivityPage & {
  status: 'loading' | 'ready' | 'error';
  failedCursor: string | null;
};

const initialTimeline: Timeline = {
  items: [],
  nextCursor: null,
  status: 'loading',
  failedCursor: null,
};

export function useRunTimeline() {
  const { http } = useAuth();
  const [timeline, setTimeline] = useState(initialTimeline);
  const pending = useRef<AbortController | null>(null);

  const loadPage = useCallback(async (cursor: string | null) => {
    if (pending.current) return;
    const controller = new AbortController();
    pending.current = controller;
    setTimeline((current) => ({ ...current, status: 'loading', failedCursor: null }));

    try {
      const page = await listRuns(http, cursor, controller.signal);
      if (controller.signal.aborted) return;

      setTimeline((current) => {
        const previous = cursor ? current.items : [];
        const byKey = new Map(previous.map((item) => [item.activityKey, item]));
        for (const item of page.items) {
          byKey.set(item.activityKey, item);
        }
        return {
          items: [...byKey.values()],
          nextCursor: page.nextCursor === cursor ? null : page.nextCursor,
          status: 'ready',
          failedCursor: null,
        };
      });
    } catch {
      if (!controller.signal.aborted) {
        setTimeline((current) => ({ ...current, status: 'error', failedCursor: cursor }));
      }
    } finally {
      if (pending.current === controller) pending.current = null;
    }
  }, [http]);

  useEffect(() => {
    void loadPage(null);
    return () => {
      pending.current?.abort();
      pending.current = null;
    };
  }, [loadPage]);

  return { timeline, loadPage };
}
