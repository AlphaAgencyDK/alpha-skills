---
name: mark
description: Screen-mark bug capture with auto-fixing (Windows). Starts a global hotkey (Ctrl+Shift+B) that opens a full-screen overlay where the user boxes problem areas on any screen or app and types a short note; every mark lands in this session as a todo (a bug, a change, or a question about what's on screen), and Claude, as orchestrator, dispatches parallel fixer agents, integrates their fixes, answers questions in the chat, and shows each mark's status in a live "Bug marks" pane. Use when the user types /mark (start), /mark once, /mark list, /mark stop, or says "let me mark bugs on screen", "I'll point out the bugs", "start bug marking".
---

# /mark: box it, note it, it gets fixed (or answered)

**Windows only** (the overlay is a WinForms window compiled by Windows PowerShell 5.1; the watcher needs Git Bash, which Claude Code on Windows already uses). On macOS or Linux, say it isn't supported and stop.

The scripts live in this skill's base directory (shown above as "Base directory for this skill"); call it `<skill dir>` below and always use the absolute path:
- `mark.ps1`: overlay and hotkey listener (`-Mode start|once|stop|status|selftest`)
- `ScreenMark.cs`: the overlay (compiled at runtime by mark.ps1)
- `watch.sh`: event stream for the Monitor tool

Run PowerShell commands as
`powershell -NoProfile -STA -ExecutionPolicy Bypass -File "<skill dir>/mark.ps1" -Mode <mode> ...`

Marks and the listener's log and pid live in `~/.claude/marks/`.

## Commands

| Typed | Do |
|---|---|
| `/mark` or `/mark start [hotkey]` | Start the session (below). Default hotkey is `Ctrl+Shift+B`. It takes over that key everywhere while the listener runs (Chrome's and Edge's bookmarks-bar toggle, VS Code's Run Build Task); `/mark stop` gives it back. |
| `/mark once` | `-Mode once -Dir <session dir>` with a 600000 ms timeout; it blocks until the user saves. Then handle the printed `MARK <json>` like an event. |
| `/mark list` | Show the marks as a table: id, note, state, from `status.json` plus the `<id>.json` files. The live view is the **Bug marks** pane (`/mark-pane` reopens it). |
| `/mark stop` | `-Mode stop`, stop the Monitor (TaskStop), and give the final report (see Finish). |
| `/mark pause` | Keep capturing, but stop dispatching agents: queue marks only until the user says go. |

## Start

1. Session dir: `~/.claude/marks/<cwd folder name>-<yyyyMMdd-HHmm>`, written as an absolute Windows path with forward slashes (e.g. `C:/Users/<you>/.claude/marks/myapp-20261211-1405`). If this conversation already has one, reuse it.
2. `-Mode start -Dir "<session dir>" [-Hotkey <hotkey>]`. It prints `LISTENING ...` or `FAILED: ...`. On failure, report the reason (e.g. the hotkey is taken) and offer another hotkey (`Ctrl+Alt+B`, `Ctrl+Shift+F9`).
   Starting kills a listener that another session owns. That session's watcher then prints `LISTENER-MOVED`. Only one session receives marks at a time.
3. Arm the Monitor: command `bash "<skill dir>/watch.sh" "<session dir>"`, `timeout_ms: 1800000`, description `screen marks`.
4. Open the pane: call `mcp__mark__mark_session` with `{ dir: "<session dir>" }`. The tool comes from this plugin's pane mod. If it isn't available (mods turned off, or an app with no panes), skip this step and track status in `status.json` by hand (see Status).
5. Tell the user in two lines: the hotkey, then "drag boxes, type the note, Enter saves, Esc cancels, right-click undoes a box".

## Status (drives the live pane)

Every mark has one state, kept in `<dir>/status.json` as `{ "<id>": { "state", "detail" } }`. A mark with no entry is `queued`. Set the state with `mcp__mark__mark_status` `{ id, state, detail }` at every transition. If the tool is missing, write the file directly. The pane redraws within about 2 s.

| state | when | detail (one short line) |
|---|---|---|
| `queued` | waiting for a free fixer slot or for `/mark pause` to end | "queued behind #002" |
| `working` | a fixer agent is on it | "agent on ProductList.tsx" |
| `review` | the agent reported back and you are reviewing or integrating | "reviewing a1b2c3d" |
| `fixed` | integrated into the main tree | "fixed in a1b2c3d: hover shadow removed" |
| `answered` | a question mark, answered in the chat | the answer in a few words |
| `needs-input` | you asked the user a question | the question, short |
| `skipped` | not a bug, a duplicate, or won't fix | why |

Also tick the line in `todo.md` when a mark is fixed or answered, so the markdown record stays in step.

**Re-arm** the Monitor quietly every time it expires while the listener runs (`-Mode status` says RUNNING). Marks saved while it was down are not lost: the watcher emits every mark without a `.seen` file.
On `LISTENER-STOPPED` or `LISTENER-MOVED`, don't re-arm. Say so in one line.

## On each `MARK <id>` event (orchestrator loop)

1. Read `<dir>/<id>.json`, then its `image` (crop with numbered red boxes). Read `screen` (the whole monitor) too when the crop lacks context. `window` is the foreground window title (browser page title, app).
2. Locate it: work out which app, page and component this is. For a web app in this repo, map the page or route to source files with Grep/Glob. If the title is a browser page and the URL matters, look it up with the Claude in Chrome tools if they're connected (`tabs_context_mcp`, read-only).
3. Triage:
   - **Question** (the note starts with `?`, or asks something rather than asking for a change: "what is this?", "why does this show 0?", "where does this data come from?"): answer it yourself in the chat, no fixer agent. Look in the code, data or page as needed. Open with `#<id>` and keep it short. Set `answered` (detail: the answer in a few words) and tick its `todo.md` line as `- [x] #<id> ... (answered)`. If the answer shows a real bug or the user then asks for a change, treat the mark as a fix from here (set `working`, dispatch). Never edit code for a question on your own initiative.
   - **Clear and code-fixable** (a bug, or a change or tweak the note asks for): dispatch a fixer (step 4).
   - **Ambiguous** (note unclear, can't tell what's wrong): ask the user one short question, set `needs-input`, and don't block the other marks.
   - **Same area as a running agent:** send it to that agent with SendMessage instead of starting a new one, so two agents don't edit the same file.
   - **Not a code bug** (content, data, config): say what it is and handle it directly or ask.
   - **Too big for one mark** (a new feature or a redesign rather than a fix or tweak): say so, set `needs-input`, and suggest doing it as a normal request in the chat.
4. Dispatch a fixer with the Agent tool (`subagent_type: general-purpose`). In a git repo set `isolation: "worktree"`, so parallel fixers can't trample each other or the shared tree. Run at most **4** at once and queue the rest in order. Brief it like a peer, self-contained:
   - the note verbatim, the absolute image paths (it should Read them), the window title
   - the files you already located, plus the project's UI/convention rules that apply (from its CLAUDE.md)
   - the scope: fix only this mark, smallest correct change, no refactors
   - the check: typecheck the touched files (`npx tsc --noEmit` or the project's equivalent). Don't run the full build or dev server; the orchestrator does that.
   - the git rules: commit in its worktree with message `fix(mark #<id>): <summary>`. Never push, deploy or touch main.
   - the report: root cause in one line, files changed, branch name and commit sha, and anything it was unsure of
5. Set the status to `working` (detail: the file). Tell the user in one line: `#<id> <what it is> → agent on <file>`. For ambiguous marks, set `needs-input` with the question. For marks waiting on a free slot, set `queued`.

## When a fixer reports back

1. Set the status to `review`, then review the commit (`git show <sha>`). If it's wrong or out of scope, send the agent back with SendMessage and specific feedback, or fix it yourself.
2. Integrate into the main working tree with `git cherry-pick <sha>`. On a conflict, resolve it yourself, keeping both fixes.
3. Set the status to `fixed` (detail: the sha and a few words). Tick the line in `todo.md`: `- [x] #<id> ... (fixed: <sha>)`.
4. Tell the user in one line what changed and where to look. "Re-mark if it's still off" is implied, so don't say it every time.
5. **Batch verify:** once no fixers are running, or every ~3 integrated fixes, run the project's real build (a red build blocks). Then follow the project's CLAUDE.md for committing and pushing. **Don't deploy to production per mark.** Deploys are batched until the user says ship or runs `/mark stop`.
6. Clean up: remove the agent's worktree and branch after its commit is integrated.

## Finish (`/mark stop`)

Stop the listener and the Monitor, and wait for running fixers (or ask whether to abandon them). Run the final build and commit/push per the project rules. Then report a table: id, note, outcome (fixed sha / answered / needs input / skipped + why). Ask before deploying.

## Notes

- Questions and fixes can be mixed in one session: the user can box things and ask "what is this?" one after another, while bugs marked in between still go to fixers.

- Marks work over any app (browser, VS Code, desktop), not only Chrome. Multi-monitor and DPI scaling are handled (per-monitor DPI aware).
- `/mark once` from a tool call may open without keyboard focus. If typing doesn't land, click the text box. The hotkey path has focus.
- `-Mode selftest -Dir <dir>` saves a fake mark without UI: use it to check the setup.
- Log: `~/.claude/marks/listener.log`.
