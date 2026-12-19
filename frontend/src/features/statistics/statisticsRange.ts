export const statisticsWeekOptions = [4, 8, 12, 26, 52] as const;

export type StatisticsRange = {
  from: Date;
  toExclusive: Date;
};

export function getWeekStartUtc(value: Date) {
  const date = new Date(value);
  const daysFromMonday = (date.getUTCDay() + 6) % 7;
  date.setUTCDate(date.getUTCDate() - daysFromMonday);
  date.setUTCHours(0, 0, 0, 0);
  return date;
}

export function getStatisticsRange(weeks: number, now = new Date()): StatisticsRange {
  if (!statisticsWeekOptions.includes(weeks as (typeof statisticsWeekOptions)[number])) {
    throw new RangeError('Statistics range must be one of the supported week counts.');
  }

  const toExclusive = getWeekStartUtc(now);
  toExclusive.setUTCDate(toExclusive.getUTCDate() + 7);
  const from = new Date(toExclusive);
  from.setUTCDate(from.getUTCDate() - weeks * 7);
  return { from, toExclusive };
}
