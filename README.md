# CaseTrace

[![CaseTrace CI](https://github.com/mdvar2/CaseTrace/actions/workflows/ci.yml/badge.svg)](https://github.com/mdvar2/CaseTrace/actions/workflows/ci.yml)

**Live:** [case-trace-six.vercel.app](https://case-trace-six.vercel.app) · API: [casetrace-api-3jd7.onrender.com/health](https://casetrace-api-3jd7.onrender.com/health) (case endpoints need sign-in)

> The API runs on Render's free tier and sleeps after 15 minutes without traffic. The first request after that takes about a minute while it wakes up.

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
| The committed API contract matches the running API | [`Committed_openapi_matches_the_running_api`](api/CaseTrace.Tests/Api/OpenApiContractTests.cs) |
| Dates are shown in South African time, in both UTC and Johannesburg | [`time.test.ts`](web/src/lib/time.test.ts) (CI runs it with `TZ=UTC` and `TZ=Africa/Johannesburg`) |
| A case is private to its members: another user gets 404 on every endpoint, never 403 | [`Another_users_case_is_404_on_every_endpoint`](api/CaseTrace.Tests/Api/CaseAccessTests.cs) (real API and PostgreSQL via Testcontainers) |
| Requests without a sign-in get 401 | [`Requests_without_a_token_get_401`](api/CaseTrace.Tests/Api/CaseAccessTests.cs) |
| Sign-in does not reveal which emails have accounts | [`Wrong_password_and_unknown_email_get_the_same_answer`](api/CaseTrace.Tests/Api/CaseAccessTests.cs) |

The access tests start a throwaway PostgreSQL, so Docker must be running. Run the API tests with `dotnet test` in `api/`, and the web tests with `npm test` in `web/`. CI runs them all on every push.

## Run it locally

Requirements: .NET SDK 10.0.401, Node 24 and Docker Desktop.

```bash
cp .env.example .env          # then set your own POSTGRES_PASSWORD
docker compose up -d          # PostgreSQL 17 on 127.0.0.1:5433

cd api
dotnet user-secrets set "ConnectionStrings:CaseTraceDb" "Host=localhost;Port=5433;Database=casetrace;Username=casetrace;Password=<your password>" --project CaseTrace.Api
dotnet user-secrets set "Jwt:SigningKey" "<any random string of 32+ characters>" --project CaseTrace.Api
dotnet tool restore
dotnet ef database update --project CaseTrace.Infrastructure --startup-project CaseTrace.Api
dotnet run --project CaseTrace.Api    # API on http://localhost:5196 (Scalar at /scalar)

cd ../web                             # in a second terminal
npm ci
npm run dev                           # website on http://localhost:3000
```

## Project layout

| Folder | What lives there |
|---|---|
| `api/CaseTrace.Domain` | The rules: time windows, contradiction detection, scoring. No database or web code. |
| `api/CaseTrace.Infrastructure` | Database access (EF Core and PostgreSQL) |
| `api/CaseTrace.Api` | HTTP controllers and API documentation |
| `api/CaseTrace.Tests` | Tests, including every proof above |
| `openapi/v1.json` | The API contract. The web client's types are generated from it. |
| `web/` | Next.js frontend |
| `docs/decisions/` | [Decision records](docs/decisions/) |
| `docs/ai-log.md` | [AI use log](docs/ai-log.md) |

## Sign-in and privacy

- Users register and sign in with an email and password. Passwords are stored only as salted hashes (ASP.NET Core `PasswordHasher`).
- The API issues a signed token (JWT, 8 hours) that carries only the user id. The website keeps it in an **httpOnly, SameSite=Lax, Secure** cookie, so browser JavaScript can never read it, and `src/proxy.ts` adds it to API calls on the server.
- Roles belong to the case: whoever opens a case is its **Lead**. Every endpoint with a `{caseId}` runs one membership check (`CaseMemberFilter`); non-members get **404, never 403**, so a case's existence is not revealed.
- Not yet built: an audit log of who changed what (see [decision 0006](docs/decisions/0006-access-control-and-audit.md)).

## Deployment

| Part | Host | Notes |
|---|---|---|
| Next.js web | Vercel (Hobby) | Root directory `web`. `API_BASE_URL` points at the API; `src/proxy.ts` forwards `/api/v1/*` to it with the sign-in token from the httpOnly cookie, so the browser never needs CORS and never sees the token. |
| ASP.NET Core API | Render (Free, Docker, Frankfurt) | Built from the root `Dockerfile`. `ConnectionStrings__CaseTraceDb`, `Jwt__SigningKey` and `PORT=8080` are set in Render, never in Git. Health check: `/health`. |
| PostgreSQL | Neon (Free, Frankfurt) | Migrations applied from a laptop with `dotnet ef database update --connection "..."`. |

Every push to `main` redeploys the web app and the API.