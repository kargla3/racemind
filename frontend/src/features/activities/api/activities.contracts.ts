export type ActivityListItem = {
  activityKey: string;
  activity: {
    name: string | null;
    startedAtUtc: string | null;
    distanceMeters: number | null;
    elapsedDurationSeconds: number | null;
    averageHeartRateBpm: number | null;
  };
};

export type ActivityPage = {
  items: ActivityListItem[];
  nextCursor: string | null;
};
