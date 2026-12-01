---
name: wrap
description: Close out a finished Alpha One task in one step — comment what was done and close it (default, owner unchanged), or hand it on (send to QA, reassign to a named person), plus optionally log time on the right budget, reply to the client and archive the Drag card or email. Use when the user types /wrap or /wrap:wrap, or says "comment on the task and close it", "send back to QA with <name>", "mark it done and log 30 min", "wrap this up".
---

# /wrap [task] [qa | <person>] [<time>] [mail]

Closes the loop on a task after the work is done. Examples:
- `/wrap`: comment and close the task from this session. Owner unchanged.
- `/wrap 45m`: the same, plus log 45 min.
- `/wrap qa anna 30m`: comment, move to QA, assign to Anna, log 30 min.
- `/wrap peter mail`: comment, reassign to Peter (left open), and draft the client reply.

Reply in the language the user writes in.

## 0. Tools
Load these with one tool search. They come from the Alpha One MCP server, normally registered as `alphaone` (`mcp__alphaone__*`). If that prefix finds nothing, search by the bare tool names.

`task_get, task_comment, task_update, time_log, budget_health, resolve`

Add `search_gmail_messages, get_gmail_thread_content, send_gmail_message, drag_read_card, drag_reply_card, drag_move_card, drag_archive_card` only when `mail` is asked for.

If no Alpha One tools exist, stop and tell the user to add the server: `claude mcp add --transport http alphaone https://one.mcp.alphaagency.dk`, then sign in through `/mcp` (or create a long-lived token under Alpha One → Settings → Integrations and run the `claude mcp add` command shown there).

**Timezone:** use `timezone` from `~/.claude/alpha-skills/inbox.json` if that file exists, otherwise the machine's local timezone. Pass it to every tool that takes one.

## 1. Find the task
Use the task named in the arguments, a URL, or the task this session worked on. If none is obvious, ask; don't guess. Run `task_get` to see its status, assignee, budget and whether it recurs.

## 2. Comment
Write a short comment, in the task's language, on what was done: the change, where it lives, and anything the next person must know. Show it to the user in the same message as the plan for step 3, then post it with `task_comment`.

## 3. Status and owner: the default is close, owner unchanged
| Argument | What happens |
|---|---|
| *(nothing)* | Close the task (status Done). Assignee unchanged. |
| `qa` | Move to the QA status instead of closing. Assignee unchanged unless a person is named too. |
| `<person>` | Reassign to that person and leave the task open (for review or follow-up). With `qa`, both. |
| `open` | Comment only: no status or owner change. |

Never move to QA or reassign unless the user asked for it. Resolve people with `resolve` (`kind: person`). First names are ambiguous: if more than one match comes back, ask which one.

**Recurring tasks:** closing one makes `task_update` return `needs_confirmation`. Ask "Turn off recurrence, or close just this occurrence?" and pass `stop_recurring` to match. Don't decide for the user.

`task_update` asks for confirmation when closing or reassigning. The user's `/wrap` is the go-ahead, so pass `confirm: true` once the plan is shown, except for the recurrence question above.

## 4. Time (only if a time is given)
Log it with `time_log` on the task's budget. If the task has no budget, use `budget_health` for the client and pick the Ad-Hoc budget, or the budget the user names. Short description in the task's language, `date: today`, the timezone from step 0. If the budget is a voucher, report what is left on it.

## 5. Client mail and Drag (only with `mail`)
Find the client's original thread and reply in it. A new mail with "Re:" in the subject does not thread.
- **Draft in the chat** first: From, To, Cc, subject, body. Send only after the user approves.
- **No sign-off or signature** in the body. Gmail adds the signature.
- **Check the recipient** against the thread; don't address from a first name alone.
- A Drag card that lives in someone else's mailbox: read it with `drag_read_card` and reply with `drag_reply_card`, not `send_gmail_message`.
- Use only the Alpha One mail and Drag tools. Other Gmail connectors may be signed in to a different account.

Afterwards, archive the Drag card if the issue is resolved; otherwise move it to the board's waiting column.

## 6. Report
One line, for example: "Commented, closed #1234, logged 30 min on Example Client – Ad-Hoc (4.5 h left)." Take the numbers from what the tools returned.
