import { describe, expect, it } from "vitest";
import { formatSastTime, sastInputToIso } from "./time";

describe("South African time", () => {
  it("shows a UTC time from the API in SAST", () => {
    expect(formatSastTime("2026-12-05T18:00:00+00:00")).toBe("20:00");
  });

  it("sends what the user typed as SAST", () => {
    expect(sastInputToIso("2026-12-05T20:00")).toBe("2026-12-05T20:00:00+02:00");
  });
});
