# KShell UI

[English](../README.md) · [Português](README.pt.md) · [Español](README.es.md) · [Français](README.fr.md) · [Italiano](README.it.md) · **Deutsch** · [Русский](README.ru.md) · [简体中文](README.zh.md) · [हिन्दी](README.hi.md) · [العربية](README.ar.md) · [বাংলা](README.bn.md) · [Bahasa Indonesia](README.id.md) · [日本語](README.ja.md) · [한국어](README.ko.md)

KShell UI ersetzt die Windows-Oberfläche durch eigene Taskleiste, Startmenü, Desktop, Datei-Explorer und Einstellungen im Stil von Windows 11. Enthalten ist Universal Store zum Suchen, Installieren, Aktualisieren und Entfernen von Apps aus Winget, Chocolatey, Scoop und anderen.

**Task-Manager.** Enthalten ist auch ein eigener Task-Manager, ein separates Programm im Stil von Windows 11, das auch unter Windows 10 läuft. Er öffnet sich mit Strg+Alt+Entf und Strg+Umschalt+Esc. Die Windows-Datei wird nicht verändert, und das Original kommt beim Deinstallieren zurück.

**Es tritt an die Stelle des Explorers.** Im vollen Modus laufen die originale Taskleiste, Start und Suche nicht weiter, damit der Computer schneller wird und weniger RAM braucht. Auf dem PC des Autors geht die Anmeldung etwa 4-mal so schnell, was vorher einige Sekunden brauchte, öffnet sich sofort, und die Oberfläche braucht weniger als halb so viel RAM. Das Ergebnis ist je nach PC verschieden.

**Getestet auf:**
- KShell UI: auf Windows 10 IoT Enterprise LTSC (21H2, build 19044) und auf Windows 11 IoT Enterprise LTSC (24H2, build 26100)
- Universal Store: auf denselben beiden Versionen

## Herunterladen

- [KShell-UI-Setup-3.1.1.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/KShell-UI-Setup-3.1.1.exe): alles
- [Universal-Store-Setup-3.1.1.exe](https://github.com/kauangh/KShell-UI/raw/main/downloads/Universal-Store-Setup-3.1.1.exe): nur der Store

**Nach der Installation von Windows abmelden und wieder anmelden.** Das ist nötig, damit KShell UI die ursprüngliche Oberfläche ersetzt.

## Wichtig

Im vollen Modus funktionieren Microsoft Store-Apps, die originalen Einstellungen, Bildschirmhinweise und Windows + V nicht mehr.

## Zurück zum Original

Zurück geht es per Rechtsklick auf eine freie Stelle der Taskleiste oder über die Verknüpfung zum originalen Windows. Von Windows wird nichts gelöscht. Bleibt der Bildschirm leer, Strg+Umschalt+Esc drücken und `explorer.exe` ausführen.

## Signatur und Administrator

Die Programme tragen eine selbst erstellte Signatur, daher kann SmartScreen warnen. Das Setup fügt dieses Zertifikat (nur Codesignatur) den vertrauenswürdigen Stellen des Computers hinzu, die Deinstallation entfernt es. Die Programme laufen als Administrator.

## Lizenz

MIT. Frei nutzen, ändern, verkaufen und teilen. Nur die Nennung von @kauan_prog und der Lizenztext müssen erhalten bleiben.

---
Several file explorer features were inspired by [Files](https://github.com/files-community/Files) (MIT License).
