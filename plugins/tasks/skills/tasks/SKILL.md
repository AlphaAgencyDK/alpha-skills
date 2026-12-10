---
name: tasks
description: Triage the user's open Alpha One tasks in one queue — clear stale and done tasks in bulk, then walk the rest one task at a time (priority tasks with no date first, then overdue, high priority before low within each group) with a one-word action per task: do it now, reschedule, reassign, comment, close, log time. Use when the user types /tasks or /tasks:tasks, or says "go through my tasks", "what's on my plate", "what's overdue", "clean up my tasks", "next task".
---

# /tasks [overdue | today | week | <project> | <person>]

Goal: every open task either has a real next date and owner, or is closed. The user answers each one in a word or two ("close", "friday", "give to Anna", "do it", "next"), and this skill does the bookkeeping.

Examples:
- `/tasks`: all of your open tasks.
- `/tasks overdue`: only tasks past their due date.
- `/tasks week`: due on or before Sunday this week.
- `/tasks <project>`: your open tasks on that project.
- `/tasks <person>`: someone else's open tasks (for a check-in); same flow, but never close or reassign without the user saying so.

Reply in the language the user writes in.

## 0. Tools and timezone
Load these with one tool search. They come from the Alpha One MCP server, normally registered as `alphaone` (`mcp__alphaone__*`). If that prefix finds nothing, search by the bare tool names.

`whoami, resolve, tasks_list, task_get, task_update, task_comment, task_todo_toggle, time_log, budget_health`

If no Alpha One tools exist, stop and tell the user to add the server: `claude mcp add --transport http alphaone https://one.mcp.alphaagency.dk`, then sign in through `/mcp` (or create a long-lived token under Alpha One → Settings → Integrations and run the `claude mcp add` command shown there).

**Timezone:** use `timezone` from `~/.claude/alpha-skills/inbox.json` if that file exists, otherwise the machine's local timezone. Compute "today", "overdue" and "this week" in it, and pass it to every tool that takes one.

## 1. Gather
- `tasks_list` with `assignee: "me"` (or the named person / `project`), `limit: 200`. Use `due_before` for `overdue` / `today` / `week`. The parameter for a title search is `search`, not `query`: an unknown parameter is ignored and returns the unfiltered list, which looks like a result.
- `tasks_list` cannot page. If it returns exactly the limit, say so and narrow by project or date rather than presenting a partial list as complete.

Then show a compact overview, one line per task: `#number · priority · project · title · status · due (or "no date") · last activity`.
Groups in this order: **Priority, no due date**, **Overdue**, **Due this week**, **Later**, **No due date**. Give the count per group up top.

**Priority.** Alpha One task priority runs Low < Normal < Medium < High; Normal is the default every task gets (a null also means Normal). `tasks_list` returns it in the `priority` field.
- **Priority, no due date** holds the tasks with no due date and priority Medium or High. They go at the very top: someone flagged them, but nothing dates them, so they never come up on their own. Low and Normal tasks without a date stay in **No due date**.
- Inside every group, sort by priority (High, Medium, Normal, Low), then by due date (oldest first).

## 2. Clear the noise (one confirmation)
Propose one list of tasks that look finished or dead, with a one-line reason each, and close them all on a single yes:
- All todos ticked, or the last comment says it's done / delivered / approved.
- Overdue by more than 30 days with no comment, time or status change in that time.
- Duplicates of another open task (same project, near-identical title).

**Read before proposing.** Fetch these with `tasks_list` `detail: "full"` (one call, capped at 50) rather than looping `task_get`, and base the reason on the actual comments and todos, never the title alone.

Closing: `task_update` with `status: "Done"` and `confirm: true` (the run is the go-ahead once the list is shown and the user said yes). **Recurring tasks**: closing returns `needs_confirmation`; leave them out of the bulk close and ask in step 3 ("turn off recurrence, or close just this occurrence?"), then pass `stop_recurring`.

Anything you're unsure about stays open and goes into step 3.

## 3. Walk the rest, one at a time
In the overview order: priority tasks without a date first, then overdue, then this week, then the rest; inside each group High before Medium before Normal before Low, then oldest due date first. Before showing a task, read it with `task_get` (description, todos, latest comments, budget, recurrence). Never summarise a task from its title.

For each task show four lines:
1. `#number · title`: project / client, status, due date (and how overdue).
2. **What it is**: one sentence from the description.
3. **Where it stands**: last comment (who, when, one line), todos done/total, time logged vs estimate.
4. **The ball**: who has to act next and why. If the last comment asks the client or a colleague something that's still unanswered, the ball is theirs; say so and suggest a nudge or a new date rather than "do it".

Then one recommended action, chosen from:
| The user says | What happens |
|---|---|
| `do it` / `start` | Status In progress, then actually do the work in this session (code, mail, research). Afterwards offer to wrap it up (comment, close, log time). |
| `<date>` / `friday` / `next week` | `task_update` `due_date` (relative dates in the timezone). If the task only needs a planned day, use `working_date` and leave the deadline. |
| `give to <person>` | `resolve` the person (ask if several match), then `task_update` `assignee` + `confirm: true`, plus a short handover comment (what's left, where things are). |
| `high` / `medium` / `normal` / `low` | `task_update` `priority` (`High`, `Medium`, `Normal`, `Low`). A flagged task with no date: suggest a date too. |
| `comment <text>` | `task_comment`, in the task's language. |
| `close` | Short comment on what was done, then close. Ask about recurrence if it recurs. |
| `log <time>` | `time_log` on the task's budget; no budget → `budget_health` for the client, Ad-Hoc budget. Short description, `date: today`. |
| `nudge` | Draft the chase in chat (Slack or mail, depending on who holds the ball). If the user has a `slack-voice` skill, load it before a Slack draft. Send only on approval. |
| `next` / `skip` | Leave it untouched. |

Combine freely: "friday + comment waiting on the client" is one turn. Show what you're about to change in one line, then do it. Move on when the action is done.

## 4. Close out
One line: closed N, rescheduled N, reassigned N, time logged per budget, and what's still overdue (if anything). Take N from what the tools returned, not from your own list.

## Rules
- Never close, reassign or change a due date the user didn't ask for (the bulk list in step 2 is the one exception, and only after their yes).
- Never create new tasks unless asked; if a task should be split, suggest it.
- For someone else's tasks (`/tasks <person>`), suggest only; every write needs the user's explicit word.
