import { appConfig } from '../../config/app.config';

const decimal = new Intl.NumberFormat(appConfig.locale, { maximumFractionDigits: 2 });
const integer = new Intl.NumberFormat(appConfig.locale, { maximumFractionDigits: 0 });
const localDateTime = new Intl.DateTimeFormat(appConfig.locale, { dateStyle: 'medium', timeStyle: 'short' });
const shortDate = new Intl.DateTimeFormat(appConfig.locale, { day: 'numeric', month: 'short', timeZone: 'UTC' });

export function formatDistance(meters: number | null | undefined) {
  return meters == null ? null : decimal.format(meters / 1000);
}

export function formatInteger(value: number | null | undefined) {
  return value == null ? null : integer.format(value);
}

export function formatNumber(value: number | null | undefined) {
  return value == null || !Number.isFinite(value) ? null : decimal.format(value);
}

export function formatDuration(seconds: number | null | undefined) {
  if (seconds == null) return null;
  const total = Math.round(seconds);
  const hours = Math.floor(total / 3600);
  const minutes = Math.floor((total % 3600) / 60);
  const remainder = String(total % 60).padStart(2, '0');

  return hours > 0
    ? `${hours}:${String(minutes).padStart(2, '0')}:${remainder}`
    : `${minutes}:${remainder}`;
}

export function formatLocalDateTime(value: string) {
  return localDateTime.format(new Date(value));
}

export function formatShortUtcDate(value: string | Date) {
  return shortDate.format(new Date(value));
}
