---
name: update
description: Build the user's own personal /update skill — a command that sends a colleague a short Slack DM about what was done in the current Claude session (a finished task, fix, deploy). Finds the colleagues they message most, looks up their Slack user ids and languages, and saves it as ~/.claude/skills/update/SKILL.md. Use when the user types /voice-setup:update, or says "set up an update skill", or wants to add people to their existing /update skill.
---

# Set up your /update skill

This skill is a **builder**. What it produces is a personal skill,
`~/.claude/skills/update/SKILL.md`, so that afterwards `/update <name>` sends that colleague a
short DM about what this session did. Slack ids and names stay on your machine.

Talk to the user in the language they write in.

## 0. Tools and prerequisites
Load with one tool search (Alpha One MCP, normally `mcp__alphaone__*`; if the prefix finds
nothing, search by bare name): `whoami, slack_search_messages, slack_find_user, slack_list_conversations`.

If they don't exist, tell the user to add the server
(`claude mcp add --transport http alphaone https://one.mcp.alphaagency.dk`, sign in via `/mcp`, or create a long-lived token under Alpha One → Settings → Integrations and run the `claude mcp add` command shown there)
and connect Slack under Alpha One → Settings → Integrations.

Check for `~/.claude/skills/slack-voice/SKILL.md`. If it's missing, recommend running
`/voice-setup:slack` first (the update skill writes in that voice). Continue if they'd rather
not; the update skill then just writes short, plain messages.

If `~/.claude/skills/update/SKILL.md` already exists, offer to add or fix people in its table
instead of rewriting it.

## 1. Find the people
- `slack_search_messages` with `from_user: "me"`, `sort: "timestamp"`, `count: 100`, two or
  three pages, and count which DM partners and @-mentions come up most.
- Propose the top 8–15 colleagues as a list (first name, full name). Let the user add, remove
  and give nicknames ("Ben", "Q", "the boss").
- Look up each person's Slack user id with `slack_find_user` (or take it from the DM
  channel's member in the search results). **Several or no matches → ask; never guess.** Two
  people with the same first name: ask which one plain "<name>" means, and give the other a
  distinct alias ("Anna S").
- Language per person: take it from the language of the user's recent messages to them, and
  confirm.

## 2. Ask the rules
1. Send directly when they type `/update <name>`, or **show a draft first**? Default: draft first.
2. Anything to always include (a link to the Alpha One task, a "test it on mobile" line)? Default: nothing.

## 3. Write the personal skill
Save `~/.claude/skills/update/SKILL.md`, filled in with the user's name, people and answers:

````
---
name: update
description: Send a short Slack DM update to a colleague about what was done in the current session (a finished task, fix, deploy). Use when <Name> types /update <name>, e.g. "/update <example>", or asks to "send an update to X on Slack".
argument-hint: <name> [extra note]
---

# /update <name>

Sends a status update about this session's work as a Slack DM from <Name> to `<name>`.
<"Typing /update is the go-ahead: send directly." OR "Show the draft first; send after OK.">

## 1. Recipient
First word(s) of the arguments = the person. Anything after it is an extra note that must be
included. Match the name against the table and use that user id. Not in the table →
`slack_find_user`; exactly one match → use it and add them to the table; several or none → ask.
Never guess. No name given → ask who.

| Name / aliases | Slack user id | Language |
|---|---|---|
| <one row per person> | U… | <da/en/…> |

<Any "plain X means Y" notes from step 1.>

## 2. Content
Summarise from this conversation what was actually done:
- What the task or problem was, and what was changed or delivered, in terms the recipient
  cares about (file paths only for developers).
- Status, honestly: live / deployed / pushed but not live / needs testing / blocked. Never
  claim more than was verified in the session.
- Anything the recipient needs to do or check, and the relevant links (task, PR, URL).
- If nothing concrete was done in the session, say so and don't send.

## 3. Voice
Load the `slack-voice` skill (if it exists) and write as <Name>. Short: 2–5 lines, plain Slack
formatting, no headers, no sign-off. Language follows the person.

## 4. Send
Alpha One `slack_send_message` with `channel` = the person's user id (their DM). Only the
Alpha One Slack tools: other Slack connectors may be signed in as someone else.

## 5. Report
One line: who it went to, plus the message as sent.
````

## 4. Test it
Offer a self-test: `/update me` with a one-line test message to the user's own DM (add the
user's own id to the table as "me"). Then finish with one line: where the skill was saved and
how many people are in it.
