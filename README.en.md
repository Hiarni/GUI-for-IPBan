<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="README.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="112" alt="GUI for IPBan">

# GUI for IPBan

**A Windows front end for [IPBan](https://github.com/DigitalRuby/IPBan): see what is banned and set everything up without editing XML by hand.**

Overview with live ticker · Ban and unban · Whitelist and blacklist · Rules in plain words · Live log

[Download](../../releases/latest) · [Install](#install) · [How it works](#how-it-works) · [Features](#features) · [Changelog](CHANGELOG.en.md)

<sub>Windows 10/11 (64-bit) · needs an installed IPBan and admin rights · German and English</sub>

</div>

![Overview](docs/screenshots/uebersicht.png)

<table>
<tr>
<td width="50%"><img src="docs/screenshots/adressen.png" alt="Addresses"><br><sub><b>Addresses: ban, unban, always allow</b></sub></td>
<td width="50%"><img src="docs/screenshots/listen.png" alt="Lists"><br><sub><b>Whitelist and blacklist</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/regeln.png" alt="Rules"><br><sub><b>Rules in plain words instead of XML</b></sub></td>
<td width="50%"><img src="docs/screenshots/quellen.png" alt="Sources"><br><sub><b>Sources: how IPBan spots attacks</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/protokoll.png" alt="Log"><br><sub><b>Live log with filters</b></sub></td>
<td width="50%"><img src="docs/screenshots/einstellungen.png" alt="Settings"><br><sub><b>Settings: notification area, autostart, update</b></sub></td>
</tr>
<tr>
<td colspan="2" align="center"><img src="docs/screenshots/infobereich.png" alt="Notification area" width="60%"><br><sub><b>Notification area menu and notification cards</b></sub></td>
</tr>
</table>

<sub>Screenshots show the German interface with sample data; the app switches to English with Windows.</sub>

## Install

[Releases](../../releases/latest) offer both:

- **Setup** (recommended): `GUI-for-IPBan-Setup-vX.Y.Z.exe` installs to `C:\Program Files\GUI for IPBan`, with a Start menu entry; uninstall through Windows Settings → Apps. Only the installed copy can start with Windows.
- **Portable:** unzip `GUI-for-IPBan-vX.Y.Z.zip` and run `GuiForIPBan.exe`: a single EXE, no installation.

Both need an installed IPBan and administrator rights, but no .NET. The app fetches updates itself (Settings → App) and only accepts packages with a valid signature: the installed version silently runs the new setup, the portable one swaps its EXE. Windows SmartScreen may warn on the first start because the app is not signed with a purchased certificate: “More info” → “Run anyway”.

## How it works

GUI for IPBan is a separate program next to the IPBan service and only uses the ways IPBan itself provides:

| What | How |
|---|---|
| Banned and watched addresses | reads `ipban.sqlite`, read-only |
| Ban and unban | drops `ban*.txt` / `unban*.txt` into the IPBan folder; the service picks them up in its next cycle |
| Settings | writes only to `ipban.override.config` (survives IPBan updates, backup `*.bak` first); `ipban.config` stays untouched |
| Service | start, stop, restart and startup type of the Windows service `IPBAN` |
| History and rankings | evaluates the IPBan logs (`logfile*.txt`) |

If GUI for IPBan is not running, IPBan keeps working as usual.

## Features

- **Overview:** service state; a ring shows how the failed logins of the last 7, 14 or 30 days ended (led to a ban, still watched, forgotten); bans and failed logins with a per-day history; live ticker of the latest events; attacked services, tried user names, most persistent addresses.
- **Checks:** warns when the service is not running or does not start with Windows, the Windows audit policy “Logon: Failure” is off (without it IPBan cannot see RDP attacks; one click turns it on), your own public IP is not whitelisted, or IPBan reports errors.
- **Addresses:** search, filter, select several; unban, ban now, “Always allow” (whitelist and unban), copy, look up on AbuseIPDB. Your own IP cannot be banned by mistake.
- **Lists:** whitelist and blacklist with IPs, networks, host names or URLs; your public IP and home network in one click.
- **Rules:** failed logins before a ban, ban duration in several levels, exceptions, user name whitelist, cycle time, startup type, shared ban lists, programs to run on a ban. Times as number and unit instead of `DD:HH:MM:SS`, checked before saving.
- **Sources:** which event logs and log files IPBan watches and which of them exist on this PC.
- **Log:** the IPBan log live, with filters and search.
- **Notification area:** icon next to the clock with the state of IPBan (yellow or red dot when it is not protecting) and a menu; close and minimize can send the window there. Optionally a small card about new bans or when the service stops.
- **Start with Windows:** optionally only in the notification area, without a UAC prompt through Task Scheduler.
- **App update:** checks GitHub at startup and every 6 hours, shows what is new and can install by itself; the changelog is built in.
- **Look:** dark and light design (or like Windows), German and English.

## Build

```powershell
dotnet build app\GuiForIPBan.sln -c Release
dotnet test app\tests\GuiForIPBan.Core.Tests
```

`-p:Dev=true` builds without the admin requirement (for testing; the service and files in Program Files can't be changed then). With `--page Rules` (or `Addresses`, `Log` …) the program starts on a page other than the overview.

## Note

IPBan is made by [DigitalRuby](https://github.com/DigitalRuby/IPBan). GUI for IPBan is an independent project and not affiliated with DigitalRuby. It contains no IPBan code and only controls it through the files and the Windows service IPBan provides for this.

## License

[MIT](LICENSE) · © 2026 Hiarni
