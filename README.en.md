<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <a href="README.md">Deutsch</a> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <b>English</b>

<img src="docs/icon.png" width="112" alt="GUI for IPBan">

# GUI for IPBan

**A Windows front end for [IPBan](https://github.com/DigitalRuby/IPBan): see what is banned and set everything up without editing XML by hand.**

**Live overview** · **One-click bans** · **Rules in plain words** · **Own IP protected** · **Signed updates**

![Version](https://img.shields.io/github/v/release/Hiarni/GUI-for-IPBan?label=Version&color=5b6cff)
![Windows](https://img.shields.io/badge/Windows-10%2F11-0078d4?logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHZpZXdCb3g9JzAgMCAyNCAyNCcgZmlsbD0nd2hpdGUnPjxwYXRoIGQ9J00zIDNoMThhMSAxIDAgMCAxIDEgMXYxMmExIDEgMCAwIDEtMSAxaC03djJoM3YySDd2LTJoM3YtMkgzYTEgMSAwIDAgMS0xLTFWNGExIDEgMCAwIDEgMS0xem0xIDJ2MTBoMTZWNXonLz48L3N2Zz4%3D&logoColor=white)
![.NET](https://img.shields.io/badge/.NET_10-WPF-512bd4?logo=dotnet&logoColor=white)
![License](https://img.shields.io/badge/License-MIT-f5a623)

[**Download**](../../releases/latest) · [**All versions**](../../releases) · [**Changelog**](CHANGELOG.en.md)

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
<td width="50%"><img src="docs/screenshots/regeln-erweitert.png" alt="Rules, Advanced"><br><sub><b>Advanced: reports, patterns, your own programs</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/quellen.png" alt="Sources"><br><sub><b>Sources: how IPBan spots attacks</b></sub></td>
<td width="50%"><img src="docs/screenshots/protokoll.png" alt="Log"><br><sub><b>Live log with filters</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/einstellungen.png" alt="Settings"><br><sub><b>Settings: theme, notification area, autostart</b></sub></td>
<td width="50%"><img src="docs/screenshots/programm-update.png" alt="App update"><br><sub><b>Update and changes per version</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/uebersicht-hell.png" alt="Light theme"><br><sub><b>Light theme</b></sub></td>
<td width="50%"><img src="docs/screenshots/uebersicht-warm.png" alt="Warm theme"><br><sub><b>Warm theme</b></sub></td>
</tr>
<tr>
<td colspan="2" align="center"><img src="docs/screenshots/infobereich.png" alt="Notification area" width="60%"><br><sub><b>Notification area menu and notification cards</b></sub></td>
</tr>
</table>

## Quick start

1. Install [IPBan](https://github.com/DigitalRuby/IPBan) if you have not yet.
2. Get the **setup** from [Releases](../../releases/latest) and run it (needed for autostart), or unzip the **portable** ZIP.
3. Start it and confirm the UAC prompt. No .NET needed.

SmartScreen may warn on first start (no purchased certificate): “More info” → “Run anyway”.

## Features

**Overview**
- See the state of the service, start, stop and restart it.
- Ring of failed logins, bans and failed logins per day for 7, 14 or 30 days, latest events live.
- Rankings: attacked services, tried user names, most persistent addresses.
- Checks: warns about a stopped service, missing logon auditing (RDP) or your own IP not on the whitelist, with a button to fix it.

**Addresses and lists**
- Search and filter banned and watched addresses, ban, unban or always allow one or several, look them up on AbuseIPDB.
- Whitelist and blacklist with IPs, ranges, networks, names and URLs; your own public IP and home network are added with one click.

**Rules**
- Failed logins before a ban, ban duration in several levels, when failed logins are forgotten, a separate limit for known user names.
- Startup type of the service and whether a restart lifts all bans.
- Turn off reports to ipban.com, enter or remove an IPThreat API key.
- Run your own programs on a ban, unban or successful login, regular expressions for both lists.

**Sources and log**
- Sources shows which Windows events and log files IPBan evaluates.
- The log updates live and can be searched and filtered by bans, logins or errors.

**App**
- Update only on request, with a notice or automatically, always with a signature check. The installed version updates silently through the setup, the portable one replaces its EXE.
- The changes of all versions can be expanded in the settings.
- Icon in the notification area with a menu; notification cards for new bans and when the service stops. Closing and minimizing can go there too.
- Start with Windows, optionally only in the notification area. This needs the installed version; an autostart left by old portable versions is removed and reported.
- Light, Warm (linen and brown) and Dark themes or same as Windows, German and English.

## What it does and does not do

- A separate program next to the `IPBAN` service: reads `ipban.sqlite` read-only, bans through `ban*.txt`/`unban*.txt` and writes settings only to `ipban.override.config`. IPBan keeps working without it.
- Not a replacement for IPBan or its paid edition; Windows only, local IPBan only.
- Settings the app does not know stay as they are and can be opened in an editor.

## Reliability

The app never changes the IPBan program and only uses the files IPBan provides for this. It changes the service and the Windows logon auditing only when you click. It makes a `*.bak` backup before each save, your own IP cannot be banned, and updates are installed only with a valid signature.

## Connections

On its own the app only talks to GitHub (`api.github.com` and the release downloads) to check for updates. Links to AbuseIPDB, IPBan and IPThreat open in the browser only when clicked.

## Build

```powershell
dotnet build app\GuiForIPBan.sln -c Release
dotnet test app\tests\GuiForIPBan.Core.Tests
```

`-p:Dev=true` builds without the admin requirement, then read-only.

## License

[MIT](LICENSE) · © 2026 Hiarni, without warranty. Bundled libraries (.NET, WPF-UI, CommunityToolkit.Mvvm, Microsoft.Data.Sqlite with SQLite) are under their own licenses. IPBan is made by [DigitalRuby](https://github.com/DigitalRuby/IPBan); this project is not affiliated with it and contains none of its code. Only use it on machines you are allowed to manage.
