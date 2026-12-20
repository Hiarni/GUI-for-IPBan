<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="README.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="112" alt="IPBan GUI">

# IPBan GUI

**A Windows front end for [IPBan](https://github.com/DigitalRuby/IPBan): see what is banned and set everything up without editing XML by hand.**

Overview with history · Ban and unban · Whitelist and blacklist · Rules in plain words · Live log

[Download](../../releases/latest) · [How it works](#how-it-works) · [Features](#features) · [Changelog](CHANGELOG.en.md)

<sub>Windows 10/11 (64-bit) · needs an installed IPBan and admin rights · German and English</sub>

</div>

## How it works

IPBan GUI is a separate program next to the IPBan service and only uses the ways IPBan itself provides:

| What | How |
|---|---|
| Banned and watched addresses | reads `ipban.sqlite`, read-only |
| Ban and unban | drops `ban*.txt` / `unban*.txt` into the IPBan folder; the service picks them up in its next cycle |
| Settings | writes only to `ipban.override.config` (survives IPBan updates, backup `*.bak` first); `ipban.config` stays untouched |
| Service | start, stop, restart and startup type of the Windows service `IPBAN` |
| History and rankings | evaluates the IPBan logs (`logfile*.txt`) |

If IPBan GUI is not running, IPBan keeps working as usual.

## Features

- **Overview:** service state, banned and watched addresses, bans and failed logins of the last 7, 14 or 30 days as a chart, attacked services, tried user names, most persistent addresses.
- **Checks:** warns when the service is not running or does not start with Windows, the Windows audit policy “Logon: Failure” is off (without it IPBan cannot see RDP attacks; one click turns it on), your own public IP is not whitelisted, or IPBan reports errors.
- **Addresses:** search, filter, select several; unban, ban now, “Always allow” (whitelist and unban), copy, look up on AbuseIPDB. Your own IP cannot be banned by mistake.
- **Lists:** whitelist and blacklist with IPs, networks, host names or URLs; your public IP and home network in one click.
- **Rules:** failed logins before a ban, ban duration in several levels, exceptions, user name whitelist, cycle time, startup type, shared ban lists, programs to run on a ban. Times as number and unit instead of `DD:HH:MM:SS`, checked before saving.
- **Sources:** which event logs and log files IPBan watches and which of them exist on this PC.
- **Log:** the IPBan log live, with filters and search.

## Build

```powershell
dotnet build app\IPBanGui.sln -c Release
dotnet test app\tests\IPBanGui.Core.Tests
```

`-p:Dev=true` builds without the admin requirement (for testing; the service and files in Program Files can't be changed then). With `--page Rules` (or `Addresses`, `Log` …) the program starts on a page other than the overview.

## Note

IPBan is made by [DigitalRuby](https://github.com/DigitalRuby/IPBan). IPBan GUI is an independent project and not affiliated with DigitalRuby.
