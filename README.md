# alpha-skills

Claude skills used by the Alpha Agency team, packaged as a Claude Code plugin marketplace.

| Plugin | What it does |
|---|---|
| `alphaai-linkedin` | Writes LinkedIn posts in alpha.ai's company brand voice (Danish) and renders a matching graphic from seven branded templates. |
| `inbox` | Triages Gmail and your Drag boards in one queue through the Alpha One MCP. Clears the noise in bulk, suggests Gmail filters for recurring noise, then walks the rest one item at a time. |
| `file-watch-audit` | Audits every pending File Watcher warning in Alpha One: clears update and upload noise in bulk, investigates possible compromises and data leaks, proposes ignore rules. |
| `ssh-onboard` | Gives Claude SSH access to a client's hosting account: key, public key for cPanel, `~/.ssh/config` alias with the right port, login test, optional PHP Reporter. |
| `wrap` | Closes out a finished Alpha One task: comment and close (or send to QA / reassign), log time, reply to the client. |
| `tasks` | Goes through your open Alpha One tasks: clears dead ones in bulk, then one at a time, overdue first. |
| `verify` | Before saying a change works: a ladder of checks up to what is actually deployed, and an honest report of how far you got. |
| `scope` | Turns sales-meeting notes into a scope a developer can estimate from, plus the questions the client still has to answer. |
| `tilbud-team` | Makes an offer the way Jakob does: similar past projects from the estimates archive, the estimation guide, Modulkatalog and integration tiers, a review (Q, or Casper/Rasmus while Q is away), then tilbud, kravspec and mockup. And the review skill for it. |
| `issues` | Reviews every open issue in Alpha One's issue tracker: reads the screenshots, finds the cause of bugs in the code, weighs feature requests with you one at a time, then fixes and resolves what you approve. |
| `mark` | Box bugs, tweaks or questions anywhere on your screen with a hotkey and a short note. Agents fix the bugs and tweaks in parallel, questions get answered in the chat, and a live pane beside the chat shows each mark's status. Windows only. |
| `design-preflight` | Grills and audits a designer's finished graphics before they go to marketing, the client or the partners: every file against the task, phone test, safe zones, season, brand, Scandinavian style and print. Verdict and fixes in simple English. |
| `voice-setup` | Helps you build your *own* writing skills from your real messages: Slack voice, email voice, and an `/update` command. |

## Examples

The seven `alphaai-linkedin` templates with their sample text, rendered at 1080×1350. They
follow the Alpha AI Brand Guide 05.

| Statement | Statement (dark) | Big number | Chat |
|---|---|---|---|
| ![Statement](docs/examples/statement.jpg) | ![Statement, dark](docs/examples/statement-dark.jpg) | ![Big number](docs/examples/bignumber.jpg) | ![Chat](docs/examples/chat.jpg) |
| **Dashboard** | **Diagonal** | **Orange** | **Chat, square 1080×1080** |
| ![Dashboard](docs/examples/dashboard.jpg) | ![Diagonal](docs/examples/diagonal.jpg) | ![Orange](docs/examples/orange.jpg) | ![Chat, square](docs/examples/chat-square.jpg) |

The photo template isn't shown: it needs a real photo of someone from the team.

## Install

### Claude Code (Windows, macOS, Linux)

Run these inside Claude Code:

```
/plugin marketplace add AlphaAgencyDK/alpha-skills
/plugin install alphaai-linkedin@alpha-skills
```

Then turn on auto-update so you get changes without doing anything: `/plugin` → **Marketplaces**
→ `alpha-skills` → **Enable auto-update**. Without it, run `/plugin marketplace update alpha-skills`
to pull the latest version.

Try it: *"lav et alpha.ai LinkedIn opslag om ejerskab til håndværkere"*.

**Requirements for the graphics:** Node.js 18+ and any Chromium browser (Chrome, Edge,
Chromium or Brave). Nothing else to install. The skill also explains how to render without
Node.

### claude.ai (web and desktop chat)

An org Owner adds the repo under **Organization settings → Plugins & skills → Add → Sync from
GitHub**. It re-syncs on every push to `main`. The writing works in chat; rendering the
graphic needs a browser, so in claude.ai you get the HTML file and render it from Claude Code.

## Alpha One MCP

Most plugins need the Alpha One MCP server. Add it once, either way:

- **Sign in:** `claude mcp add --transport http alphaone https://one.mcp.alphaagency.dk`, then
  sign in through `/mcp`.
- **Long-lived token:** create one under Alpha One → Settings → Integrations and run the
  `claude mcp add` command shown there.

## Plugin: alphaai-linkedin

```
plugins/alphaai-linkedin/skills/alphaai-linkedin-post/
├── SKILL.md                 workflow: intake → draft → pick → build → render → approval
├── references/brand.md      voice rules, messaging, audience, visual tokens
├── references/templates.md  which template fits what
├── templates/               statement, bignumber, chat, dashboard, diagonal, orange, photo
└── scripts/render.mjs       HTML → JPG/PNG via headless Chromium, any OS, no npm packages
```

Render a template by hand:

```
node plugins/alphaai-linkedin/skills/alphaai-linkedin-post/scripts/render.mjs \
  plugins/alphaai-linkedin/skills/alphaai-linkedin-post/templates/statement.html out.jpg --size 1080x1350
```

Templates fill whatever size they're rendered at, so `--size 1080x1350` (portrait, default)
and `--size 1080x1080` (square) both work from the same file.

## Plugin: inbox

```
/plugin install inbox@alpha-skills
```

Then type `/inbox:inbox`, or just *"clean up my inbox"*.

The first run asks which Drag boards to cover, which cards on them, and whether to log time.
Your answers are saved in `~/.claude/alpha-skills/inbox.json`, so plugin updates keep them. To
change them, type `/inbox:inbox setup`.

After clearing the noise it suggests Gmail filters for senders you keep archiving by hand (on your
own mailbox only, with a preview of what each filter would catch). Ask for just that with
*"suggest filters"* or *"cut down my spam"*.

**Requirements:** the Alpha One MCP server (`alphaone`), with Google connected under Alpha One →
Settings → Integrations. Connecting Drag and Slack there is optional. Without Drag, the skill
covers Gmail only.

```
plugins/inbox/skills/inbox/
├── SKILL.md             workflow: gather → clear noise → walk → after-send → close out
└── references/setup.md  the first-time questions and the settings file format
```

## Plugin: file-watch-audit

```
/plugin install file-watch-audit@alpha-skills
```

Then type `/file-watch-audit:file-watch-audit` (add a domain to audit one site), or just
*"audit the file watcher"*.

It checks that every watcher is still scanning, groups the pending changes, clears updates,
uploads and cache noise in bulk with a note on each, and digs into anything that looks like a
compromise or a data leak. It shows you one report and marks nothing until you say yes. It
never changes a client server without your go.

**Requirements:** the Alpha One MCP server (`alphaone`) and the File Watcher permission
(admins and managers). Investigating a suspicious file needs SSH access to that host or a
Site Bridge connection.

## Plugin: ssh-onboard

```
/plugin install ssh-onboard@alpha-skills
```

Then type `/ssh-onboard:ssh-onboard <domain>`, or just *"set up SSH for example.dk"*.

It checks whether you already have a key for the site, generates a per-client key, gives you
the public key to paste into cPanel (SSH Access → Import Key → Authorize), writes the
`~/.ssh/config` alias with the right host and port for the provider (AzeHosting, Hosting4Real,
Simply.com, SiteGround), tests the login and identifies the CMS and PHP version. Your aliases
are listed in `~/.claude/alpha-skills/ssh-hosts.md`. With a PHP Review key from Alpha One it
can also install the PHP Reporter plugin.

**Requirements:** OpenSSH (`ssh`, `ssh-keygen`), built into Windows 10+, macOS and Linux, and
access to the client's hosting control panel to authorize the key.

## Plugin: wrap

```
/plugin install wrap@alpha-skills
```

`/wrap:wrap` after finishing a task: comments what was done and closes it. Add `qa`, a person,
a time or `mail`: `/wrap:wrap qa anna 30m` moves it to QA, assigns Anna and logs 30 min. It shows
the comment and plan before writing anything, and drafts client mail in the chat first.

**Requirements:** the Alpha One MCP server (`alphaone`). `mail` needs Google connected in Alpha One.

## Plugin: tasks

```
/plugin install tasks@alpha-skills
```

`/tasks:tasks` (or `/tasks:tasks overdue`, `week`, a project or a person), or just *"go through
my tasks"*. Shows your open tasks grouped by due date, proposes closing the dead ones in one go,
then walks the rest one at a time: answer `do it`, `friday`, `give to <name>`, `close`, `log 30m`
or `next`.

**Requirements:** the Alpha One MCP server (`alphaone`).

## Plugin: verify

```
/plugin install verify@alpha-skills
```

Loads by itself before Claude says a change works, or say *"verify this"*. It checks that the
checks can fail at all, then climbs static checks → tests → data → API contract → running app →
deployed, and makes Claude report which of those it actually reached. Not tied to Alpha One;
works in any repo.

## Plugin: scope

```
/plugin install scope@alpha-skills
```

After installing, reconnect the Alpha One server under `/mcp` or restart VS Code so the skill
shows up.

No command needed: paste your meeting notes and ask, e.g. *"her er mine mødenoter, hvad skal jeg
spørge kunden om?"*, or just name the client and it finds the Fireflies meeting and lead in
Alpha One. A file path or a Slack/Drive link works too. To start it directly, type `/scope:scope`.

It lists what the client asked for, checks each wish against the Modulkatalog (exists already,
catalogue price, or needs an estimate), flags what is too vague to price ("they want inventory
and WhatsApp") and external costs like Meta/WhatsApp fees or closed APIs. Then it goes through
the open points with you one question at a time and ends with a scope brief and a list of
questions for the client. It never sends anything, and it never makes up prices: only the
Modulkatalog's ranges, otherwise a size band and "needs an estimate".

**Requirements:** the Alpha One MCP server (`alphaone`); catalogue prices need a sales role.
Without the server it still works on pasted notes, just without prices and Fireflies lookup.

```
plugins/scope/skills/scope/
├── SKILL.md                     workflow: notes → extract → check → overview → explore → brief
└── references/question-bank.md  the questions that decide the size of common modules
```

## Plugin: tilbud-team

```
/plugin install tilbud-team@alpha-skills
```

Two commands:
- `/tilbud-team:tilbud <Alpha One task, lead or client>`: gathers the meeting notes and
  attachments, asks you the open questions one at a time, finds the 2–3 most similar past offers
  and estimates from them, drafts the tilbud, and sends it for review (Q, or Casper/Rasmus while Q is away). After the OK it
  generates the tilbud and kravspec PDFs and the mockup and posts them on the task.
- `/tilbud-team:tilbud-review <task>`: the reviewer's checklist, in plain language for non-technical reviewers (hours, integration tiers and clauses, text
  and terms) with an OK or a list of fixes, and archiving the offer once it is sent.

The past offers, estimate cards, estimation guide and integration notes are **not** in this repo:
they live in a private archive that the skills read and write through the Alpha One MCP
(`estimates_search`, `estimates_get`, `estimates_save`). Nobody needs a GitHub account.

**Requirements:** the Alpha One MCP server (`alphaone`) with a sales role, and AlphaMCP for the
PDFs and the mockup (`claude mcp add --transport http AlphaMCP https://mcp.alphaagency.dk/mcp -s user`). Sales can add new estimate cards; changing the
guide or an existing card needs a manager or admin.

## Plugin: voice-setup

```
/plugin install voice-setup@alpha-skills
```

These skills don't do the work themselves; they build a personal skill for you, saved in
`~/.claude/skills/` on your own machine (nothing personal goes into this repo). Run each once,
and again later to refresh.

- `/voice-setup:slack` reads your own Slack messages, works out how you write (language per
  person, length, emojis, phrases), checks it with you on test messages and saves a
  `slack-voice` skill. After that, Claude writes Slack messages that sound like you.
- `/voice-setup:email` does the same for your sent Gmail, per audience (clients, colleagues,
  suppliers) and language, and saves an `email-voice` skill. Example mails are anonymised.
- `/voice-setup:update` finds the colleagues you message most, looks up their Slack ids and
  saves an `/update` skill: `/update anna` then DMs Anna a short note on what this session did.
  Run `slack` first.

**Requirements:** the Alpha One MCP server (`alphaone`) with Slack and Google connected under
Alpha One → Settings → Integrations.

## Plugin: mark

```
/plugin install mark@alpha-skills
```

Start it with `/mark:mark` (or *"let me mark bugs on screen"*) in the repo you want fixed. Then,
over any app or browser window, press **Ctrl+Shift+B**: the screen dims, you drag boxes around
what's wrong, type a short note and press Enter (Esc cancels, right-click undoes a box). Each
mark lands in the session straight away. Claude works out which code it is, sends a fixer agent
on it (up to four in parallel, each in its own git worktree), reviews and integrates the fix,
and asks you when a note is unclear. A note that asks something ("what is this?", or start it with `?`) is
answered in the chat instead, so you can also box things one after another just to ask about them. It builds and commits in batches per the repo's CLAUDE.md
and never deploys without asking.

A **Bug marks** pane beside the chat lists every mark with its status (queued, working, review,
fixed, answered, needs input, skipped) and updates live; press a row to open its screenshot, or type
`/mark-pane` to reopen it. Say `/mark:mark stop` for the final report. Marks and screenshots are
saved in `~/.claude/marks/`.

**Requirements:** Windows (Windows PowerShell 5.1, which every Windows has). The pane needs
Claude Code's mods turned on; without it the marks still work and status is kept in a file.

## Plugin: issues

```
/plugin install issues@alpha-skills
```

`/issues:issues` (or `/issues:issues bugs`, `features`, or one issue's title), or just *"go through
the issues"*. Reads every open issue in Alpha One with its screenshot and comments, checks whether
it is already fixed and live, finds the cause of each bug in the code, and walks feature requests
with you one at a time (good, bad, estimate, recommendation). Ends with one plan; on your go it
fixes, deploys and resolves the issues, which tells each reporter in Alpha One and on Slack.
Nothing is changed before you approve the plan.

**Requirements:** the Alpha One MCP server (`alphaone`) and a local checkout of the Alpha One repo
(asked for once, saved in `~/.claude/alpha-skills/issues.json`). Changing an issue's status needs
the admin role; without it you can still review and plan.

## Plugin: design-preflight

```
/plugin install design-preflight@alpha-skills
```

Then say *"check my design"* with the Alpha One task link and the Drive folder, or type
`/design-preflight:design-preflight`. Run it on every delivery before posting the link on the task.

**Requirements:** the Alpha One MCP server for the task, Drive files and brand guidelines (without
it, paste the task and upload the images). Python 3 with Pillow (`pip install pillow`) for exact sizes,
DPI and the phone and safe-zone previews; `pypdf` is optional for print PDFs. Client-specific rules are
read from each brand's **Usage rules** in Alpha One → Tools → Brand Guidelines, so they stay out of
this public repo. Keep them there.

```
plugins/design-preflight/skills/design-preflight/
├── SKILL.md                    workflow: collect → measure → check → grill → verdict → delivery note
├── references/checks.md        every check, with the real errors behind it
├── references/nordic-style.md  Scandinavian/European style, DA/SV/FI text rules, season table
├── references/partner-lens.md  how the partners judge a live ad
└── scripts/inspect.py          sizes, DPI, phone preview, 9:16 safe-zone overlay, contact sheet, PDF bleed/fonts
```

## Maintaining

- Edit, commit and push to `main`. That's the release. There is deliberately **no `version`**
  in `plugin.json` or `marketplace.json`: every commit counts as a new version, so users with
  auto-update get it without anyone bumping a number. If you add a `version`, you must bump it
  on every change or users stay on the old copy.
- CI renders every template at both sizes on Windows, macOS and Linux and fails if a render
  breaks or comes out the wrong size. The rendered images are attached to each run as an
  artifact, so you can look at them without installing anything.
- Brand copy lives in `references/brand.md`. Sections marked **[AFVENTER BEKRÆFTELSE]** are
  waiting for the alpha.ai positioning update.
- New skill: add `plugins/<name>/` with `.claude-plugin/plugin.json` and `skills/<skill>/SKILL.md`,
  then list it in `.claude-plugin/marketplace.json`. Keep SKILL.md frontmatter to `name` and
  `description` so it also uploads to claude.ai.
- Validate before pushing: `claude plugin validate .`

## License

Code (scripts, template markup) is MIT, see `LICENSE`. The alpha.ai name, wordmark and brand
copy belong to Alpha Agency ApS and are not licensed for reuse.
