<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="CHANGELOG.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="72" alt="GUI for IPBan">

# Changelog

**Everything new in GUI for IPBan, newest version first.**

[Download](../../releases/latest) · [README](README.en.md)

</div>

## 1.2.0

- New “Warm” theme: a light background in linen and brown, available next to Light and Dark under Settings → Theme

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Settings-F59E0B?style=flat-square" alt="Settings"></picture> | After switching the theme, the main buttons get the right color at once instead of staying hard to read in the previous theme’s color |

</details>

## 1.1.6

- Autostart of an old portable copy is also removed and reported after installing with the setup, even while that copy is running

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-en-3.svg" alt="3 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Overview-3B82F6?style=flat-square" alt="Overview"></picture> | A changed startup type no longer jumps back to the old value for a moment |
| <picture><img src="https://img.shields.io/badge/Lists-14B8A6?style=flat-square" alt="Lists"></picture> | A range entered wrongly by hand is marked “Invalid range” instead of a name |
| <picture><img src="https://img.shields.io/badge/Settings-F59E0B?style=flat-square" alt="Settings"></picture> | You can leave an IPBan folder with an unreadable configuration again; sources and times of the old folder no longer stay |

</details>

## 1.1.5

- The portable copy updates itself again (since 1.1.2 it refused every update)
- The IPThreat API key can be entered and removed in the rules
- Very large address lists no longer freeze the window
- Autostart with admin rights is only available with the installed copy; one set up with the portable copy is removed and reported

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-en-21.svg" alt="21 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Updates-8B5CF6?style=flat-square" alt="Updates"></picture> | A lost download ends with a message instead of hanging until restart |
| <picture><img src="https://img.shields.io/badge/Updates-8B5CF6?style=flat-square" alt="Updates"></picture> | After a failed check the next try follows after one hour instead of six |
| <picture><img src="https://img.shields.io/badge/Updates-8B5CF6?style=flat-square" alt="Updates"></picture> | After a failed update the next automatic try follows after 24 hours, “Release highlights” always shows the right version |
| <picture><img src="https://img.shields.io/badge/Overview-3B82F6?style=flat-square" alt="Overview"></picture> | The checklist shows a stopped service at once |
| <picture><img src="https://img.shields.io/badge/Overview-3B82F6?style=flat-square" alt="Overview"></picture> | Sources with log paths like app*.log are recognised correctly |
| <picture><img src="https://img.shields.io/badge/Addresses-EC4899?style=flat-square" alt="Addresses"></picture> | Filter and order of the address list stay correct after reloading |
| <picture><img src="https://img.shields.io/badge/Addresses-EC4899?style=flat-square" alt="Addresses"></picture> | Double-clicking the scroll bar or a column header no longer opens the browser |
| <picture><img src="https://img.shields.io/badge/Lists-14B8A6?style=flat-square" alt="Lists"></picture> | Mistyped IPs are refused, ranges (1.2.3.4-1.2.3.9) are recognised; the protection of your own IP covers ranges too |
| <picture><img src="https://img.shields.io/badge/Lists-14B8A6?style=flat-square" alt="Lists"></picture> | Reversed ranges are refused, your own IPv6 bans are no longer reported as new |
| <picture><img src="https://img.shields.io/badge/Settings-F59E0B?style=flat-square" alt="Settings"></picture> | Empty time fields are reported, 0 and long times stay unchanged |
| <picture><img src="https://img.shields.io/badge/Settings-F59E0B?style=flat-square" alt="Settings"></picture> | Changes show up at once, even while data is being read |
| <picture><img src="https://img.shields.io/badge/Settings-F59E0B?style=flat-square" alt="Settings"></picture> | Switching the IPBan folder leaves nothing from the old one behind, unsaved rules are pointed out first |
| <picture><img src="https://img.shields.io/badge/Settings-F59E0B?style=flat-square" alt="Settings"></picture> | Saved rules no longer jump back to the old values for a moment |
| <picture><img src="https://img.shields.io/badge/Settings-F59E0B?style=flat-square" alt="Settings"></picture> | An empty ban duration gets the right message, numbers such as 0 are not rewritten on opening |
| <picture><img src="https://img.shields.io/badge/Log-E5A00D?style=flat-square" alt="Log"></picture> | “Follow” and the selection keep working beyond 3000 lines |
| <picture><img src="https://img.shields.io/badge/Log-E5A00D?style=flat-square" alt="Log"></picture> | Attacks with a comma in the user name count in the statistics |
| <picture><img src="https://img.shields.io/badge/Notification_area-D946EF?style=flat-square" alt="Notification area"></picture> | Notices appear in the right place after a scaling change, the icon returns after Explorer restarts |
| <picture><img src="https://img.shields.io/badge/Security-10B981?style=flat-square" alt="Security"></picture> | Web links open the browser without admin rights |
| <picture><img src="https://img.shields.io/badge/Start_and_exit-64748B?style=flat-square" alt="Start and exit"></picture> | After an error at startup no invisible program is left behind |
| <picture><img src="https://img.shields.io/badge/Start_and_exit-64748B?style=flat-square" alt="Start and exit"></picture> | Uninstalling closes the running program and cleans up completely |
| <picture><img src="https://img.shields.io/badge/Start_and_exit-64748B?style=flat-square" alt="Start and exit"></picture> | The app no longer locks IPBan's database |

</details>

## 1.1.4

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Own_IP-EF4444?style=flat-square" alt="Own IP"></picture> | Your own IP can no longer be banned through a network on the blacklist or a different IPv6 spelling either |

</details>

## 1.1.3

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Start-3B82F6?style=flat-square" alt="Start"></picture> | On start the app shows “reading” instead of briefly “IPBan service missing” |

</details>

## 1.1.2

- Less load under heavy attack: older log files are read only once

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-en-4.svg" alt="4 bug fixes – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Own_IP-EF4444?style=flat-square" alt="Own IP"></picture> | Stays protected from being banned, even when IPBan runs long without a restart |
| <picture><img src="https://img.shields.io/badge/Overview-3B82F6?style=flat-square" alt="Overview"></picture> | “running since” shows the real start of the service |
| <picture><img src="https://img.shields.io/badge/Settings-F59E0B?style=flat-square" alt="Settings"></picture> | “installed” or “portable” matches the update |
| <picture><img src="https://img.shields.io/badge/Security-10B981?style=flat-square" alt="Security"></picture> | Windows tools start by their full path |

</details>

## 1.1.1

- Portable version as a single EXE
- Installed version updates silently through the signed setup

## 1.1.0

- App update with signature check and built-in changelog
- Notification area icon with menu and notifications
- Start with Windows, optionally only in the notification area
- Setup; the ZIP stays as the portable version
- MIT license

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-en-1.svg" alt="1 bug fix – Show list"></picture></summary>

<br>

| Area | What is better now |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Menus-8B5CF6?style=flat-square" alt="Menus"></picture> | Right-click menus in the app's style |

</details>

## 1.0.0

- First version: a Windows front end for IPBan
- Overview with ring, live ticker, rankings and checks
- Ban, unban and always allow addresses
- Lists, rules, sources and live log
