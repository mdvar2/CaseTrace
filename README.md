# CaseTrace

[![CaseTrace CI](https://github.com/mdvar2/CaseTrace/actions/workflows/ci.yml/badge.svg)](https://github.com/mdvar2/CaseTrace/actions/workflows/ci.yml)

CaseTrace is a detective case app inspired by true crime and *The Mentalist*. Users build a
case (suspects, evidence, witness statements and behavioural observations) and link everything
together. The app finds where stories contradict the facts and ranks the suspects, and every
point in a suspect's score traces back to a specific piece of evidence. The app ranks; the user
makes the accusation.

All cases are fictional or training cases. CaseTrace is not for real people or real investigations.

## The hard problem

**Find contradictions in the timeline, and keep the suspect ranking explainable.**

- Every claim about where someone was is a *placement*: a suspect, a location and a time window.
- A *contradiction* is the same suspect at two different locations at overlapping times.
- Each suspect's score is built only from linked evidence and contradictions in their own account,
  with a written reason for every point.

## Proof

| Claim | Proof |
|---|---|
| An alibi contradicted by CCTV is flagged | [`Alibi_contradicted_by_cctv_is_flagged`](api/CaseTrace.Tests/Domain/ContradictionDetectorTests.cs) |
| Touching times (left at 21:00, arrived at 21:00) are not a contradiction | [`Different_places_at_touching_times_is_not_a_contradiction`](api/CaseTrace.Tests/Domain/ContradictionDetectorTests.cs), [`Windows_that_only_touch_do_not_overlap`](api/CaseTrace.Tests/Domain/TimeWindowTests.cs) |
| Different suspects never contradict each other | [`Different_suspects_never_contradict_each_other`](api/CaseTrace.Tests/Domain/ContradictionDetectorTests.cs) |
| Each conflicting pair is reported once | [`Each_conflicting_pair_is_reported_exactly_once`](api/CaseTrace.Tests/Domain/ContradictionDetectorTests.cs) |
| Scores match a case worked out by hand | [`Sample_case_matches_scores_worked_out_by_hand`](api/CaseTrace.Tests/Domain/SuspectScorerTests.cs) (the working is in the test's comments) |
| Every total equals the sum of its reasons | [`Every_total_equals_the_sum_of_its_reasons`](api/CaseTrace.Tests/Domain/SuspectScorerTests.cs) |
| Withdrawn evidence changes only the suspect it was linked to | [`Withdrawing_evidence_changes_only_the_linked_suspect`](api/CaseTrace.Tests/Domain/SuspectScorerTests.cs), [`Withdrawn_placements_are_ignored`](api/CaseTrace.Tests/Domain/ContradictionDetectorTests.cs) |
| Hunches can never outrank hard evidence | [`Observations_are_capped_so_hunches_cannot_outrank_hard_evidence`](api/CaseTrace.Tests/Domain/SuspectScorerTests.cs) |
| A suspect is not penalised when a witness and CCTV disagree | [`Contradiction_without_the_suspects_own_statement_adds_no_points`](api/CaseTrace.Tests/Domain/SuspectScorerTests.cs) |
| Equal scores share a rank | [`Equal_totals_share_a_rank`](api/CaseTrace.Tests/Domain/SuspectScorerTests.cs) |
| Withdrawn evidence also withdraws the placements it produced | [`Withdrawing_evidence_also_withdraws_the_placements_that_came_from_it`](api/CaseTrace.Tests/Domain/CaseAnalyzerTests.cs) |

Run them all with `dotnet test` in `api/`. CI runs them on every push.

## Run it locally

Requirements: .NET SDK 10.0.401 and Docker Desktop.

```bash
cp .env.example .env          # then set your own POSTGRES_PASSWORD
docker compose up -d          # PostgreSQL 17 on 127.0.0.1:5433
cd api
dotnet test
```

## Project layout

| Folder | What lives there |
|---|---|
| `api/CaseTrace.Domain` | The rules: time windows, contradiction detection, scoring. No database or web code. |
| `api/CaseTrace.Infrastructure` | Database access (EF Core and PostgreSQL) |
| `api/CaseTrace.Api` | HTTP controllers and API documentation |
| `api/CaseTrace.Tests` | Tests, including every proof above |
| `web/` | Next.js frontend |
| `docs/decisions/` | [Decision records](docs/decisions/) |
| `docs/ai-log.md` | [AI use log](docs/ai-log.md) |
