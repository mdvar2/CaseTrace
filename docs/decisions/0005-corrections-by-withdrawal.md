# 0005: Mistakes are corrected by withdrawal, not by editing

**Date:** 2026-12-17

## Decision
Evidence and placements cannot be edited or deleted. A wrong one is withdrawn and a
correct one is added. Withdrawn items stay visible (crossed out), and every rule ignores
them. A whole case can be deleted, for duplicates and test cases.

Locations and suspects can be renamed. They are names on a list, not claims, and
placements point to them by id, so a rename cannot create or hide a contradiction.
The screen uses the same withdrawal rule as the analysis: a placement whose evidence was
withdrawn is shown crossed out, and withdrawn evidence cannot be picked as a source.

## Options weighed
1. **Edit in place**: quick to fix a typo, but the case history silently changes. Nobody
   can see that a claim was ever different.
2. **Delete items**: same problem, and links and placements that pointed at them are lost.
3. **Withdraw and re-add**: like a real case file's chain of custody. What was claimed,
   and what was corrected, both stay on record.

## Chosen
Option 3 for evidence and placements; plain delete for whole cases. The domain already
treated withdrawn items as ignored (tests: Withdrawn_placements_are_ignored,
Withdrawing_evidence_also_withdraws_the_placements_that_came_from_it), so this change only
touched one controller, one component file and one page.

## Cost
- A typo in a label needs a withdraw and a re-add instead of a quick edit.
- Found in manual testing: two evidence items with the same label let a placement be linked to the withdrawn one by mistake. Hiding withdrawn evidence as a source fixed it.
- Re-adding exactly the same placement after withdrawing it is refused (409), because the
  unique rule still counts the withdrawn one.
