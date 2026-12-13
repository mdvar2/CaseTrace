# 0003: Explainable, weighted scoring instead of a guess

**Date:** 2026-12-13

## Decision
Each suspect gets a whole-number score. Every point has a written reason that names
its source, and the total is always the sum of those reasons. All weights live in one
file: `CaseTrace.Domain/Scoring/ScoringRules.cs`.

| Source | Points |
|---|---|
| Forensic, CCTV | +/-4 |
| Digital, physical | +/-3 |
| Witness statement | +/-2 |
| Behavioural observation | +/-1, all observations together capped at +/-3 |
| Suspect's own account contradicted by hard evidence | +5 |
| Suspect's own account contradicted by a statement | +2 |
| Contradiction the suspect did not take part in | 0 |

## Options weighed
1. **AI or machine learning picks the culprit**: impressive, but it cannot explain itself,
   and a wrong answer cannot be defended or corrected.
2. **Probability (0-100%)**: sounds precise, but the numbers would be invented.
   It suggests a certainty the evidence does not give.
3. **Weighted points with a reason per point**: simple, testable, and every number can be
   traced back to a piece of evidence.

## Chosen
Option 3. The app ranks suspects. It never names a culprit. The user makes the accusation.

- **Observations are capped** because body language is subjective. Five hunches (5 points,
  capped to 3) can never outrank one fingerprint (4 points).
- **Only the suspect's own account counts against them.** If a witness and CCTV disagree
  about where someone was, the witness may simply be wrong.
- **Equal totals share a rank**, so the app never quietly breaks a tie.

## Cost
- The weights are a judgement call, not science. Changing one is a one-line change in
  `ScoringRules.cs`, and the hand-worked test will show exactly what moved.
- CCTV that both implicates a suspect and breaks their alibi scores twice (+4 and +5).
  This is deliberate: being near the scene and lying about it are two separate facts.
