# Verify the verifier

A check that cannot fail is worse than no check. It costs the same to run and
it converts guesses into claims. This file is the catalogue of ways a green
check can mean nothing, and the probe that exposes each one.

The universal method, before any of the specifics:

> **Break it on purpose. Confirm the tool notices. Put it back.**

Thirty seconds, once per project. Everything below is just knowing *what* to
break.

---

## TypeScript

### The solution-style tsconfig (the 2026-09-11 one)

```jsonc
// tsconfig.json
{ "files": [], "references": [{ "path": "./tsconfig.app.json" }] }
```

`tsc --noEmit` against this checks **nothing**. It does not follow references —
that is what `-b` is for — and `"files": []` means there is nothing else to
check. It exits 0, instantly, always.

```bash
printf 'const _probe: number = "no";\nexport default _probe;\n' > src/_probe.ts
npx tsc --noEmit ; echo "bare:    exit $?"      # 0 — the trap
npx tsc -p tsconfig.app.json --noEmit ; echo "project: exit $?"   # 2 — correct
rm src/_probe.ts
```

Fix: `tsc -b`, or name the project. Note that `tsc -b` **emits** for any
`composite` project (typically `tsconfig.node.json`, covering `vite.config.ts`)
— it will drop `vite.config.js`, `.d.ts` and `.tsbuildinfo` files next to their
sources. Gitignore them, or prefer `-p <project> --noEmit` per project.

### Missing `types`, so half the errors never appear

`"types": ["vitest/globals"]` **replaces** the default of "all @types packages".
Omitting `vite/client` makes `import.meta.env` and `*.png` imports errors —
which people then silence with `@ts-ignore` or `any`, or which mask real ones.
Symptom: a handful of `TS2307 Cannot find module '@/assets/…'` and
`TS2339 Property 'env' does not exist on type 'ImportMeta'`.

### `strict: false` / `strictNullChecks: false`

Not a broken check, but know what it does not prove: nothing about null. If the
project is loose, do not report "type-safe".

### `any` at the boundary

`supabase.from(x).select("a, b, notes")` where the select is a **string** is not
type-checked at all if the result is `as any` or the helper is generic-loose.
A dropped column will pass typecheck and 400 at runtime. Rung 4 catches it;
typecheck never will.

---

## Test runners

### The suite that runs zero tests

```bash
npm test              # "Test Files 0 passed (0)" is a PASS to most CI
```

Vitest/Jest `include` globs that miss the directory, a `testMatch` that wants
`__tests__/`, a workspace config pointing elsewhere. Always read the **count**,
not the colour.

### Tests that pass because they assert nothing

Probe: invert one assertion in an existing test and confirm it goes red. An
`await`-less async test, or `expect(x)` with no matcher, passes forever.

### Tests that do not touch what you changed

The most common false comfort. Not a broken runner — a scope mismatch.

```bash
git diff --name-only main... | grep -E '\.(ts|tsx)$' > /tmp/changed
# Do any test files import these? If none, the suite says nothing about them.
```

Report it as what it is: "142 tests pass; none of them exercise the four
components in this change."

---

## Linters

- `eslint .` with a flat config whose `files` never matches your extensions →
  "0 problems", instantly.
- `--max-warnings` unset, so warnings are invisible in CI.
- Probe: add an unused variable, or `debugger`, and confirm it is reported.

---

## Build

A build proves the bundler resolved every import. It does **not** prove types
(Vite/esbuild strip types without checking them) and does not prove the app
runs. "Build succeeds" and "typecheck passes" are different claims; do not use
one as evidence for the other.

---

## CI

- A workflow whose trigger does not match your branch.
- A step with `continue-on-error: true`.
- A script name that no longer exists — some runners treat a missing npm script
  as a soft failure depending on the shell.
- Probe: push a commit that *should* be rejected and confirm it is.

---

## Database

- `--dry-run` on a migration tool usually prints SQL without executing it, which
  proves the SQL was generated, not that it applies. Rehearse in a transaction
  instead (rung 3).
- A backfill `where` clause that matches zero rows runs successfully. Always
  assert the **count it affected**, and compare with what you expected before
  running it.
- `create or replace view` silently keeps the old definition's column order
  expectations; a changed column list is an error, which is good — but a
  *changed meaning* with the same types is not caught by anything. Read the
  rows.

---

## Deploy

- A green pipeline can deploy the previous commit (cached artefact, wrong ref).
- A CDN can serve the old bundle for minutes.
- Probe: check the live artefact for a string you **added** *and* a string you
  **removed**. Either one alone is inconclusive.

---

## The meta-trap

The reason this rung exists at all: **a broken check fails silently and
generously.** It never says "I checked nothing." It says the same green word as
a real check. So it cannot be caught by paying attention — only by deliberately
trying to make it fail.

If a check has never once gone red in your hands, you do not know that it works.
