<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="README.en.md">English</a>

<img src="docs/icon.png" width="112" alt="GUI für IPBan">

# GUI für IPBan

**Oberfläche für [IPBan](https://github.com/DigitalRuby/IPBan) unter Windows: sehen, was gesperrt ist, und alles einstellen, ohne XML von Hand.**

Übersicht mit Live-Ticker · Sperren und Entsperren · Whitelist und Blacklist · Regeln in Klartext · Live-Protokoll

[Download](../../releases/latest) · [Wie es arbeitet](#wie-es-arbeitet) · [Funktionen](#funktionen) · [Änderungen](CHANGELOG.md)

<sub>Windows 10/11 (64 Bit) · braucht ein installiertes IPBan und Administratorrechte · Deutsch und Englisch</sub>

</div>

![Übersicht](docs/screenshots/uebersicht.png)

<table>
<tr>
<td width="50%"><img src="docs/screenshots/adressen.png" alt="Adressen"><br><sub><b>Adressen: sperren, entsperren, immer erlauben</b></sub></td>
<td width="50%"><img src="docs/screenshots/regeln.png" alt="Regeln"><br><sub><b>Regeln in Klartext statt XML</b></sub></td>
</tr>
<tr>
<td width="50%"><img src="docs/screenshots/listen.png" alt="Listen"><br><sub><b>Whitelist und Blacklist</b></sub></td>
<td width="50%"><img src="docs/screenshots/protokoll.png" alt="Protokoll"><br><sub><b>Live-Protokoll mit Filtern</b></sub></td>
</tr>
</table>

## Wie es arbeitet

GUI für IPBan ist ein eigenes Programm neben dem IPBan-Dienst und nutzt nur die Wege, die IPBan selbst dafür vorsieht:

| Was | Wie |
|---|---|
| Gesperrte und beobachtete Adressen | liest `ipban.sqlite`, nur lesend |
| Sperren und Entsperren | legt `ban*.txt` / `unban*.txt` in den IPBan-Ordner; der Dienst holt sie beim nächsten Durchlauf ab |
| Einstellungen | schreibt nur in `ipban.override.config` (bleibt bei IPBan-Updates erhalten, vorher Sicherung `*.bak`); `ipban.config` bleibt unberührt |
| Dienst | Start, Halt, Neustart und Startart über den Windows-Dienst `IPBAN` |
| Verlauf und Ranglisten | wertet die IPBan-Protokolle (`logfile*.txt`) aus |

Läuft GUI für IPBan nicht, arbeitet IPBan ganz normal weiter.

## Funktionen

- **Übersicht:** Zustand des Dienstes; ein Ring zeigt, wie die Fehlversuche der letzten 7, 14 oder 30 Tage ausgingen (zur Sperre geführt, noch beobachtet, vergessen); Sperren und Fehlversuche mit Verlauf je Tag; Live-Ticker der letzten Ereignisse; angegriffene Dienste, versuchte Benutzernamen, hartnäckigste Adressen.
- **Prüfungen:** warnt, wenn der Dienst nicht läuft oder nicht mit Windows startet, die Windows-Überwachung „Anmelden: Fehler“ aus ist (ohne sie erkennt IPBan keine RDP-Angriffe, mit Knopf zum Einschalten), die eigene öffentliche IP nicht auf der Whitelist steht oder IPBan Fehler meldet.
- **Adressen:** suchen, filtern, mehrere markieren; entsperren, sofort sperren, „Immer erlauben“ (Whitelist und entsperren), kopieren, bei AbuseIPDB nachschlagen. Die eigene IP lässt sich nicht aus Versehen sperren.
- **Listen:** Whitelist und Blacklist mit IPs, Netzen, Rechnernamen oder URLs; eigene öffentliche IP und Heimnetz mit einem Klick.
- **Regeln:** Fehlversuche bis zur Sperre, Sperrdauer in mehreren Stufen, Ausnahmen, Benutzernamen-Whitelist, Durchlaufzeit, Startart, gemeinsame Sperrlisten, Programme bei Sperre. Zeiten als Zahl und Einheit statt `TT:HH:MM:SS`, Prüfung vor dem Speichern.
- **Quellen:** welche Ereignisprotokolle und Logdateien IPBan überwacht und welche es auf diesem PC wirklich gibt.
- **Protokoll:** das IPBan-Protokoll live, mit Filtern und Suche.
- **Aussehen:** dunkles und helles Design (oder wie Windows), Deutsch und Englisch.

## Bauen

```powershell
dotnet build app\GuiForIPBan.sln -c Release
dotnet test app\tests\GuiForIPBan.Core.Tests
```

`-p:Dev=true` baut ohne Adminpflicht (zum Testen; Dienst und Dateien im Programmordner lassen sich dann nicht ändern). Mit `--page Rules` (oder `Addresses`, `Log` …) startet das Programm auf einer anderen Seite als der Übersicht.

## Hinweis

IPBan stammt von [DigitalRuby](https://github.com/DigitalRuby/IPBan). GUI für IPBan ist ein eigenständiges Projekt und nicht mit DigitalRuby verbunden. Es enthält keinen Code von IPBan und steuert es nur über die dafür vorgesehenen Dateien und den Windows-Dienst.
