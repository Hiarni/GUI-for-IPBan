<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="CHANGELOG.en.md">English</a>

<img src="docs/icon.png" width="72" alt="GUI für IPBan">

# Änderungen

**Alle Neuerungen in GUI für IPBan, die neueste Version zuerst.**

[Download](../../releases/latest) · [README](README.md)

</div>

## 1.2.0

- Neues Design „Warm“: heller Grund in Leinen und Braun, wählbar neben Hell und Dunkel unter Einstellungen → Design

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-de-1.svg" alt="1 Fehlerbehebung – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Einstellungen-F59E0B?style=flat-square" alt="Einstellungen"></picture> | Nach dem Umschalten des Designs haben die Hauptknöpfe sofort die richtige Farbe, statt schlecht lesbar in der des vorigen Designs zu bleiben |

</details>

## 1.1.6

- Der Autostart einer alten portablen Fassung wird auch nach der Installation per Setup entfernt und gemeldet, selbst wenn sie gerade läuft

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-de-3.svg" alt="3 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/%C3%9Cbersicht-3B82F6?style=flat-square" alt="Übersicht"></picture> | Eine geänderte Startart springt nicht mehr kurz auf den alten Wert zurück |
| <picture><img src="https://img.shields.io/badge/Listen-14B8A6?style=flat-square" alt="Listen"></picture> | Ein von Hand falsch eingetragener Bereich ist als „Ungültiger Bereich“ gekennzeichnet statt als Name |
| <picture><img src="https://img.shields.io/badge/Einstellungen-F59E0B?style=flat-square" alt="Einstellungen"></picture> | Aus einem IPBan-Ordner mit unlesbarer Konfiguration kommt man wieder heraus; Quellen und Zeiten des alten Ordners bleiben nicht stehen |

</details>

## 1.1.5

- Die portable Fassung aktualisiert sich wieder (seit 1.1.2 lehnte sie jedes Update ab)
- Der IPThreat-API-Schlüssel lässt sich in den Regeln eingeben und löschen
- Sehr große Adresslisten lassen das Fenster nicht mehr einfrieren
- Autostart mit Adminrechten gibt es nur noch mit der installierten Fassung; ein portabel eingerichteter wird entfernt und gemeldet

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-de-21.svg" alt="21 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Updates-8B5CF6?style=flat-square" alt="Updates"></picture> | Ein abgerissener Download endet mit einer Meldung statt bis zum Neustart zu hängen |
| <picture><img src="https://img.shields.io/badge/Updates-8B5CF6?style=flat-square" alt="Updates"></picture> | Nach einer gescheiterten Suche folgt der nächste Versuch nach einer statt nach sechs Stunden |
| <picture><img src="https://img.shields.io/badge/Updates-8B5CF6?style=flat-square" alt="Updates"></picture> | Nach einem gescheiterten Update folgt der nächste automatische Versuch nach 24 Stunden, „Das ist neu“ zeigt immer die richtige Version |
| <picture><img src="https://img.shields.io/badge/%C3%9Cbersicht-3B82F6?style=flat-square" alt="Übersicht"></picture> | Die Prüfliste zeigt einen Dienstausfall sofort |
| <picture><img src="https://img.shields.io/badge/%C3%9Cbersicht-3B82F6?style=flat-square" alt="Übersicht"></picture> | Quellen mit Logpfaden wie app*.log werden richtig erkannt |
| <picture><img src="https://img.shields.io/badge/Adressen-EC4899?style=flat-square" alt="Adressen"></picture> | Filter und Reihenfolge der Adressliste stimmen auch nach dem Neuladen |
| <picture><img src="https://img.shields.io/badge/Adressen-EC4899?style=flat-square" alt="Adressen"></picture> | Ein Doppelklick auf Bildlaufleiste oder Spaltenkopf öffnet nicht mehr den Browser |
| <picture><img src="https://img.shields.io/badge/Listen-14B8A6?style=flat-square" alt="Listen"></picture> | Vertippte IPs werden abgelehnt, Bereiche (1.2.3.4-1.2.3.9) erkannt; der Schutz der eigenen IP gilt auch für Bereiche |
| <picture><img src="https://img.shields.io/badge/Listen-14B8A6?style=flat-square" alt="Listen"></picture> | Verdrehte Bereiche werden abgelehnt, eigene IPv6-Sperren nicht mehr als fremd gemeldet |
| <picture><img src="https://img.shields.io/badge/Einstellungen-F59E0B?style=flat-square" alt="Einstellungen"></picture> | Leere Zeitfelder werden gemeldet, 0 und lange Zeiten bleiben unverändert |
| <picture><img src="https://img.shields.io/badge/Einstellungen-F59E0B?style=flat-square" alt="Einstellungen"></picture> | Änderungen erscheinen sofort, auch wenn gerade eingelesen wird |
| <picture><img src="https://img.shields.io/badge/Einstellungen-F59E0B?style=flat-square" alt="Einstellungen"></picture> | Beim Wechsel des IPBan-Ordners bleibt nichts vom alten Ordner stehen, ungespeicherte Regeln werden vorher gemeldet |
| <picture><img src="https://img.shields.io/badge/Einstellungen-F59E0B?style=flat-square" alt="Einstellungen"></picture> | Gespeicherte Regeln springen nicht mehr kurz auf die alten Werte zurück |
| <picture><img src="https://img.shields.io/badge/Einstellungen-F59E0B?style=flat-square" alt="Einstellungen"></picture> | Eine leere Sperrdauer bekommt die passende Meldung, Zahlen wie 0 werden beim Öffnen nicht umgeschrieben |
| <picture><img src="https://img.shields.io/badge/Protokoll-E5A00D?style=flat-square" alt="Protokoll"></picture> | „Mitlaufen“ und Auswahl bleiben auch bei mehr als 3000 Zeilen erhalten |
| <picture><img src="https://img.shields.io/badge/Protokoll-E5A00D?style=flat-square" alt="Protokoll"></picture> | Angriffe mit einem Komma im Benutzernamen zählen in der Statistik mit |
| <picture><img src="https://img.shields.io/badge/Infobereich-D946EF?style=flat-square" alt="Infobereich"></picture> | Hinweise erscheinen auch nach geänderter Skalierung am richtigen Platz, das Symbol kommt nach einem Neustart des Explorers zurück |
| <picture><img src="https://img.shields.io/badge/Sicherheit-10B981?style=flat-square" alt="Sicherheit"></picture> | Weblinks öffnen den Browser ohne Adminrechte |
| <picture><img src="https://img.shields.io/badge/Start_und_Ende-64748B?style=flat-square" alt="Start und Ende"></picture> | Nach einem Fehler beim Start bleibt kein unsichtbares Programm übrig |
| <picture><img src="https://img.shields.io/badge/Start_und_Ende-64748B?style=flat-square" alt="Start und Ende"></picture> | Die Deinstallation beendet das laufende Programm und räumt vollständig auf |
| <picture><img src="https://img.shields.io/badge/Start_und_Ende-64748B?style=flat-square" alt="Start und Ende"></picture> | Die Oberfläche blockiert IPBans Datenbank nicht mehr |

</details>

## 1.1.4

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-de-1.svg" alt="1 Fehlerbehebung – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Eigene_IP-EF4444?style=flat-square" alt="Eigene IP"></picture> | Die eigene IP lässt sich auch über ein Netz auf der Blacklist oder eine andere IPv6-Schreibweise nicht mehr sperren |

</details>

## 1.1.3

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-de-1.svg" alt="1 Fehlerbehebung – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Start-3B82F6?style=flat-square" alt="Start"></picture> | Beim Programmstart steht „wird gelesen“ statt kurz „IPBan-Dienst fehlt“ |

</details>

## 1.1.2

- Weniger Last bei vielen Angriffen: ältere Logdateien werden nur einmal gelesen

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-de-4.svg" alt="4 Fehlerbehebungen – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Eigene_IP-EF4444?style=flat-square" alt="Eigene IP"></picture> | Bleibt vor dem Sperren geschützt, auch wenn IPBan lange ohne Neustart läuft |
| <picture><img src="https://img.shields.io/badge/%C3%9Cbersicht-3B82F6?style=flat-square" alt="Übersicht"></picture> | „läuft seit“ zeigt den echten Start des Dienstes |
| <picture><img src="https://img.shields.io/badge/Einstellungen-F59E0B?style=flat-square" alt="Einstellungen"></picture> | „installiert“ oder „portabel“ stimmt mit dem Update überein |
| <picture><img src="https://img.shields.io/badge/Sicherheit-10B981?style=flat-square" alt="Sicherheit"></picture> | Windows-Werkzeuge starten mit vollem Pfad |

</details>

## 1.1.1

- Portable Fassung als einzelne EXE
- Installierte Fassung aktualisiert sich still über das signierte Setup

## 1.1.0

- Programm-Update mit Signaturprüfung und eingebautem Changelog
- Symbol im Infobereich mit Menü und Hinweisen
- Mit Windows starten, auf Wunsch nur im Infobereich
- Setup; die ZIP bleibt als portable Fassung
- MIT-Lizenz

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-de-1.svg" alt="1 Fehlerbehebung – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Men%C3%BCs-8B5CF6?style=flat-square" alt="Menüs"></picture> | Rechtsklick-Menüs im Stil des Programms |

</details>

## 1.0.0

- Erste Version: Oberfläche für IPBan unter Windows
- Übersicht mit Ring, Live-Ticker, Ranglisten und Prüfungen
- Adressen sperren, entsperren und immer erlauben
- Listen, Regeln, Quellen und Live-Protokoll
