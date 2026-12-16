const apiBaseUrl = import.meta.env.VITE_API_BASE_URL || '/api';
const timeout = Number(import.meta.env.VITE_API_TIMEOUT_MS || '15000');

if (!apiBaseUrl || !/^https?:\/\/|^\//i.test(apiBaseUrl)) {
  throw new Error('VITE_API_BASE_URL musi być adresem HTTP(S) lub ścieżką względną.');
}
if (!Number.isInteger(timeout) || timeout <= 0) {
  throw new Error('VITE_API_TIMEOUT_MS musi być dodatnią liczbą całkowitą.');
}

export const appConfig = {
  apiBaseUrl: apiBaseUrl.replace(/\/$/, ''),
  apiTimeoutMs: timeout,
  productName: 'RaceMind',
  locale: 'pl-PL',
} as const;
