# FSL-Checkin

Anwesenheitssystem für den Freizeit-Sportverein Lehen e.V.: Trainer melden sich mit ihrem Ausweis an, wählen einen Kurs, und die Teilnehmer checken per Barcode-Scanner (oder manueller Suche) ein. Alle Daten bleiben lokal in einer SQLite-Datei, es gibt keinen Server und kein Netzwerk.

> **Status: Vorschau (v0.1).** Der Kernablauf läuft, für den Echtbetrieb fehlen noch Funktionen (siehe unten und [Entwicklungsplan](docs/ROADMAP.md)).

## Funktionen

- Trainer-Anmeldung per Ausweis-Scan, Kursauswahl nach Kursplan (Montag bis Freitag)
- Check-in per Scanner (Tastatur-Modus) oder manueller Suche, Schutz vor Doppel-Check-ins
- Mehrere Trainer pro Einheit; nach einem Absturz wird die Einheit des Tages fortgesetzt, statt eine zweite anzulegen
- Schnupperkarten mit Nutzungslimit, Aufnahmestopp pro Kurs, Zusatzbeitrag-Hinweis (z. B. Judo)
- Admin-Bereich mit Passwort (bcrypt): Trainer, Teilnehmer, Kurse, Auswertungen mit CSV- und PDF-Export
- Automatische Datensicherung (SQLite `VACUUM INTO`, geprüft, die letzten 60 Sicherungen)

## Noch offen

- Import der Mitgliederliste, Wiederherstellen aus Sicherungen, Korrektur von Einheiten
- Schnupperkarten vorab anlegen; Limit und Aufnahmestopp auch in der manuellen Suche
- Abrechnung nach Kurszeit, Speichern-Dialog für Exporte

## Installation (Windows 10/11, 64 Bit)

1. `FSL-Checkin-Setup-x.y.z.exe` aus den Releases ausführen. Die Installation braucht keine Administratorrechte. Der Installer ist noch nicht signiert, Windows zeigt deshalb eine Warnung („Weitere Informationen“, dann „Trotzdem ausführen“). Ein Update ist derselbe Vorgang, die Daten bleiben erhalten.
2. **FSL-Checkin Demo** startet mit Beispieldaten in einer eigenen Datenbank. **FSL-Checkin** startet leer (nur der Kursplan ist angelegt); Trainer und Teilnehmer legt man im Admin-Bereich an. Das Admin-Passwort wird beim ersten Klick auf „Admin“ festgelegt.

Ausweisnummern der Demo (im Scanfeld eintippen):

- `99991` Trainer Max Mustermann, `10001` Trainerin Erika Musterfrau
- `20001`, `20002` Teilnehmer mit Judo-Mitgliedschaft, `20003` vorläufiger Ausweis
- `S0001` Schnupperkarte (der Name wird beim ersten Scan abgefragt)

Die Demo-Daten lassen sich zurücksetzen, indem man `%LOCALAPPDATA%\FSL-Checkin\fsl-checkin-demo.db` löscht.

## Entwicklung

Voraussetzung: .NET 8 SDK.

- Starten: `dotnet run --project src/FSLCheckin` (mit Beispieldaten: `dotnet run --project src/FSLCheckin -- --demo`)
- Tests: `dotnet test src/FSLCheckin.Tests/FSLCheckin.Tests.csproj`
- Installer bauen (Windows, Inno Setup 6): `powershell -ExecutionPolicy Bypass -File scripts/build-installer.ps1`

Technik: C# / .NET 8, Avalonia UI (MVVM mit CommunityToolkit.Mvvm), SQLite (WAL) mit Dapper, QuestPDF (Community-Lizenz), CsvHelper, BCrypt.Net. Aufbau: `src/FSLCheckin` (Models, ViewModels, Views, Services, Database), `src/FSLCheckin.Tests`, `installer/`, `scripts/`, `docs/`.

## Datenschutz

Das Repository enthält keine echten Personendaten. Datenbanken, Sicherungen und CSV-Dateien sind per `.gitignore` ausgeschlossen, alle Beispieldaten sind erfunden.

## Entwicklung mit KI-Unterstützung

Das Projekt entsteht bewusst mit einem KI-Assistenten ([Claude Sonnet 5.5]):

- **Spezifikation zuerst:** Anforderungen, Datenmodell und Akzeptanzkriterien stehen in [docs/ROADMAP.md](docs/ROADMAP.md).
- **Kleine Schritte:** Jede Änderung wird einzeln eingebaut, gebaut und im Programm getestet.
- **Entscheidungen beim Menschen:** z. B. eine Einheit pro Kurs und Tag, Abrechnung nach Kurszeit, Aufnahmestopp pro Kurs. Vorschläge wie ein Notfall-Passwort-Reset wurden bewusst verworfen.
- **Kritisch geprüft:** Typische Stolpersteine sind berücksichtigt, etwa eine WAL-sichere Datensicherung, doppelte Einheiten nach einem Absturz und der Fokus im Scanfeld.