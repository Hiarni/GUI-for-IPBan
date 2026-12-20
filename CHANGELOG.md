<div align="center">

<img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1e9-1f1ea.svg" width="18" alt="DE"> <b>Deutsch</b> &nbsp;·&nbsp; <img src="https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/svg/1f1ec-1f1e7.svg" width="18" alt="GB"> <a href="CHANGELOG.en.md">English</a>

<img src="docs/icon.png" width="72" alt="GUI für IPBan">

# Änderungen

**Alle Neuerungen in GUI für IPBan, die neueste Version zuerst.**

[Download](../../releases/latest) · [README](README.md)

</div>

## 1.1.1

- Die portable Fassung ist wieder eine einzelne EXE ohne weitere Dateien in der ZIP
- Die installierte Fassung aktualisiert sich über das signierte Setup: still im Hintergrund, danach startet die neue Version von selbst

## 1.1.0

- Programm-Update in den Einstellungen: prüft GitHub, zeigt die Neuerungen und installiert nur Pakete mit gültiger Signatur; der Changelog ist eingebaut und aufklappbar
- Symbol im Infobereich mit dem Zustand von IPBan, Menü und auf Wunsch Hinweisen bei neuen Sperren; Schließen und Minimieren legen das Fenster wahlweise dorthin
- Mit Windows starten, auf Wunsch nur im Infobereich, ohne UAC-Abfrage über die Aufgabenplanung
- Setup zum Installieren nach Programme, mit Startmenü-Eintrag und Entfernen über Windows-Einstellungen → Apps; die ZIP bleibt als portable Fassung
- Steht jetzt unter der MIT-Lizenz

<details>
<summary><picture><img align="absmiddle" src="https://cdn.jsdelivr.net/gh/Hiarni/GUI-for-IPBan@main/docs/badges/fix-de-1.svg" alt="1 Fehlerbehebung – Liste anzeigen"></picture></summary>

<br>

| Bereich | Was jetzt besser ist |
|:--|:--|
| <picture><img src="https://img.shields.io/badge/Men%C3%BCs-8B5CF6?style=flat-square" alt="Menüs"></picture> | Rechtsklick-Menüs auf den Seiten Adressen und Protokoll erscheinen im Stil des Programms statt hell im Windows-Standard |

</details>

## 1.0.0

- Erste Version: Oberfläche für IPBan unter Windows, nutzt nur die Wege, die IPBan selbst vorsieht
- Übersicht mit Dienstzustand, Ring der Fehlversuche, Live-Ticker, Ranglisten und Prüfungen (Startart, Anmelde-Überwachung, eigene IP auf der Whitelist)
- Adressen sperren, entsperren und immer erlauben; die eigene IP lässt sich nicht versehentlich sperren
- Whitelist und Blacklist, Regeln in Klartext mit Sperrstufen, Quellen und Live-Protokoll
