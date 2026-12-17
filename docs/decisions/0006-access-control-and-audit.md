# 0006: Cases are private to their members; an audit log is the next step

**Date:** 2026-12-17

## Decision
CaseTrace behaves like a real case system even though it holds fictional cases only.
Users sign in, and a case can be seen and changed only by its members. Whoever opens a
case is its Lead. A non-member gets 404 "Case not found." on every endpoint, never 403,
so a stranger cannot even learn that a case exists.

## Options weighed
1. **No sign-in, fictional data only**: simplest, but anyone with the link could read and
   change every case. With real people this would breach POPIA section 19 (security safeguards).
2. **Sign-in, but check membership inside each action**: easy to forget in one endpoint.
3. **Sign-in plus one membership filter** (`CaseMemberFilter`) on every route with a
   `{caseId}`: one rule in one place. A new endpoint is protected by default.

## Chosen
Option 3, following the pattern from my module project (JWT bearer tokens, membership
checks, 404 for non-members).
- Passwords: salted hashes only (ASP.NET Core PasswordHasher). Never stored or logged.
- Tokens: signed, 8 hours, carry only the user id (no email or names).
- Browser: the token lives in an httpOnly, SameSite=Lax, Secure cookie; JavaScript cannot
  read it, and SameSite=Lax stops other sites from sending it with forged requests.
- Login gives the same answer for an unknown email and a wrong password.
- Proof: CaseAccessTests signs in as a second user and calls every case endpoint with the
  first user's ids: all 404. It runs against real PostgreSQL in CI.

## Cost and next steps
- **No audit log yet.** A rename, withdrawal or delete by a member leaves no record of who
  did it or what the old value was. Next: an append-only audit table (who, what, when, old
  value, new value), never edited or deleted, optionally hash-chained so edits to history
  are detectable.
- Only one role (Lead) and no way to invite others yet. Next: Contributor and Viewer, with
  only the Lead allowed to rename, withdraw or delete.
- No refresh tokens: after 8 hours the user signs in again.
- Registration says when an email is already taken, which reveals that it exists. Accepted
  for now; a real system would confirm by email instead.
- Cases created before sign-in existed had no members, so nobody could see them. They were backfilled once, with SQL, to the owner's account as Lead.