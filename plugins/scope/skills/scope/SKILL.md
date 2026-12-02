---
name: scope
description: Turn sales-meeting notes into a clear project scope before anyone gives an estimate. Reads the notes (pasted text, a file, a Fireflies meeting, a lead, a Drive doc or a Slack thread), lists what the client asked for, checks it against the Modulkatalog, flags what is too vague to estimate ("they want inventory and WhatsApp"), then explores the open points with the seller one question at a time and ends with a scope brief plus a question list for the client. Use when the user types /scope or /scope:scope, or says "here are my meeting notes", "what do I need to ask the client", "help me scope this", "can we estimate this", "what should this cost".
---

# /scope [notes | file | client | lead | meeting]

Goal: the seller leaves with (1) a short scope that a developer can estimate from, and (2) the questions the client still has to answer. A wish like "they want inventory management and WhatsApp" is not something anyone can price: it can be 10 hours or 100+. This skill turns that kind of wish into concrete, answerable questions.

Examples:
- `/scope` then paste the notes.
- `/scope notes/meeting-vvs.md`: a file.
- `/scope <client name>`: find the client's latest Fireflies meeting, lead and sales meeting.
- `/scope https://...slack.com/archives/...`: notes or a colleague's question in Slack.

Reply in the language the user writes in (usually Danish). Talk like a colleague, not a consultant: short, concrete, no jargon the client wouldn't use.

## Ground rules
- **Never send anything on your own.** No Slack messages, no mails, no lead comments, unless the user says so for that specific item after seeing it.
- **Don't invent prices or hours.** Prices come only from `module_catalog` (a meeting guide, not a commitment). Anything not in the catalogue gets a size band (S/M/L) and "needs an estimate from development", never a made-up number.
- **Don't promise integrations before access is confirmed.** Many systems only open their API through a paid partner programme, or not at all. Mark every third-party integration "access unconfirmed" until someone has checked with the vendor.
- **Ask, don't assume.** If the notes don't say it, it goes on the question list. Don't fill gaps with what is "typical".

## 0. Tools
Load these with one tool search. They come from the Alpha One MCP server, normally registered as `alphaone` (`mcp__alphaone__*`). If that prefix finds nothing, search by the bare tool names.

`whoami, resolve, get, query, meeting_notes_list, meeting_notes_get, sales_meetings_list, module_catalog`

Load `get_drive_file_content`, `slack_read_thread` or `lead_comment` only when a Drive link, Slack link or lead post is involved.

If no Alpha One tools exist, the skill still works on pasted notes or a file; say that the catalogue check and Fireflies lookup are skipped, and how to add the server: `claude mcp add --transport http alphaone https://one.mcp.alphaagency.dk`, then sign in through `/mcp`. `module_catalog` is for sales roles; if it is refused, carry on without prices.

## 1. Get the notes
Use whatever the user gave:
- **Pasted text or a file**: read all of it.
- **A client or lead name**: `resolve` it, then `meeting_notes_list` (search the client name, newest first) and `sales_meetings_list` with the lead. Show what you found (date, title) and ask which meeting(s) to use if there is more than one. Read with `meeting_notes_get`; pull `transcript_search` for topics the summary only mentions in passing (e.g. "lager", "WhatsApp", "firma").
- **A Slack link**: `slack_read_thread`, plus earlier messages in the conversation if the thread refers back.
- **A Drive link**: `get_drive_file_content`.
- **Nothing**: ask the user to paste the notes or name the client. Don't guess.

## 2. Extract
Read everything once and fill these slots. Quote the notes where it matters; don't retell the meeting.
- **Client**: company, trade, size (employees, vans, locations), who was in the meeting and who decides.
- **Pain**: what is slow, manual or broken today. This is what the solution is measured against.
- **Wishes**: every capability the client mentioned, however loosely. One line each, in the client's own words.
- **Current systems**: what they use today (accounting, order system, webshop, phone, mail, supplier portals), and what must stay.
- **Companies and users**: how many companies, departments or brands, how many users and roles.
- **Signals**: budget hints, deadline, what excited or worried them, what was promised (demo, follow-up, price).

## 3. Check each wish
For every wish:
1. Search `module_catalog` (`search` with a Danish and an English keyword; `include_references: true` when it matches). Note:
   - `built: true` → exists already, mostly setup and tailoring.
   - a matching module → its price range and what past references included. Use the with-markup range, which is what the Modulkatalog page shows by default, unless the seller says they work with raw prices. Name which one you used, and never put both side by side in anything meant for the client.
   - no match → **not in the catalogue**: size band only, needs a developer estimate.
2. Rate how clear the wish is:
   - **Clear**: a developer could estimate it from what we know.
   - **Vague**: the area is known, the content is not ("lagerstyring").
   - **Unknown**: mentioned without any detail, or it is unclear whether they even need it.
3. Flag **external dependencies**: third-party APIs (access unconfirmed, partner fees), per-message or per-user costs paid to someone else (WhatsApp/Meta, SMS, payment providers), and data migration from an old system.

Use [references/question-bank.md](references/question-bank.md) for the questions that usually decide the size of common modules (inventory, WhatsApp/SMS, multiple companies, integrations, booking, app, quotes/orders, data migration). Pick the ones that matter for this client; don't paste the whole list.

## 4. Show the picture
One compact overview, before any questions:

**Det ved vi** (client, pain, current systems: a few lines)

| Ønske | Status | Katalog | Afklaring |
|---|---|---|---|
| Lagerstyring | Vague | Not in catalogue | 5 open questions |
| WhatsApp | Vague | <module> 10.000–14.000 kr | 3 open questions, Meta cost |
| Flere firmaer | Unknown | — | How are they related? |

Then: **external dependencies** (one line each) and **what decides the size** (the 2-3 questions whose answers move the price most).

## 5. Explore with the seller
Walk the open points one at a time, biggest size driver first. For each:
- Ask one question, with your recommendation or the most likely answer, so the seller can just say yes.
- If the notes already answer it, say so and move on.
- The seller can answer, say "ved ikke", or "skip". "Ved ikke" puts the question on the client list (step 6). Don't push the seller to guess on the client's behalf.
- When an answer changes the picture (a new wish, a wish dropped, a module now matches the catalogue), say so in one line.

Stop when every wish is either clear or on the client list. The seller can say "færdig" at any time; then go straight to step 6.

## 6. Output
Give all three in the chat, then ask what to save or send.

**a. Scope brief** (for whoever estimates):
- Client and context, one paragraph.
- Pain and goal.
- Scope per module: what is in, what is explicitly out or later, and its status (exists / catalogue / needs estimate) with size band S/M/L.
- Catalogue price ranges where a module matched, marked "vejledende, fra modulkatalog".
- External dependencies and costs the client pays to others.
- Open questions still with the client.
- Decisions made in this session.

**b. Questions for the client**: grouped by module, in plain language the client understands, no internal terms or prices. Written so it can go straight into a mail or be used as a call script.

**c. Next step**: one line, e.g. "Send the questions to the client, then hand the brief to development for an estimate" or "Clear enough to estimate now".

Then offer, and do only what the user picks:
- Save the brief as `scope-<client>.md` in the current folder.
- Post the brief as a comment on the lead (`lead_comment`, show it first).
- Draft the client mail in the chat (subject + body, no signature; the user sends it).
- Draft a Slack message to a developer or manager asking for an estimate (show it; send only on an explicit "send").
