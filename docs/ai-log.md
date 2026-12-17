# AI use log

## What I used AI for
- Planning the week and breaking the brief into daily steps.
- Setting up the repo, pinned versions, lockfiles, Docker Compose and CI, copying versions and
  patterns from my module project (RondiTrack) instead of accepting defaults.
- Talking through the design of the hard problem (half-open time windows, placements,
  explainable scoring) and drafting the tests first, then the code.
- Debugging build, CI and deployment errors (Neon, Render, Vercel).
- Copilot agent mode, with a written spec, for the withdrawn-evidence fix and the rename feature.
- Claude in VS Code, with a written spec limited to named files and "visual change only", for the sign-in page and signed-in page restyle. I reviewed it in the browser and ran lint, typecheck, tests and build before committing.
- A generated PowerShell script for sign-in and case membership, which I ran, built and tested myself.

## What I kept
- The layered API (Domain, Infrastructure, Api, Tests), with the rules in Domain and no database code there.
- Half-open time windows in UTC (decision 0001) and locations picked from a list (decision 0002).
- Weighted scoring with a reason for every point, and observations capped (decision 0003).
- Withdraw instead of edit for claims; rename only for names (decision 0005).
- One membership filter for every case endpoint, with 404 for non-members (decision 0006).

## How I checked AI output
- Every change went through the same checks before commit: dotnet test, npm run lint,
  npm test and npm run build, and CI on every push.
- I read every diff before committing, including the Copilot agent's changes.
- I tested by hand in Scalar and on the live site. That is how I found most of the bugs below.

## Suggestions I rejected or corrected
1. **What it suggested:** Accept "no login, fictional data only" and leave access control as a
   stretch goal or a known gap.
   **Why it was wrong:** The programme is about building apps a real client could use. RondiTrack
   used fake data and still enforced membership. An investigation tool with open access would
   breach POPIA section 19 the moment it held real people's information.
   **What I did instead:** Built sign-in, per-case membership and 404 for non-members, with a test
   that tries every endpoint as a second user (decision 0006).

2. **What it suggested:** Pin the vulnerable transitive package Microsoft.Bcl.Cryptography to
   10.0.11, the latest version it found.
   **Why it was wrong:** 10.0.11 was still inside the advisory's affected range (up to 10.0.15).
   The build stayed red because TreatWarningsAsErrors turns NuGet's security warning into an error.
   **What I did instead:** Read the advisory (GHSA-jhxf-6qff-p2jg) and pinned the patched 10.0.16.

3. **What it suggested:** Keep `reactCompiler: true`, copied from my module setup, for the whole app.
   **Why it was wrong:** React Hook Form keeps its state outside React. In manual testing the
   placement form showed "Choose a suspect" while a suspect was selected.
   **What I did instead:** Opted only the form files out with "use no memo", so the rest of the app
   keeps the compiler.

4. **What it suggested:** Configure text enums only on the controllers' JSON options.
   **Why it was wrong:** The OpenAPI generator reads a different set of options, so the contract
   said enums were numbers. The generated TypeScript client refused to compile.
   **What I did instead:** Set the same option in ConfigureHttpJsonOptions and regenerated the contract.

5. **What it suggested:** A placement form that listed every piece of evidence as a possible source.
   **Why it was wrong:** Two evidence items had the same label, one withdrawn. I linked a placement
   to the withdrawn one by mistake, and the contradiction silently disappeared.
   **What I did instead:** Withdrawn evidence is no longer offered as a source, and the timeline
   crosses out placements whose evidence was withdrawn, the same rule the analysis uses.

6. **What it suggested:** Accept every placement that is posted.
   **Why it was wrong:** In Scalar I sent the same CCTV placement twice and Thabo scored 14 instead of 9.
   **What I did instead:** Refused duplicates with 409 in the API and a unique index in the database.

7. **What it suggested:** Stay on Next.js 16.4.1, the module version, because the brief says not to upgrade.
   **Why I questioned it:** npm audit reported seven advisories. I checked my RondiTrack history and
   found the taught practice: versions pinned exactly, npm audit at 0, and the smallest patched
   version when an advisory requires it (RondiTrack moved Vitest from 4.1.11 to 4.1.12).
   **What I did instead:** Moved to 16.4.5, not the 16.5.2 that `npm audit fix --force` wanted (decision 0004).

8. **Smaller corrections:** it searched for `*.yml` when my module used `compose.yaml`; its first
   Compose file used port 5432, which was taken on my laptop, so I made the port configurable
   and used 5433.

9. **What it suggested:** A full-width visual timeline on the case page, one bar per placement.
   **Why I rejected it:** In my dark-mode browser it showed a white strip and a scrollbar, and I
   preferred the existing layout. It also added a second view of data the page already showed.
   **What I did instead:** Reverted it before committing and restyled the existing panels
   instead: stat tiles, score bars and colour badges for evidence types.

10. **What it suggested:** A sign-in page preview using Thabo, the Tavern and the Garage.
    **Why it was wrong:** The preview is static and fictional, but those are the names in my
    real demo case, so a signed-out visitor could think case data was leaking.
    **What I did instead:** Changed the preview to Suspect A, Suspect B, Bar and Depot.

## Mistakes I made and fixed- I pasted a Neon connection string with its password into an AI chat. I treated it as leaked
  and reset the password straight away.
- Neon created Postgres 18 while my local database is 17. Migrations were checked on both.
- Changing the health check path in Render redeployed my old commit, which had no /health endpoint, so the deploy timed out. Render kept the previous version running; I deployed the merged commit by hand.
