---
name: issues
description: Review every open issue in the Alpha One issue tracker (the in-app "Report an issue" widget) — read each issue with its screenshot and comments, check whether it is already fixed, find the cause of bugs in the code and plan the fix, and walk feature suggestions with the user one at a time (good, bad, estimate, recommendation) so they decide build / smaller version / park / decline. Ends with one fix plan; executes it and resolves issues (which notifies the reporter) only on the user's go. Use when the user types /issues or /issues:issues, or says "go through the issues", "what's in the issue tracker", "review the bug reports", "plan fixes for the issues".
---

# /issues [bugs | features | <issue title or id>]

Goal: every open issue in Alpha One ends the run with a decision — a planned fix, a yes/no on a feature, or a resolve/close — and the user gets one plan they can say "go" to.

Examples:
- `/issues`: all open and in-progress issues.
- `/issues bugs`: only the ones that turn out to be bugs.
- `/issues features`: only the suggestions and feature requests.
- `/issues <title or id>`: one issue, full depth.

Reply in the language the user writes in.

## 0. Setup
**Tools.** Load these with one tool search. They come from the Alpha One MCP server, normally registered as `alphaone` (`mcp__alphaone__*`). If that prefix finds nothing, search by the bare tool names.

`whoami, query, get, issue_comment, issue_update, AskUserQuestion`

If no Alpha One tools exist, stop and tell the user to add the server: `claude mcp add --transport http alphaone https://one.mcp.alphaagency.dk`, then sign in through `/mcp`.

**Permissions.** Anyone can read and comment on issues; only admins can change an issue's status or type (`issue_update`). A non-admin can still run steps 1–5 and the fixes; at the end, hand the resolve list to an admin.

**The code.** Investigating bugs needs a local checkout of the Alpha One repo (`AlphaAgencyDK/alphaone`). Read its path from `~/.claude/alpha-skills/issues.json` (`{"repo": "<path>"}`). If the file doesn't exist, ask once, check that the folder holds `src/App.tsx` and `supabase/functions/`, and save it. Without a checkout, do steps 1, 2 (comments only), 4 and 5, and mark every bug's cause "not investigated".

The repo's `CLAUDE.md` is the authority for how to build, commit and deploy. Read it before step 6.

**Timezone:** use `timezone` from `~/.claude/alpha-skills/inbox.json` if that file exists, otherwise the machine's local timezone.

## 1. Gather
- `query` `resource: "issues"`, `filters: {status: {in: ["open","in_progress"]}}`, `limit: 100`. Page with `offset` while `has_more` is true.
- For each issue: `query` `resource: "issue_comments"`, `filters: {issue_id: <id>}` (the whole thread), and `get` `resource: "issues"` with the id for `screenshot_path` and `attachment_paths`.
- The issue **title is the whole report**; there is no description field. Read it together with `page_url` (the screen it was reported from) and the comments.
- **Look at the screenshot for every bug and for any issue whose text is vague** ("this issue", "it", "the list"). Screenshots often change the diagnosis completely: a "slow page" turns out to be a crash screen with an error message, a "vibrating list" turns out to be a dropdown. The `issue-screenshots` storage bucket is public. Take the Supabase URL from `VITE_SUPABASE_URL` in the repo's `.env` and download:
  `curl -s -o "<temp dir>/issue-<id>.png" "<VITE_SUPABASE_URL>/storage/v1/object/public/issue-screenshots/<screenshot_path>"`
  Same pattern for each entry in `attachment_paths`. Save to a temp folder, never into the repo, and open one image at a time (they are often full-screen captures). If the URL answers 400/403/404, the bucket has been made private: open `https://one.alphaagency.dk/issues/<id>` in a browser instead.

**Classify by content, not by the `type` field.** `type` is free text and unreliable: values like `feature` or `Feature request` exist next to `bug` / `critical` / `suggestion`, and real bugs get filed as suggestions. Sort every issue into one of:
- **Bug**: something that exists behaves wrongly.
- **Feature**: asks for something new or changed behaviour.
- **Estimate request**: asks for an outline or estimate. The deliverable is a short written estimate, not code.
- **Not Alpha One**: belongs to another product or a client site. Name where it belongs.

Note mislabelled types and offer to correct them in step 5 (`issue_update` `type`: `critical`, `suggestion` or `bug`; other values fall out of the tracker's filters).

Show a compact overview first, one line per issue, grouped Bugs / Features / Estimate requests / Not Alpha One:
`short title · reporter · age · page · comments N · status`

## 2. Already fixed?
Before investigating, check whether the work has already happened:
- `git log --since=<created_at> --oneline` in the repo, grepped for the issue's keywords (feature name, page, table, MCP tool). A commit with a similar name may fix a *different* problem: read the diff.
- The comments (someone may have answered "fixed" without resolving).
- If a commit fixes it, check it is **live**, not only pushed: for frontend, find the current bundle (`curl -s https://one.alphaagency.dk/ | grep -o 'assets/index-[^"]*\.js'`) and grep it for a string unique to the change; for backend, call the tool or function the way the reporter did. Unknown counts as not live.

Fixed and live → propose resolving (step 5). Fixed but not live → the plan item is "deploy", not "fix".

## 3. Bugs: investigate and plan (no code changes yet)
Find the cause in the code before planning anything:
- Start from `page_url` → the route in `src/App.tsx` → the page and its components. For MCP bugs, start in `supabase/functions/mcp-oauth/`.
- With more than 3 bugs, investigate them in parallel, one subagent per bug, each briefed with the issue text, page_url, comments, what the screenshot shows, and the starting files. Read the key lines yourself before putting a cause in the plan: a subagent's guess is not a root cause. If the screenshot contradicts its premise, send it back with the correction.
- For MCP bugs, the user's own recent calls are in `my_mcp_usage`; the reporter's exact call (which parameters their Claude sent) is what settles it, so ask an admin for the request log if it isn't yours.
- If the cause can't be found from the code, say so and name what would settle it: repro steps, the console error text, the boot/crash log (`client_boot_reports`, admin-only), or a question to the reporter.

Per bug, write:
- **Cause**: one or two sentences, with `file:line` links.
- **Fix**: what changes, in which files; whether it needs a database migration, an edge-function deploy, a frontend publish.
- **Size**: raw hours for an AI-assisted developer who knows the repo, no buffers. **Risk**: what else uses that code. **Severity**: data loss > blocks work > annoying > cosmetic.

Order by severity, then size. Data loss ("it deletes my notes") goes to the top whatever its label.

## 4. Features: review each one with the user
Walk them one at a time, oldest first, estimate requests included. For each:
1. **Ask**: what is wanted, by whom, from which screen; quote the reporter when short.
2. **What exists**: does Alpha One (or another tool, or an MCP tool) already do this or most of it? Check the code. Don't propose building something that exists; say where it is, and if it is live, it goes on the resolve list instead.
3. **Good**: who gains what, how often (one person once a month vs. the whole sales team daily).
4. **Bad**: build size, running cost (SMS fees, API licences, credits), maintenance, security and permission impact (follow the security rules in the repo's `CLAUDE.md` for new tables and functions), UX clutter, overlap with other tools.
5. **Estimate**: raw hours, plus running cost per month or year where there is one.
6. **Recommendation**: *build*, *build a smaller version* (say which part), *park* (say what would change the answer), or *decline* (say why), with one sentence of reasoning. Give a real opinion.

Then ask with AskUserQuestion: Build / Smaller version / Park / Decline, recommended option first, marked "(Recommended)". The user may answer with something else entirely ("leave it", "post it in channel X instead"): follow what they actually say. One feature per question, never a batch: the answer to one often changes the next.

Estimate requests: the answer decides whether you write the estimate (a short .md with scope, hours, running costs and options, in the requester's language). Send nothing to the requester without the user's approval.

## 5. The plan
Write one plan to `docs/issues/plan-YYYY-MM-DD.md` in the repo (don't commit it unless asked), and show a summary in chat:

| # | Issue | Kind | Decision | Fix / scope | Size | Needs |
|---|---|---|---|---|---|---|

Followed by:
- **Resolve now** (already fixed and live), with the comment for each.
- **Close** (declined features, not-Alpha-One issues), with the reply for each.
- **Type corrections**.
- **Prerequisites** that only a person can do (inviting a bot to a private channel, adding a secret).
- **Execution order**: data-loss bugs first, then bugs that block work, then accepted features smallest first. Batch work that ships the same way: one frontend publish, one edge-function deploy for all functions.

Ask: "Go on all, pick numbers, or adjust?"

## 6. Execute (only on the user's go)
For each approved item, in plan order:
1. `issue_update` `status: "in_progress"` when work starts (notifies the reporter in-app).
2. Fix it the way the repo's `CLAUDE.md` says: stage by explicit path, run the real build, push, run migrations and deploy functions the documented way, and check that the deployed version contains the change before calling anything done.
3. Only once it is **live and checked**: `issue_comment` with a short note on what changed and how to see it ("reload the page once to get the new version"), in the reporter's language, then `issue_update` `status: "resolved"`. Resolving also DMs the reporter on Slack, so it must be true. If the user tells you to resolve before it can be checked, do it, and say in the comment what will confirm it.

Closing declined features: `issue_comment` with the reason (kind, short, the user's reasoning), then `issue_update` `status: "closed"`. Parked items stay `open` unless the user says close.

## 7. Close out
One line: resolved N, closed N, in progress N, still open N, and what's left on the plan. Take N from what the tools returned.

## Rules
- Steps 1–5 change nothing: no code, no comments, no status changes. Writes start at step 6, and only for what the user approved.
- Never mark an issue resolved before the fix is live and checked, unless the user explicitly says to.
- Every `issue_comment` and `issue_update` notifies the reporter. Use these tools, never direct database writes on `issues`, so the notification goes out.
- Reporters are colleagues: plain words in comments, no file paths or internal jargon.
- Don't create Alpha One tasks for issues unless asked; the issue itself is the record.
