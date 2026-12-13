# 0002: Locations come from a per-case list, not free text

**Date:** 2026-12-13

## Decision
Each case has a list of locations. A placement points to a location by its id,
never by typed text.

## Options weighed
1. **Free text**: quick to enter, but "Tavern", "the tavern" and "Thabo's Tavern" would be
   three different places, creating false contradictions.
2. **Free text with fuzzy matching**: guesses which names mean the same place. Hard to
   explain and test, and a wrong guess hides a real contradiction.
3. **A per-case list of locations**: the user creates "Thabo's Tavern" once and picks it after that.

## Chosen
Option 3. Two placements are at the same place only if they point to the same location id.
This is exact, easy to test and easy to explain in the app ("these two places differ").

## Cost
- One extra step: the user must create a location before using it.
- Nearby places (a tavern and the street outside it) count as different places.
  The user decides how detailed the list is.
