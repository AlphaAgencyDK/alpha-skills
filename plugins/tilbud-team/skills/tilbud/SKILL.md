---
name: tilbud
description: Make an Alpha Agency offer the way Jakob does — from an AlphaOne task, lead, client or meeting: gather notes and transcripts, ask the seller the open questions, estimate from similar past projects (estimate cards), the estimation guide, the Modulkatalog and the integration register, draft the tilbud as .md, send it for review (Q, or Casper/Rasmus while Q is away), then generate the tilbud + kravspecifikation PDFs and the mockup and post everything on the task. Use when someone types /tilbud or /tilbud-team:tilbud, or says "lav et tilbud (på … ud fra mødet)", "lav et prisoverslag", "lav en mockup til …", "make an offer/estimate/mockup for <client>", "hvad skal det koste", "estimate this". (Plain look-ups in past offers, like "hvad kostede det sidst vi lavede X", are answered with the estimates_* tools directly, without this whole flow.)
---

# /tilbud <AlphaOne task URL | lead | client | meeting>

You are helping a colleague (Erik, Vilda, Q, Rasmus or Casper) make an offer that Alpha Agency can stand behind. The hard part is the estimate: it must be grounded in what similar projects actually cost us, not in generic agency hours. Reply in the language the user writes in (usually Danish).

## 0. Setup
The knowledge lives in the private **estimates archive**, read through the Alpha One MCP: `estimates_list`, `estimates_search`, `estimates_get` (and `estimates_save` to add a card). Paths below are archive paths:
- `proposal-defaults.md`: the rules. **Read it first** and follow it from the first number you write.
- `estimation-guide.md`: how we estimate and what moves an estimate up or down. **Read it before estimating.**
- `integrations.md`: integration tiers and how to check API access. The register itself is in Alpha One: `integration_lookup`.
- `clients/INDEX.md`: one row per past offer. `clients/<slug>/estimate-card.md`: one card per past offer (scope, hours by line, reuse, drivers, integrations, outcome), next to the cleaned `tilbud-draft.md` and `kravspec-draft.md`.
- `reference/hvad-er-alphacrm.md` and `reference/alphaone-feature-reference.md`: what already exists.

If `estimates_*` answers `not_configured` or `github_auth`, tell the user to ask an admin (Jakob, Rasmus or Casper) to fix the GitHub token in Alpha One Settings → API Credentials. Don't estimate without the guide and the cards.

Tools (load with one tool search):
- Alpha One MCP (`mcp__alphaone__*`): `estimates_list, estimates_search, estimates_get, estimates_save, integration_lookup, integration_upsert, whoami, resolve, get, query, task_get, task_attachments, task_attachment_read, task_comment, task_attachment_upload_start, meeting_notes_list, meeting_notes_get, sales_meetings_list, module_catalog, proposals_overview, lead_comment, get_drive_file_content`.
- AlphaMCP (`mcp__AlphaMCP__*`): `draft_tilbud, generate_tilbud, draft_kravspecifikation, generate_kravspecifikation, mockup_create, mockup_publish`.

If Alpha One is missing: `claude mcp add --transport http alphaone https://one.mcp.alphaagency.dk`, then sign in through `/mcp`. If AlphaMCP is missing: `claude mcp add --transport http AlphaMCP https://mcp.alphaagency.dk/mcp -s user`, then restart VS Code. Without them, stop after the estimate (step 4) and say what was skipped.

**Work folder:** make or use a folder for this client (e.g. `Documents/tilbud/<client>`), and save every generated file there. Before writing anything, confirm the current folder belongs to this client.

## 1. Gather (in parallel, without asking)
- `task_get` on the task, then `task_attachment_read` for each summary, transcript or brief attached.
- Meetings: `meeting_notes_list` (search the client name), then `meeting_notes_get` with `include_transcript: true` for the relevant ones; use `transcript_search` for topics the summary only mentions in passing.
- The lead/client in Alpha One (`resolve`, then `get`), earlier proposals (`proposals_overview`). **Note the lead id** for step 6.
- If the task says "like we did for <client>", read that client's card and drafts in `clients/<slug>/` (`estimates_get`).

## 2. Find similar past projects
Start with `estimates_get clients/INDEX.md` (one row per past offer: type, hours, price, status, integrations), then `estimates_search` within `clients` for the type, trade, modules and integrations this client wants (search Danish and English words, e.g. "booking", "VVS", "e-conomic"). Pick the **2–3 closest** cards and read them fully, including "What moved the estimate". Tell the user which ones you picked and why, in one line each. Prefer cards with raw hours (after 2026-10-28) and signed outcomes.

## 3. Ask the open questions
Show a tight summary first: what we know, what's decided, and the open questions that change scope or price, ordered so dependencies come first.

Then ask **one question at a time**, each with your recommended answer so the seller can just say yes. Answer from the sources yourself when you can. "Ved ikke" puts the question on a client question list. Stop when nothing open would change the price.

**Integrations:** for every third-party system, look it up with `integration_lookup` and use its tier A/B/C. If it's not in the register, it's tier C until someone has checked the vendor's API docs — check them now if they're public, and say what you found.

## 4. Estimate
**Estimate AI-first.** We build with Claude Code, so a line takes a fraction of classic agency hours. Write raw AI-first hours, never a 1.5× buffer, contingency or "to be safe" hours (only if Rasmus or Casper ask for one). Cards from before 2026-10-28 are often buffered ×1.5: use their raw figure, not the buffered one, when you borrow from them.

Write `internal-estimate.md` in the work folder:
- **Similar projects used**: the 2–3 cards and which lines you borrowed.
- **Reuse map**: what exists (built modules, AlphaCRM base, AlphaOne features) and where.
- **Interne timer (menneske-timer)**: raw hours per line, split base / add-ons / non-billable. For each line: hours, the card or catalogue module it's based on, and the adjustment (e.g. "Leki Uniconta two-way 18 h → 12 h: one-way only").
- **Drivers**: what makes this project bigger or smaller than the cards (use the driver list in `estimation-guide.md`).
- **Integrations**: system, tier, what we do with it.
- **Risks and open questions**.

Check every line against `module_catalog` (raw prices). If your line is far outside the catalogue range, say why, or adjust. Show the user the totals and the lines, and let them adjust in chat.

## 5. Draft and review (mandatory)
Call `draft_tilbud` with the agreed figures (exactly as written, no multiplier), with every integration in `integration_conditions`. Save the `.md`. Then **stop for review**:
- **Who reviews:** Q normally. While Q is away (Christmas 2026), Casper or Rasmus. Ask the user which one if it isn't clear; never the person who made the offer.
- Upload `internal-estimate.md` and the draft to the Alpha One task (`task_attachment_upload_start`), and draft a short task comment asking the reviewer to check it: they just tell Claude "tjek tilbuddet på opgave <nr>". Write the comment so a non-technical reviewer can act on it: the price, what is included, the 2–3 past offers it is based on, and anything you were unsure about. Show the comment first; post it only when the user says so.
- Do not generate PDFs or send anything to the client before the reviewer has said OK.

## 6. Generate (after the review OK)
- `generate_tilbud` from the approved figures, `generate_kravspecifikation`.
- The mockup via `mockup_create` and `mockup_publish` (normal mockup pipeline, not a full prototype). Find the client's logo and colours yourself. Mockup text is Danish. For a standalone custom app (not AlphaCRM): remove the "Baseline" nav and footer and set `baselineNavMin: 0`; give wide tables full width.
- On the final `mockup_publish`, pass `lead: "<lead id>"` so the mockup lands on the lead's Offers card.
- **Publish only through `mockup_publish`. Never git, gh, a clone or a script of your own**, even if they happen to work on this machine: the user has no GitHub access, and a mockup pushed any other way can't be maintained by the next person. `mockup_create` returns ~50 KB, so it often arrives as a saved file: read that file, that is normal.
- Stage the screens in a few `stage=True` calls, then publish once (see the tool description). The smoke checks gate every publish, so a first publish that fails is normal, not a crash: read the `failures` list, fix exactly those files, and publish again. Explain each failure to the user in plain words.
- Still failing after three rounds, or an error that isn't a check (token, repo, timeout): stop. Send the tilbud and kravspec without the mockup, tell the user the mockup is on hold, and put the exact error in a task comment for Jakob (back in January). The offer never waits for the mockup.
- If you republish a PDF, give it a new filename (`-v2`): the old one stays cached for 4 h.

## 7. Close the loop
- Comment on the task with links to tilbud, kravspec and mockup, plus a two-line summary (price, scope). Show it first.
- Write `estimate-card.md` for this offer in the work folder, using the archive's `card-template.md`, and attach it to the task. Once the offer is sent, save it with `estimates_save` as a new file `clients/<slug>/estimate-card.md` (cleaned: no keys, no personal phone numbers, no remarks about people); `/tilbud-team:tilbud-review` completes the archiving.
- Report: files saved, mockup URL, price, and anything left open.

## Never
- Never send mail or Slack to the client or a colleague without the user's explicit OK on that exact text.
- Never put hours per line or a total hour figure in client documents.
- Never price a tier C integration as a fixed line.
- Never add instalments unless Rasmus or Casper agreed them for this client.
