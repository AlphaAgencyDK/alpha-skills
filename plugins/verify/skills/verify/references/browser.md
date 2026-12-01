# Rung 5 — driving the app

A UI change is unverified until something has rendered it. Typecheck cannot see
a blank screen; a test that does not exist cannot fail.

Prefer the project's own e2e suite if it has one. If it does not, do **not**
add Playwright to the project's dependencies to run one check — build a
throwaway in the scratchpad.

---

## Throwaway Playwright, in the scratchpad

Works wherever Chrome is installed. Nothing is added to the repo.

```bash
D="$SCRATCHPAD/pw"          # the scratchpad dir from your environment
mkdir -p "$D" && cd "$D"
npm init -y >/dev/null && npm i --no-audit --no-fund playwright
```

`channel: 'chrome'` uses the **installed** Chrome, so you skip
`playwright install` and its ~300 MB download:

```js
// smoke.mjs
import { chromium } from 'playwright'

const SITE = process.env.SITE ?? 'http://localhost:5173'
const browser = await chromium.launch({ channel: 'chrome' })   // headless
const page = await browser.newPage()

// Half the value of this rung. A page that renders with a red console is
// broken for somebody, and nothing else you run will tell you.
const problems = []
page.on('console', m => m.type() === 'error' && problems.push(`console: ${m.text()}`))
page.on('pageerror', e => problems.push(`uncaught: ${e.message}`))
page.on('response', r => r.status() >= 400 &&
  problems.push(`${r.status()} ${r.url().replace(SITE, '')}`))

const step = async (label, fn) => {
  problems.length = 0
  await fn()
  console.log(problems.length ? `FAIL ${label}\n  ${problems.join('\n  ')}` : `ok   ${label}`)
}

await step('forsiden loader', async () => {
  await page.goto(SITE, { waitUntil: 'networkidle' })
})

await browser.close()
```

Run headed while you are working out the selectors, headless once it is stable:

```js
chromium.launch({ channel: 'chrome', headless: false, slowMo: 250 })
```

---

## Logging in

Most apps need a session. In order of preference:

1. **A test account**, credentials from the project's `.env` — never invent or
   reuse a real person's.
2. **`storageState`**: log in once by hand in a headed run, save the session,
   reuse it. Keeps the credential out of every subsequent script.

```js
// once
await page.context().storageState({ path: `${D}/state.json` })
// after
const ctx = await browser.newContext({ storageState: `${D}/state.json` })
```

3. If neither is available, say so and hand the click-through to the user. That
   is a legitimate stopping point — an unverified rung you have named is fine;
   an unverified rung you implied was verified is not.

**Never point a write-path smoke test at a client's production database.** Read
paths are usually fine; anything that inserts, updates or deletes goes against
local or staging. If only production exists, restrict yourself to reads and say
so.

---

## What to actually check

Not "the page loaded". Walk **the path your change is on**, and assert
something specific at each step.

```js
await step('kundekortets tidslinje viser noter fra alle kilder', async () => {
  await page.goto(`${SITE}/clients/${CLIENT_ID}`, { waitUntil: 'networkidle' })
  await page.getByText('Noter').first().waitFor()
  const feed = await page.locator('[data-testid=note-feed]').innerText()
  if (!feed.includes('Ringecentret')) throw new Error('no call-centre note in feed')
})
```

Useful assertions, roughly in order of how often they catch something:

| Assert | Catches |
|---|---|
| console clean | the majority of React runtime breakage |
| no 4xx/5xx responses | a dropped column, a renamed table, a bad filter |
| a string only the new code produces | you are looking at the old build |
| an element count > 0 | a query that returns nothing but does not error |
| `page.url()` after an action | a navigation that silently failed |

Prefer text a user would recognise over CSS selectors — it survives restyling
and it documents the intent.

---

## Screenshots

Cheap, and the only way to catch layout that is technically rendered and
visually wrong.

```js
await page.screenshot({ path: `${D}/kundekort.png`, fullPage: true })
```

Then **read them** — you can view images. Send one to the user with
`SendUserFile` when a layout decision needs their eye.

---

## Running the app first

If the check is against a dev server rather than a deployed site, start it in
the background and wait for the port rather than sleeping:

```bash
npm run dev &            # or: Bash tool with run_in_background
# then poll until it answers, do not sleep blindly
until curl -sf http://localhost:5173 >/dev/null; do :; done
```

The built-in `run` skill covers project-type-specific launch patterns; use it
when the app is not a plain web server.

---

## When not to bother

- A pure-logic change with real unit tests around it — rung 2 is the right stop.
- A copy change you can verify in the built bundle (rung 6) more cheaply.
- A change behind a flag that is off.

Say which rung you stopped at, and why it was the right one.
