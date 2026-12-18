import { cleanup, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { StrictMode } from 'react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuthProvider, useAuth } from './AuthProvider';
import { sessionManager } from './sessionManager';

function SessionStatus() {
  const { status, user, http } = useAuth();
  return (
    <>
      <p>{user?.email ?? status}</p>
      <button
        type="button"
        onClick={() => {
          void Promise.all([http.request('/activities'), http.request('/activities')]);
        }}
      >
        Pobierz treningi
      </button>
    </>
  );
}

function tokenResponse(accessToken: string) {
  return Response.json({ accessToken, userId: 'runner', expiresIn: 900, tokenType: 'Bearer' });
}

afterEach(() => {
  cleanup();
  sessionManager.clear();
  vi.unstubAllGlobals();
});

describe('browser session', () => {
  it('restores a session with a single refresh in StrictMode and loads the account', async () => {
    const fetch = vi.fn()
      .mockResolvedValueOnce(tokenResponse('restored'))
      .mockResolvedValueOnce(Response.json({ id: 'runner', email: 'runner@example.com' }));
    vi.stubGlobal('fetch', fetch);

    render(<StrictMode><AuthProvider><SessionStatus /></AuthProvider></StrictMode>);

    await screen.findByText('runner@example.com');
    expect(fetch).toHaveBeenCalledTimes(2);
    expect(fetch).toHaveBeenNthCalledWith(1, '/api/auth/refresh', expect.objectContaining({
      method: 'POST',
      credentials: 'same-origin',
    }));
    expect(fetch.mock.calls[0][1].headers.get('X-RaceMind-Session')).toBe('browser');
    expect(fetch.mock.calls[1][1].headers.get('Authorization')).toBe('Bearer restored');
  });

  it('refreshes once when parallel requests get 401 and retries with the new token', async () => {
    const fetch = vi.fn()
      .mockResolvedValueOnce(tokenResponse('first'))
      .mockResolvedValueOnce(Response.json({ id: 'runner', email: 'runner@example.com' }))
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(tokenResponse('new'))
      .mockResolvedValueOnce(Response.json({ items: [] }))
      .mockResolvedValueOnce(Response.json({ items: [] }));
    vi.stubGlobal('fetch', fetch);

    render(<AuthProvider><SessionStatus /></AuthProvider>);
    await userEvent.click(await screen.findByRole('button', { name: 'Pobierz treningi' }));

    await waitFor(() => expect(fetch).toHaveBeenCalledTimes(7));
    const refreshCalls = fetch.mock.calls.filter(([url]) => url.endsWith('/auth/refresh'));
    expect(refreshCalls).toHaveLength(2);
    expect(fetch.mock.calls.slice(-2).map(([, init]) => init.headers.get('Authorization')))
      .toEqual(['Bearer new', 'Bearer new']);
  });

  it('offers to retry session restoration after a temporary failure', async () => {
    const fetch = vi.fn()
      .mockRejectedValueOnce(new TypeError('Offline'))
      .mockResolvedValueOnce(new Response(null, { status: 401 }));
    vi.stubGlobal('fetch', fetch);

    render(<AuthProvider><SessionStatus /></AuthProvider>);
    await userEvent.click(await screen.findByRole('button', { name: 'Spróbuj ponownie' }));

    await screen.findByText('anonymous');
    expect(fetch).toHaveBeenCalledTimes(2);
  });
});
