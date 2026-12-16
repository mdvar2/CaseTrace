// Every date a person sees is South African time (SAST, UTC+02:00, no daylight saving).

const dateTime = new Intl.DateTimeFormat("en-ZA", {
  timeZone: "Africa/Johannesburg",
  day: "2-digit",
  month: "short",
  year: "numeric",
  hour: "2-digit",
  minute: "2-digit",
  hourCycle: "h23",
});

const timeOnly = new Intl.DateTimeFormat("en-ZA", {
  timeZone: "Africa/Johannesburg",
  hour: "2-digit",
  minute: "2-digit",
  hourCycle: "h23",
});

export function formatSast(iso: string): string {
  return dateTime.format(new Date(iso));
}

export function formatSastTime(iso: string): string {
  return timeOnly.format(new Date(iso));
}

/** A datetime-local value typed in SAST ("2026-12-05T20:00") as an ISO string with +02:00. */
export function sastInputToIso(value: string): string {
  return `${value}:00+02:00`;
}
