import { useLayoutEffect, useRef, useState } from 'react';
import { Outlet, useMatch } from 'react-router-dom';
import { TimelinePage } from './TimelinePage';

export function TrainingLayout() {
  const showTimeline = Boolean(useMatch('/timeline'));
  const [visitedTimeline, setVisitedTimeline] = useState(showTimeline);
  const scrollPosition = useRef(0);

  useLayoutEffect(() => {
    if (showTimeline) {
      setVisitedTimeline(true);
      window.scrollTo(0, scrollPosition.current);
      function rememberPosition() {
        scrollPosition.current = window.scrollY;
      }
      window.addEventListener('scroll', rememberPosition, { passive: true });
      return () => window.removeEventListener('scroll', rememberPosition);
    }

    window.scrollTo(0, 0);
  }, [showTimeline]);

  return (
    <>
      {visitedTimeline && <div hidden={!showTimeline}><TimelinePage /></div>}
      <Outlet />
    </>
  );
}
