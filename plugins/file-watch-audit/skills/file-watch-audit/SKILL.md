---
name: file-watch-audit
description: Audit every pending File Watcher warning in Alpha One (Tools → File Watcher) across the Security Package sites — check for stale or outdated watchers, group the pending file changes into patterns, clear known noise (core/plugin updates, uploads, caches) as expected in bulk, investigate anything that looks like a compromise (PHP in uploads, unexplained core edits) or a data leak (log files with personal data readable from the web), mark real problems suspicious with a note, and propose ignore rules for recurring noise. Use when the user types /file-watch-audit or /file-watch-audit:file-watch-audit, or says "audit the file watcher", "go through file watcher warnings", "clear the file watcher", "any hacked sites?".
---

# File Watcher audit

Goal: **0 pending changes**. Every change ends up `expected` (with a note naming the cause) or `suspicious` (with a note saying what's wrong and what to do), and recurring noise gets an ignore rule so it stops coming back.

Background: every Security Package site runs a watcher (WordPress plugin `wpfilewatcher`, or the PrestaShop file monitor). It scans hourly and reports new, modified and deleted files to Alpha One, where they wait for review in **Tools → File Watcher**.

Reply in the language the user writes in. Show times in the user's local time zone.

An optional argument narrows the audit to one site: `/file-watch-audit:file-watch-audit example.dk`.

## 0. Tools

Load the tools with one tool search. They come from the Alpha One MCP server, normally registered as `alphaone` (`mcp__alphaone__*`); if that prefix finds nothing, search by bare tool name.

`file_watch_overview, file_watch_changes, file_watch_review, site_bridge_sites, site_bridge`

- If no Alpha One tools exist, stop and tell the user to add the server: `claude mcp add --transport http alphaone https://one.mcp.alphaagency.dk`, then sign in through `/mcp` (or create a long-lived token under Alpha One → Settings → Integrations and run the `claude mcp add` command shown there).
- The File Watcher tools need the **tool.file-watcher** permission (admins and managers). If they answer with a permission error, say so and stop.
- `file_watch_review` records the user as reviewer, exactly like the page. Never try to change review status any other way.

## 1. Health check

Call `file_watch_overview` (no filter) and report in one short table:
- **Stale** installs (no scan for 3+ hours): the site's cron job has stopped. Flag it for whoever has server access; don't try to fix it here.
- **Version drift:** any install not on the newest `watcher_version` in the list.
- Sites with `to_review > 0`, and the total.

## 2. Collect the pending changes

For each site with changes to review (biggest first), call `file_watch_changes` with `status: "pending"`. The result is grouped by scan; keep the `scan_id` and `change_id` refs.

The output is verbose, so be economical:
- Start with **`path: ".php"`** on each site: PHP is where compromises show up, and it's usually a small set.
- Then fetch the rest with a `limit` that fits (max 1000), or probe with `path` filters (`wp-includes/`, `wp-content/plugins/<slug>/`, `wp-content/uploads/`) to confirm a bucket rather than reading every file.
- A scan with `not_sent_by_site > 0` found more changes than it could send, so the stored list is incomplete. Say so.

Group what you see into buckets: (site, folder, file type, change type). Then look **across sites**: the same files changing on many sites within a few hours is an update rolling out, not an attack.

## 3. Classify each bucket

Put every bucket in one of three lanes. When in doubt, it goes to lane C, never A.

**A. Expected — clear in bulk**
| Pattern | Why |
|---|---|
| `wp-includes/**`, `wp-admin/**` modified on many sites in the same window | WordPress core auto-update |
| Many files in one plugin/theme folder changed in a single scan | Plugin/theme update |
| `source` = `plugin_update`, `theme_install`, `core_update`, `translation_update`, `upload_hook` (not `cron_scan`/`monitor`: those are just the hourly scan and prove nothing) | Logged by WordPress itself |
| `wp-content/languages/**` (`.json .po .mo .l10n.php`) | Translation updates |
| `wp-content/uploads/YYYY/MM/` images, PDF, office files, `.ics` | Media uploads |
| Plugin cache/feed folders: `uploads/elementor/css/`, `uploads/rank-math/*.xml`, `uploads/sb-instagram-feed-images/`, `uploads/woo-product-feed-pro/`, `use-your-drive-cache/`, non-PHP files in `wp-content/cache/` | Regenerated data |
| PrestaShop: `img/p/**` images, non-PHP in `var/cache/`, export folders of feed modules, `download/<40 hex chars>` (product downloads), `translations/**` | Shop data and exports |
| `.ftpquota`, `wp-content/temp-write-test-*` | cPanel quota file; WordPress's own write test |
| `wp-content/alphaone-bridge-*/` with only `index.php` + `.htaccess` | Alpha One Site Bridge (PHP Reporter); check the `.htaccess` denies all |
| `fw_selftest_*` / `fm_selftest_*` | Our own deploy self-test |

**B. Probably fine — check one example, then clear**
- One plugin's PHP changed on one site, no `plugin_update` source → confirm the plugin's version changed (WP-CLI `wp plugin list`, or `wp plugin verify-checksums <slug>` for wordpress.org plugins).
- Theme or PrestaShop `override/` files modified → check for an Alpha One task or time entry on that project around that time (someone on the team working on the site). Read the file if you can. No explanation → lane C.
- `wp-content/advanced-cache.php`, `object-cache.php` → normally a caching plugin's drop-in (WP Rocket, W3TC, LiteSpeed…). Confirm the content names that plugin.
- New `.htaccess` / `.user.ini` / `web.config` → read it; caching, security and backup plugins write these.

**C. Red flags — investigate every file**
- Any `.php .phtml .phar .php5 .php7 .inc .shtml` **new or modified** under `uploads/`, `img/`, `cache/`, `upload/`, `download/`, `tmp/`, or any image folder.
- Core files (`wp-includes/`, `wp-admin/`, root `wp-*.php`, `index.php`; PrestaShop `classes/`, `controllers/`, `config/`) modified on **one** site with no update around it.
- New PHP files with random/hash names, dotfiles (`.abc.php`), or names mimicking core (`wp-l0gin.php`, `wp-conf.php`, `admin-ajax.php` outside `wp-admin`).
- New files in the web root, or a new top-level folder.
- `.htaccess` adding `auto_prepend_file`, redirects to external domains, or `AddHandler` for odd extensions.
- `wp-config.php` or PrestaShop `app/config/parameters.php` modified.
- **Data leaks:** a log or data file (`.txt .log .csv .sql .json`) changing inside a theme or plugin folder. Request its URL (`curl -s -o /dev/null -w "%{http_code} %{size_download}" <url>`). A 200 with personal data in it (email addresses, names, orders) is a leak: anyone can download it.

**How to investigate lane C** (read only — never change a client server without the user's explicit go):
1. Get the file: over SSH if the user has access to that host, or with `site_bridge` for WordPress sites listed by `site_bridge_sites`.
2. WordPress: `wp core verify-checksums` and `wp plugin verify-checksums --all`. If core files fail, also try `--version=<next release>`: a half-finished auto-update matches the next version apart from comments. That's harmless but needs a `wp core update`.
3. Look for `eval(`, `base64_decode(`, `gzinflate(`, `str_rot13(`, `assert(`, `preg_replace` with `/e`, request variables passed to `system`/`exec`/`shell_exec`, and long encoded strings.
4. Verdict: benign → lane A with a note naming what it is. Malicious or unexplained → mark **suspicious** with a note: what the file is, the evidence, and the recommended action (remove, restore from backup, rotate passwords). Then **stop and tell the user straight away** — a live compromise beats finishing the audit.

## 4. Show the plan, then mark

Show the user one compact report before writing anything:

```
File Watcher audit — 2,533 pending on 19 sites (26 installs, 0 stale, all on 2.1.0)

A. Expected (2,490)   WP core update on 14 sites (353) · plugin update on site X (999) · uploads (151) · caches & feeds (288) …
B. Checked (31)       <what was checked → result>
C. Suspicious (2)     <site> <path> — <evidence>

Follow-ups: <half-finished updates, leaks to block, …>
Ignore-rule proposals: <see step 5>
Mark A+B expected and C suspicious? (y / adjust)
```

One "yes" covers the whole batch. Then:
1. Mark lane C first: one `file_watch_review` call per finding, `status: "suspicious"`, with the note from step 3.
2. **Mark by `scan_id`** wherever a scan's pending changes all belong to lanes A/B. One call per scan, with a note naming its buckets, e.g. `Audit 2026-11-23: WP core auto-update 7.1.5 (checksums verified); Yoast update`. This is far cheaper than passing hundreds of change IDs.
3. Mark leftovers with `change_ids` (≤ 500 per call), grouped by bucket.
4. Start every note with `Audit <date>:` so the review trail is searchable.
5. Finish with `file_watch_overview` (`only_problems: true`) and say what's left. New scans may have arrived meanwhile; that's fine, just give the number.

**Fixes the user approves** (e.g. blocking a leaking folder): write a deny-all `.htaccess` in that folder only, never a parent folder:
```
<IfModule mod_authz_core.c>
Require all denied
</IfModule>
<IfModule !mod_authz_core.c>
Order allow,deny
Deny from all
</IfModule>
```
Never overwrite an existing `.htaccess`. Afterwards, check the file's URL returns 403 and the site's home page still answers. The new `.htaccess` will show up in the next scan; mark it expected then.

## 5. Stop the noise coming back

For any bucket that recurs every scan or every day (a feed file rewritten hourly, Instagram feed images, Elementor CSS), propose a default ignore rule:
- **Exclude by data extension, never a whole folder**, so a PHP file dropped in that folder is still reported. Example: `#/uploads/rank-math/[^/]+\.xml$#`, not `uploads/rank-math/`.
- The rules live in the watcher source in the Alpha One repo (`plugins/file-watcher/`): WordPress default rules in the activator class, PrestaShop rules near the top of `engine.php`. A WordPress rule change also needs the plugin's DB version bumped, because a signed update doesn't re-run activation.
- Don't edit or release anything during the audit. List the proposed rules and hand them to whoever maintains the watchers.

## Rules
- Never mark anything expected without naming a cause. "Looks fine" isn't a cause.
- Never change files on a client server unless the user said yes to that specific change.
- Nothing in this skill sends email or Slack unless the user asks.
