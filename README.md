<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="README.en.md">English</a>

<img src="docs/icon.png" width="112" alt="GUI für IPBan">

# GUI für IPBan

**Oberfläche für [IPBan](https://github.com/DigitalRuby/IPBan) unter Windows: sehen, was gesperrt ist, und alles einstellen, ohne XML von Hand.**

**Live-Übersicht** · **Sperren mit einem Klick** · **Regeln in Klartext** · **eigene IP geschützt** · **signierte Updates**

![Version](https://img.shields.io/github/v/release/Hiarni/GUI-for-IPBan?label=Version&color=5b6cff)
![Windows](https://img.shields.io/badge/Windows-10%2F11-0078d4?logo=data:image/svg%2Bxml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHZpZXdCb3g9JzAgMCAyNCAyNCcgZmlsbD0nd2hpdGUnPjxwYXRoIGQ9J00zIDNoMThhMSAxIDAgMCAxIDEgMXYxMmExIDEgMCAwIDEtMSAxaC03djJoM3YySDd2LTJoM3YtMkgzYTEgMSAwIDAgMS0xLTFWNGExIDEgMCAwIDEgMS0xem0xIDJ2MTBoMTZWNXonLz48L3N2Zz4%3D&logoColor=white)
![.NET](https://img.shields.io/badge/.NET_10-WPF-512bd4?logo=dotnet&logoColor=white)
![Lizenz](https://img.shields.io/badge/Lizenz-MIT-f5a623)

[**Herunterladen**](../../releases/latest) · [**Alle Versionen**](../../releases) · [**Änderungen**](CHANGELOG.md)

<sub>Windows 10/11 (64 Bit) · braucht ein installiertes IPBan und Administratorrechte · Deutsch und Englisch</sub>

</div>

![Übersicht](docs/screenshots/uebersicht.png)

<table>
<tr>
<td width="50%"><img src="docs/screenshots/adressen.png" alt="Adressen"><br><sub><b>Adressen: sperren, entsperren, immer erlauben</b></sub></td>
<td width="50%"><img src="docs/screenshots/listen.png" alt="Listen"><br><sub><b>Whitelist und Blacklist</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/regeln.png" alt="Regeln"><br><sub><b>Regeln in Klartext statt XML</b></sub></td>
<td width="50%"><img src="docs/screenshots/regeln-erweitert.png" alt="Regeln, Erweitert"><br><sub><b>Erweitert: Meldungen, Muster, eigene Programme</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/quellen.png" alt="Quellen"><br><sub><b>Quellen: woran IPBan Angriffe erkennt</b></sub></td>
<td width="50%"><img src="docs/screenshots/protokoll.png" alt="Protokoll"><br><sub><b>Live-Protokoll mit Filtern</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/einstellungen.png" alt="Einstellungen"><br><sub><b>Einstellungen: Design, Infobereich, Autostart</b></sub></td>
<td width="50%"><img src="docs/screenshots/programm-update.png" alt="Programm-Update"><br><sub><b>Update und Änderungen je Version</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/uebersicht-hell.png" alt="Design Hell"><br><sub><b>Design „Hell“</b></sub></td>
<td width="50%"><img src="docs/screenshots/uebersicht-warm.png" alt="Design Warm"><br><sub><b>Design „Warm“</b></sub></td>
</tr>
<tr>
<td colspan="2" align="center"><img src="docs/screenshots/infobereich.png" alt="Infobereich" width="60%"><br><sub><b>Menü im Infobereich und Hinweis-Karten</b></sub></td>
</tr>
</table>

## Schnellstart

1. [IPBan](https://github.com/DigitalRuby/IPBan) installieren, falls noch nicht geschehen.
2. Unter [Releases](../../releases/latest) das **Setup** laden und ausführen (nötig für den Autostart) oder die **portable** ZIP entpacken.
3. Starten und die UAC-Abfrage bestätigen. Kein .NET nötig.

SmartScreen kann beim ersten Start warnen (kein gekauftes Zertifikat): „Weitere Informationen“ → „Trotzdem ausführen“.

## Funktionen

**Übersicht**
- Zustand des Dienstes sehen, ihn starten, anhalten und neu starten.
- Ring der Fehlversuche, Sperren und Fehlversuche je Tag für 7, 14 oder 30 Tage, letzte Ereignisse live.
- Ranglisten: angegriffene Dienste, versuchte Benutzernamen, hartnäckigste Adressen.
- Prüfungen: warnt bei gestopptem Dienst, fehlender Anmelde-Überwachung (RDP) oder eigener IP nicht auf der Whitelist, mit Knopf zum Beheben.

**Adressen und Listen**
- Gesperrte und beobachtete Adressen suchen und filtern, eine oder mehrere sperren, entsperren oder immer erlauben, bei AbuseIPDB nachschlagen.
- Whitelist und Blacklist mit IPs, Bereichen, Netzen, Namen und URLs; die eigene öffentliche IP und das Heimnetz kommen mit einem Klick dazu.

**Regeln**
- Fehlversuche bis zur Sperre, Sperrdauer in mehreren Stufen, wann Fehlversuche vergessen werden, eigene Grenze für bekannte Benutzernamen.
- Startart des Dienstes und ob ein Neustart alle Sperren aufhebt.
- Meldungen an ipban.com abschalten, IPThreat-API-Schlüssel eintragen oder löschen.
- Eigene Programme bei Sperre, Entsperren oder erfolgreicher Anmeldung starten, reguläre Ausdrücke für beide Listen.

**Quellen und Protokoll**
- Quellen zeigt, welche Windows-Ereignisse und Logdateien IPBan auswertet.
- Das Protokoll läuft live mit, lässt sich durchsuchen und nach Sperren, Anmeldungen oder Fehlern filtern.

**Programm**
- Update nur auf Knopfdruck, mit Hinweis oder automatisch, immer mit Signaturprüfung. Die installierte Fassung aktualisiert sich still über das Setup, die portable tauscht ihre EXE aus.
- Die Änderungen aller Versionen stehen aufklappbar in den Einstellungen.
- Symbol im Infobereich mit Menü; Hinweis-Karten bei neuen Sperren und wenn der Dienst stehen bleibt. Schließen und Minimieren gehen auf Wunsch dorthin.
- Start mit Windows, auf Wunsch nur im Infobereich. Das geht nur mit der installierten Fassung; ein Autostart alter portabler Fassungen wird entfernt und gemeldet.
- Designs Hell, Warm (Leinen und Braun) und Dunkel oder wie Windows, Deutsch und Englisch.

## Was geht, was nicht

- Ein eigenes Programm neben dem Dienst `IPBAN`: liest `ipban.sqlite` nur lesend, sperrt über `ban*.txt`/`unban*.txt` und schreibt Einstellungen nur in `ipban.override.config`. IPBan arbeitet auch ohne die Oberfläche weiter.
- Kein Ersatz für IPBan und kein Ersatz für dessen kostenpflichtige Fassung; nur Windows, nur ein lokales IPBan.
- Einstellungen, die die Oberfläche nicht kennt, bleiben erhalten und lassen sich im Editor öffnen.

## Verlässlichkeit

Die Oberfläche ändert nichts am Programm IPBan und nutzt nur die Dateien, die IPBan dafür vorsieht. Den Dienst und die Anmelde-Überwachung von Windows stellt sie nur auf Klick um. Vor jedem Speichern legt sie eine Sicherung `*.bak` an, die eigene IP lässt sich nicht sperren, und Updates werden nur mit gültiger Signatur installiert.

## Verbindungen

Von selbst spricht das Programm nur mit GitHub (`api.github.com` und die Release-Downloads), um nach Updates zu suchen. Links zu AbuseIPDB, IPBan und IPThreat öffnen sich erst auf Klick im Browser.

## Bauen

```powershell
dotnet build app\GuiForIPBan.sln -c Release
dotnet test app\tests\GuiForIPBan.Core.Tests
```

`-p:Dev=true` baut ohne Adminpflicht, dann nur lesend.

## Lizenz

[MIT](LICENSE) · © 2026 Hiarni, ohne Gewähr. Mitgelieferte Bibliotheken (.NET, WPF-UI, CommunityToolkit.Mvvm, Microsoft.Data.Sqlite mit SQLite) stehen unter ihren eigenen Lizenzen. IPBan stammt von [DigitalRuby](https://github.com/DigitalRuby/IPBan); dieses Projekt ist nicht damit verbunden und enthält keinen Code davon. Nur auf Rechnern einsetzen, die du verwalten darfst.
