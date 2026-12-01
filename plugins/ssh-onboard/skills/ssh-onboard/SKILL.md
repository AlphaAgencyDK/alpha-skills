---
name: ssh-onboard
description: Give Claude SSH access to a client's hosting account — check whether a key already exists, generate a per-client *_claude key, hand the user the public key for cPanel, write the ~/.ssh/config alias with the right host and port for the provider, test the login, record it in the user's SSH-hosts list, and optionally install the AlphaOne PHP Reporter plugin. Use when the user types /ssh-onboard <domain>, or says "make an ssh key for <site>", "do I have ssh access to <client>", "set up SSH for <site>", "generate a SSH key I can add via cPanel".
---

# /ssh-onboard <domain or client>

The user's own list of SSH aliases lives in `~/.claude/alpha-skills/ssh-hosts.md`. Create it
(with the table header below) the first time you need it.

```
| Alias | Domain | Host | Port | User | Stack | Notes |
|---|---|---|---|---|---|---|
```

## 1. Check what already exists
Look before generating anything:
- `~/.claude/alpha-skills/ssh-hosts.md`
- `grep -i <name> ~/.ssh/config`
- `ls ~/.ssh | grep -i <name>`

If an alias exists, test it straight away (step 4) and stop if it works. Never overwrite an
existing key file or config block: show it and ask first.

## 2. Generate the key
Alias = the domain without TLD or dots, lowercase (`example-shop.dk` → `exampleshop`; add the
TLD, e.g. `exampleshop-com`, when one client has several domains).
```
ssh-keygen -t ed25519 -N "" -C "<alias>_claude" -f ~/.ssh/<alias>_claude
cat ~/.ssh/<alias>_claude.pub
```
On Windows, run this in Git Bash or PowerShell; `~/.ssh` is `C:\Users\<you>\.ssh`.

Give the user the **public** key (`.pub`) in a code block to paste into cPanel → SSH Access →
Import Key, then **Authorize** it. Never print or share the private key. Ask for the cPanel
username and server hostname if you can't infer them (they are in the hosting welcome email or
in cPanel's sidebar).

## 3. Write the config alias
Append to `~/.ssh/config` (create it if missing, leave other entries alone):
```
Host <alias>
  HostName <host>
  User <user>
  Port <port>
  IdentityFile ~/.ssh/<alias>_claude
  IdentitiesOnly yes
```
Add `AddressFamily inet` if IPv6 is unreachable from this machine (the connection hangs or
fails on an IPv6 address).

Provider patterns seen so far:

| Provider | Host | Port | User |
|---|---|---|---|
| AzeHosting | `pro01.azehosting.net` / `vip02.azehosting.net` | **33** | cPanel user |
| Hosting4Real / shared-infra | `nlcp0N.hosting4real.net` / `nlcp01.shared-infra.net` | **831** | cPanel user, often truncated to 8 characters |
| Simply.com | `ssh.simply.com` | 22 | the domain itself; **Simply truncates long ones** (e.g. `averylongshopname.dk` → `averylongshopna.dk`) |
| SiteGround | `ssh.<domain>` | 18765 | from Site Tools → SSH Keys Manager |

If a port fails, try 22, then the provider's default, before asking. Some accounts are
SFTP-only; note that if a shell is refused.

## 4. Test it
```
ssh -o BatchMode=yes -o ConnectTimeout=15 <alias> 'echo OK; whoami; pwd; ls'
```
Then identify the stack:
- the CMS in the web root (`public_html` or similar): PrestaShop has `app/config/parameters.php`,
  WordPress has `wp-config.php`; note its version
- CLI PHP version (`php -v`; on cPanel, also look in `/opt/cpanel/ea-php*/root/usr/bin/php`)
- whether it is a multistore / multisite

Read DB credentials only by piping PHP over SSH. Never print them.

## 5. Record it
Add a row to `~/.claude/alpha-skills/ssh-hosts.md`, plus a short note if anything is unusual:
a second domain on a separate account, SFTP only, a staging copy.

## 6. Optional: PHP Reporter
If the user gives a per-site key like `aophp_…` (minted in AlphaOne → Tools → PHP Review),
install the PHP Reporter so the site reports its PHP version:
- **Download** the latest zip on the server, or locally and `scp` it:
  - WordPress: `https://one.alphaagency.dk/downloads/alphaone-php-reporter-wordpress.zip`
  - PrestaShop: `https://one.alphaagency.dk/downloads/alphaonephpreporter-prestashop.zip`
- **Unzip** into `wp-content/plugins/` (WordPress) or `modules/` (PrestaShop).
- **WordPress:** `wp plugin activate alphaone-php-reporter` if WP-CLI exists. Otherwise ask the user to
  activate it in wp-admin.
- **PrestaShop 1.7+:** `php bin/console prestashop:module install alphaonephpreporter`. A bare
  CLI install script fails because there is no Symfony container. On cPanel, use the matching
  `ea-php*` binary.
- **Key:** enter it in the plugin's or module's settings.
- **Apache mod_php:** PrestaShop reports only on back-office loads, so open the admin once.

Confirm the site shows a reported version in PHP Review before saying it's done.
