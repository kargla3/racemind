import { act, cleanup, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, expect, it, vi } from 'vitest';
import { TimelinePage } from './TimelinePage';

const { http, request } = vi.hoisted(() => {
  const request = vi.fn();
  return { http: { request }, request };
});

vi.mock('../../auth/model/useAuth', () => ({ useAuth: () => ({ http }) }));

function run(activityKey: string, name: string) {
  return {
    activityKey,
    activity: {
      name,
      startedAtUtc: null,
      elapsedDurationSeconds: 1805,
      distanceMeters: 5000,
      averageHeartRateBpm: 142,
    },
  };
}

afterEach(() => {
  cleanup();
  request.mockReset();
  vi.unstubAllGlobals();
});

it('loads older runs at the end of the list and keeps earlier cards when a page fails', async () => {
  const observed: Array<() => void> = [];
  vi.stubGlobal('IntersectionObserver', class {
    constructor(callback: (entries: Array<{ isIntersecting: boolean }>) => void) {
      observed.push(() => callback([{ isIntersecting: true }]));
    }
    observe() {}
    disconnect() {}
  });

  request
    .mockResolvedValueOnce({ items: [run('new', 'Poranny bieg')], nextCursor: 'older+cursor' })
    .mockRejectedValueOnce(new Error('Offline'))
    .mockResolvedValueOnce({ items: [run('old', 'Wieczorny bieg')], nextCursor: null });

  render(<MemoryRouter><TimelinePage /></MemoryRouter>);

  await screen.findByRole('heading', { name: 'Poranny bieg' });
  expect(screen.getByText('30:05')).toBeVisible();
  expect(screen.getByText('Dystans').nextElementSibling).toHaveTextContent('5 km');
  expect(screen.getByText('Śr. tętno').nextElementSibling).toHaveTextContent('142 bpm');
  expect(request.mock.calls[0][0]).toBe('/activities?limit=20&runningOnly=true');

  await waitFor(() => expect(observed).toHaveLength(1));
  act(() => {
    observed[0]();
    observed[0]();
  });

  await screen.findByRole('alert');
  expect(screen.getByRole('heading', { name: 'Poranny bieg' })).toBeVisible();
  expect(request.mock.calls[1][0]).toBe('/activities?limit=20&runningOnly=true&cursor=older%2Bcursor');
  expect(request).toHaveBeenCalledTimes(2);

  await userEvent.click(screen.getByRole('button', { name: 'Spróbuj ponownie' }));

  await screen.findByRole('heading', { name: 'Wieczorny bieg' });
  expect(screen.getAllByRole('listitem')).toHaveLength(2);
  expect(request.mock.calls[2][0]).toBe(request.mock.calls[1][0]);
  expect(observed).toHaveLength(1);
});
