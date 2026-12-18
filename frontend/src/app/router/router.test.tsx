import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AppRouter } from './router';

const { http, logout, request } = vi.hoisted(() => {
  const request = vi.fn();
  return { http: { request }, logout: vi.fn(), request };
});

vi.mock('../../features/auth/model/useAuth', () => ({
  useAuth: () => ({
    status: 'authenticated',
    user: { id: 'runner', email: 'runner@example.com' },
    http,
    logout,
  }),
}));

function openProfile() {
  vi.spyOn(window, 'scrollTo').mockImplementation(() => undefined);
  render(
    <MemoryRouter initialEntries={['/profile']}>
      <AppRouter />
    </MemoryRouter>,
  );
}

afterEach(() => {
  cleanup();
  logout.mockReset();
  request.mockReset();
  vi.restoreAllMocks();
});

describe('Garmin connection gate', () => {
  it('keeps the profile behind setup and opens the timeline after a confirmed save', async () => {
    request
      .mockResolvedValueOnce({ isConfigured: false })
      .mockResolvedValueOnce({ isConfigured: true })
      .mockResolvedValueOnce({ isConfigured: true })
      .mockResolvedValueOnce({ items: [], nextCursor: null });

    openProfile();

    await screen.findByRole('heading', { name: 'Połącz Garmin' });
    expect(screen.queryByRole('navigation')).toBeNull();

    const user = userEvent.setup();
    await user.type(screen.getByLabelText('Klucz API Garmin'), 'test-key');
    await user.click(screen.getByRole('button', { name: 'Zapisz klucz' }));

    await screen.findByText('Nie masz jeszcze żadnych treningów biegowych.');
    expect(screen.getByRole('link', { name: 'Treningi' }).getAttribute('aria-current')).toBe('page');
    expect(request).toHaveBeenNthCalledWith(2, '/garmin/connection', {
      method: 'PUT',
      body: JSON.stringify({ apiKey: 'test-key' }),
    });
    expect(request).toHaveBeenNthCalledWith(3, '/garmin/connection', {
      signal: expect.any(AbortSignal),
    });
  });

  it('allows the status check to be retried after a read failure', async () => {
    request.mockRejectedValueOnce(new Error('Offline')).mockResolvedValueOnce({ isConfigured: true });

    openProfile();

    await screen.findByRole('alert');
    expect(screen.queryByRole('heading', { name: 'Połącz Garmin' })).toBeNull();

    await userEvent.click(screen.getByRole('button', { name: 'Sprawdź ponownie' }));

    await screen.findByRole('heading', { name: 'Profil' });
    expect(screen.getByRole('link', { name: 'Profil' }).getAttribute('aria-current')).toBe('page');
  });

  it('opens statistics as a main tab and calls logout from the profile', async () => {
    request.mockImplementation(async (path: string) => {
      if (path === '/garmin/connection') return { isConfigured: true };
      if (path.startsWith('/statistics/weekly?')) return {
        fromUtc: '2026-11-23T00:00:00Z',
        toExclusiveUtc: '2026-12-21T00:00:00Z',
        weeks: [{ weekStartUtc: '2026-12-14T00:00:00Z', activityCount: 1, distanceMeters: 5000,
          totalDurationSeconds: 1800, weightedAveragePaceSecondsPerKilometer: 360, hasIncompleteData: false }],
      };
      if (path === '/predictions/overview?windowDays=90') return { status: 'insufficientData' };
      throw new Error(`Unexpected request: ${path}`);
    });
    openProfile();

    const user = userEvent.setup();
    const stats = await screen.findByRole('link', { name: 'Statystyki' });
    expect(screen.getByRole('link', { name: 'Treningi' })).toBeVisible();
    await user.click(stats);
    await screen.findByRole('heading', { name: 'Dystans w tygodniach' });
    await screen.findByText('Za mało danych z biegów, aby wyliczyć predykcję.');
    expect(screen.getByRole('link', { name: 'Statystyki' })).toHaveAttribute('aria-current', 'page');
    expect(screen.queryByRole('button', { name: 'Wyloguj' })).toBeNull();

    await user.click(screen.getByRole('link', { name: 'Profil' }));
    await user.click(screen.getByRole('button', { name: 'Wyloguj' }));
    expect(logout).toHaveBeenCalledOnce();
  });
});
