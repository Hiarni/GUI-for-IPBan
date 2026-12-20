<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="GUI for IPBan">

# Changelog

**Everything new in GUI for IPBan, newest version first.**

[Download](../../releases/latest) · [README](README.en.md)

</div>

## 1.1.2

- Much less load under heavy attack: older log files are read once instead of every minute

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-en-4.svg" alt="4 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Own_IP-EF4444?style=flat-square" alt="Own IP"></picture> | Your own IP stays protected from being banned and the check “own IP on the whitelist” stays, even when IPBan runs longer without a restart than the evaluated period |
| <picture><img src="https://img.shields.io/badge/Overview-3B82F6?style=flat-square" alt="Overview"></picture> | “running since” shows the real start of the service, even after weeks without a restart |
| <picture><img src="https://img.shields.io/badge/Settings-F59E0B?style=flat-square" alt="Settings"></picture> | The note “installed” or “portable” follows the same rule as the update |
| <picture><img src="https://img.shields.io/badge/Security-10B981?style=flat-square" alt="Security"></picture> | The app starts Windows tools (startup type, audit policy, editor, Explorer) by their full path |

</details>

## 1.1.1

- The portable version is a single EXE again, with no other files in the ZIP
- The installed version updates through the signed setup: silently in the background, then the new version starts by itself

## 1.1.0

- App update in the settings: checks GitHub, shows what is new and installs only packages with a valid signature; the changelog is built in and can be expanded
- Icon in the notification area with the state of IPBan, a menu and optional notifications about new bans; close and minimize can send the window there
- Start with Windows, optionally only in the notification area, without a UAC prompt through Task Scheduler
- Setup that installs to Program Files, with a Start menu entry and uninstall through Windows Settings → Apps; the ZIP stays as the portable version
- Now under the MIT license

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Menus-8B5CF6?style=flat-square" alt="Menus"></picture> | Right-click menus on the Addresses and Log pages now use the app's style instead of the light Windows default |

</details>

## 1.0.0

- First version: a Windows front end for IPBan that only uses the ways IPBan itself provides
- Overview with service state, ring of failed logins, live ticker, rankings and checks (startup type, logon auditing, own IP on the whitelist)
- Ban, unban and always allow addresses; your own IP cannot be banned by mistake
- Whitelist and blacklist, rules in plain words with ban levels, sources and live log
