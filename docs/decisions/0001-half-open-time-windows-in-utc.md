# 0001: Half-open time windows, stored in UTC

**Date:** 2026-12-13

## Decision
Every placement ("suspect X was at location Y") has a time window [start, end).
The start is included, the end is not. Times are stored in UTC and shown in South African time.

## Options weighed
1. **Closed windows [start, end]**: 20:00-21:00 and 21:00-22:00 would overlap at exactly 21:00.
2. **Half-open windows [start, end)**: those two windows only touch, so they do not overlap.
3. **Single points in time** (no windows): simpler, but a witness rarely knows an exact minute.

## Chosen
Option 2. Leaving the tavern at 21:00 and arriving at the garage at 21:00 is not a lie,
so it must not be flagged as a contradiction. Storing UTC means comparisons never depend
on the server's time zone. CI runs in UTC and users are in Johannesburg.

## Cost
- Users must enter an end time, even when they only know "around 21:00".
- Display code must always convert to South African time. A missed conversion shows times two hours off.
- Travel time is not modelled: being in two places 2 minutes apart is not flagged, even if they are 30 km apart.
