import { describe, expect, it } from 'vitest';
import { getStatisticsRange, getWeekStartUtc } from './statisticsRange';

describe('statistics range', () => {
  it('starts on Monday and includes the current UTC week', () => {
    const range = getStatisticsRange(4, new Date('2026-01-01T12:00:00Z'));

    expect(range.from.toISOString()).toBe('2025-12-08T00:00:00.000Z');
    expect(range.toExclusive.toISOString()).toBe('2026-01-05T00:00:00.000Z');
  });

  it('handles the year boundary using UTC dates', () => {
    const weekStart = getWeekStartUtc(new Date('2025-12-31T23:00:00Z'));

    expect(weekStart.toISOString()).toBe('2025-12-29T00:00:00.000Z');
  });

  it('rejects unsupported ranges', () => {
    expect(() => getStatisticsRange(6)).toThrow(RangeError);
  });
});
