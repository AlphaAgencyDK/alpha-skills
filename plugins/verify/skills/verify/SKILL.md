---
name: verify
description: Establish what a change has actually been proven to do, before reporting it as working. A ladder of checks from "verify the verifier" through static analysis, tests, database, API contract, running the app, and what is actually deployed — plus the rule that you report the rung you climbed and never imply a higher one. Use before saying a change works, is done, is ready, or is ready to tell a client; before a handover or status update; when asked to smoke-test, sanity-check, or verify something; and when a build/test/typecheck command passes suspiciously easily.
---

# Verify

The purpose of this skill is not to run more commands. It is to make the
sentence you write at the end true.

"Typecheck passes, tests pass, build succeeds" sounds like proof and often is
not. It was not on 2026-09-11 in a repo whose `npm run typecheck` had never
checked a single file — a bare `tsc --noEmit` against a solution-style
`tsconfig.json` follows no project references, so it exited 0 on a file
containing `const n: number = "no"`. Hours of "verified" work rested on a
command that only proved tsc had started.

So: climb the ladder, know which rung you reached, and say that rung.

---

## The ladder

Each rung costs more than the one below and proves more. You do not need to
reach the top. You do need to know where you stopped.

| # | Rung | Proves |
|---|------|--------|
| 0 | **Verify the verifier** | your checks can fail |
| 1 | Static — typecheck, lint, build | the code is well-formed |
| 2 | Tests | the covered behaviour still holds |
| 3 | Data | the migration/query does what you think, on real rows |
| 4 | Contract | the request shape the server actually accepts |
| 5 | Runtime | the screen renders and the path works |
| 6 | Deployed | what users are being served |

Rungs 3–6 are not optional extras. A change to a database, an API call, a
screen or a deploy is **unverified** below its own rung, however green the ones
under it are.

---

## Rung 0 — verify the verifier

**Do this once per project, before trusting any check, and again whenever a
check starts passing suspiciously fast or a bug slips through a green run.**

The method is one line: **break it on purpose, confirm the tool notices, put it
back.**

```bash
# typecheck
printf 'const _probe: number = "no";\nexport default _probe;\n' > src/_probe.ts
npm run typecheck            # MUST fail. If it passes, the check is a no-op.
rm src/_probe.ts
```

Do the same for the test runner (add a failing assertion), the linter (add a
violation), and CI (push a commit that should be rejected).

If the tool does not notice, **fix the tool first**. A broken check is worse
than no check: it launders guesses into claims.

Known traps, and how to spot them: [references/verify-the-verifier.md](references/verify-the-verifier.md)

---

## Rung 1 — static

Run the project's own commands, not ones you invent — a script the team does
not run is a script that will drift. If the project has no typecheck or lint,
say so rather than substituting your own and reporting it as theirs.

Read the output. "0 errors" after 4 seconds on a 40k-line codebase is a rung-0
problem, not a triumph.

---

## Rung 2 — tests

Two separate questions, and the second is the one people skip:

1. Do the tests pass?
2. **Do any of them touch what you changed?**

```bash
# which changed files are reached by the suite at all
git diff --name-only HEAD~1 | grep -E '\.(ts|tsx|js|py|go|rs)$'
# then look for tests importing them, or run coverage limited to those files
```

142 passing tests prove nothing about a React component if all 142 live in
`src/lib`. Say which of the two answers you have.

---

## Rung 3 — data

For anything that touches a database: **rehearse it against the real data in a
transaction you roll back.**

```sql
begin;
  \i migrations/20260911_the_change.sql
  -- then assert, out loud, in SQL:
  select count(*) from the_table where the_thing_should_be_true;
  select * from the_view where id = '<a real row you can recognise>' limit 5;
rollback;
```

This catches what a dry-run flag cannot: constraint violations against rows
that actually exist, a backfill that matches nothing, a view whose join drops
half the data. Pick a row **you can recognise by name** and check the output
reads correctly — a count of 28 tells you less than seeing the 28 company
names.

Back up anything a migration drops or overwrites, to a file, before running it
for real.

Recipes and connection discovery: [references/database.md](references/database.md)

---

## Rung 4 — contract

Before believing a client-side query works, check the shape against the real
server. Cheapest form: send it and look at the status code.

```bash
curl -s -o /dev/null -w "%{http_code}\n" "$API/rest/v1/thing?select=..." -H "apikey: $KEY"
# 200 = the server parsed it. 400 = you invented syntax. 404 = it does not exist yet.
```

A 401 or an empty array still tells you the **shape** parsed, which is usually
the thing in doubt. This is how you settle "does this API support two `or`
filters?" in ten seconds instead of guessing in a comment.

---

## Rung 5 — runtime

**A UI change is not verified until something has rendered it.** Typecheck
cannot see a blank screen caused by a `null` where a component expected an
object.

Prefer, in order:

1. The project's own e2e/integration suite, if it has one.
2. A throwaway Playwright script — works anywhere Chrome is installed, needs no
   project setup, and captures console errors, which is half the value.
3. Asking the user to click through, if neither is possible. Say plainly that
   this is what is missing.

Full recipe — scratchpad install, login, console-error capture, screenshots:
[references/browser.md](references/browser.md)

The minimum useful check is not "the page loaded". It is: **walk the path your
change is on**, and assert that the console is clean at every step. A page that
renders with a red console is a page that is broken for someone.

---

## Rung 6 — deployed

What you built and what users get are different facts. After a deploy:

```bash
# does the live bundle contain the change, and no longer contain what you removed?
JS=$(curl -s "$SITE/" | grep -oE 'assets/[^"]+\.js' | head -1)
curl -s "$SITE/$JS" | grep -c "a string only today's change introduces"
```

Check for a string you **added** and a string you **removed**. Only the pair
proves the new build is live rather than a cached old one.

---

## Reporting — the part that matters

State the rung. Do not let the reader infer a higher one.

- **Good:** "Typecheck, tests and build pass; the migration is rehearsed against
  real data. Not opened in a browser — no screen has been rendered."
- **Bad:** "All checks pass." / "Verified." / "It works."

If you did not climb a rung the change needed, **say which one and why**, and
offer to climb it. "Ready to tell the client" is a claim about rung 5 or 6, not
rung 1.

When a check turns out to have been broken, correct the record for the work
that relied on it — not just going forward.

---

## Quick start

Given a change, ask which rungs it *needs*, then climb those:

| The change touches… | Needs at least |
|---|---|
| pure logic, a helper, a type | 1–2 |
| a schema, a migration, a query | 3 |
| a new API call or filter shape | 4 |
| any screen, component or route | 5 |
| anything a user will see today | 6 |

Then write the sentence, naming the rung.
