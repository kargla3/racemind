const icons = {
  run: <><circle cx="16" cy="4" r="2" /><path d="m3 13 3-3 4-1 4 3h5m-6-2-3 5 4 2v4m-4-6-3 4H3" /></>,
  chart: <><path d="M3 3v18h18M8 16v-3m5 3V8m5 8V5" /></>,
  user: <><circle cx="12" cy="8" r="3" /><path d="M5 21v-2a7 7 0 0 1 14 0v2" /></>,
  chevron: <path d="m9 18 6-6-6-6" />,
  back: <path d="m12 19-7-7 7-7M5 12h14" />,
  heart: <path d="M20.8 4.8a5.5 5.5 0 0 0-7.8 0L12 5.9l-1.1-1.1a5.5 5.5 0 0 0-7.8 7.8L12 21l8.8-8.4a5.5 5.5 0 0 0 0-7.8Z" />,
  logout: <><path d="M10 17v3H4V4h6v3m5 1 4 4-4 4m-6-4h10" /></>,
  check: <><circle cx="12" cy="12" r="9" /><path d="m8 12 3 3 5-6" /></>,
  info: <><circle cx="12" cy="12" r="9" /><path d="M12 11v5m0-8h.01" /></>,
  alert: <><circle cx="12" cy="12" r="9" /><path d="M12 8v5m0 3h.01" /></>,
  up: <path d="m6 15 6-6 6 6" />,
  down: <path d="m6 9 6 6 6-6" />,
} as const;

export function Icon({ name, className }: { name: keyof typeof icons; className?: string }) {
  return (
    <svg
      className={className}
      width="20"
      height="20"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.75"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      {icons[name]}
    </svg>
  );
}
