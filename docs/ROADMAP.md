# ROADMAP.md – FSL-Checkin

## Rollenanweisung

Du agierst als Senior Software Developer mit Expertise in C#, .NET 8, Avalonia UI und SQLite. Deine Aufgabe ist es, ein robustes, sicheres und wartbares Anwesenheitssystem namens "FSL-Checkin" für den Freizeit-Sportverein Lehen e.V. zu entwickeln. Der Code soll produktionsreif sein, sauber dokumentiert und so strukturiert, dass ein Entwickler mit C++/Python-Hintergrund ihn verstehen und warten kann. Schreibe lesbaren, gut kommentierten Code. Verwende etablierte Design Patterns (MVVM für die UI, Repository Pattern für Datenbankzugriffe). Implementiere durchgängige Fehlerbehandlung – das System wird im Realbetrieb von Trainern bedient, die keine IT-Erfahrung haben.

---

## 1. Projektübersicht

### 1.1 Zweck

**FSL-Checkin** ist ein lokales Anwesenheitssystem für den Freizeit-Sportverein Lehen e.V. (Judo, Volleyball und weitere Sportarten). Trainer melden sich an, wählen einen Kurs und Teilnehmer checken sich per Barcodescanner oder manueller Suche ein. Das System dient:

- Der Dokumentation welcher Trainer wann welches Training geleitet hat (Abrechnung)
- Dem Nachweis der Teilnehmer-Anwesenheit (Versicherungsschutz bei Verletzungen)
- Der statistischen Auswertung (Kurs-Auslastung, Trainer-Stunden, Teilnehmer-Frequenz)

### 1.2 Technologie-Stack

| Komponente | Technologie |
|---|---|
| Sprache | C# / .NET 8 (LTS) |
| UI-Framework | Avalonia UI 11 (Cross-Platform, XAML-basiert) |
| Architektur | MVVM (Model-View-ViewModel) |
| Datenbank | SQLite (eine lokale Datei) |
| ORM/Datenzugriff | Microsoft.Data.Sqlite + Dapper oder raw SQL |
| PDF-Export | QuestPDF oder iText7 |
| CSV-Export | CsvHelper |
| Deployment (Windows) | Self-contained publish (.exe) |
| Entwicklung/Test | macOS + Windows |

### 1.3 Rahmenbedingungen

- Das System läuft lokal auf EINEM Windows-PC (kein Netzwerk, kein Server)
- Entwicklung und Test erfolgen auf macOS (MacBook)
- Der Barcodescanner arbeitet im HID-Modus (emuliert Tastatureingabe, sendet Nummer + Enter)
- Die UI-Sprache ist Deutsch (Englisch als optionale Erweiterung später)
- Alle Daten werden sofort bei jedem Scan persistent in der SQLite-Datenbank gespeichert
- Es gibt keinen Autostart – das Programm wird manuell durch den Trainer gestartet

---

## 2. Ausweissystem und Personentypen

### 2.1 Ausweistypen

Das System unterscheidet Personen anhand ihres Ausweistyps:

| Ausweistyp | Beschreibung | Rechte |
|---|---|---|
| **Trainerausweis** | Spezieller Ausweis für Trainer | Kann Kurse starten, sich als Trainer anmelden, sich auch als Teilnehmer an fremden Kursen anmelden |
| **Regulärer Ausweis** | Normales Vereinsmitglied | Kann sich als Teilnehmer einchecken |
| **Vorläufiger Ausweis** | Mitgliedsantrag gestellt, wartet auf echten Ausweis | Wie regulär, aber markiert als "vorläufig" |
| **Schnupperkarte** | Vorgefertigter Ausweis für Nicht-Mitglieder | Maximal 3× nutzbar, Name wird beim ersten Scan zugeordnet |

### 2.2 Barcode-Format

- Die Ausweisnummer ist eine numerische ID (Beispiel: `99991`)
- Der Barcodescanner gibt diese Nummer als Tastatureingabe aus, gefolgt von Enter
- Trainerausweise und Teilnehmerausweise verwenden das gleiche Nummernformat – die Unterscheidung erfolgt über die Datenbank (Tabelle `Trainer` vs. `Teilnehmer`)
- Schnupperkarten haben ein separates Nummernformat (z.B. Prefix "S" → `S0001`, `S0002` etc.) – das genaue Format wird bei der Einrichtung festgelegt

### 2.3 Logik bei Barcode-Scan

Barcode wird gescannt/eingegeben 
│ ▼ Ist das System im Modus "Trainer-Anmeldung"? │ 
├── JA → Suche in Tabelle Trainer │ 
│ │ 
├── Gefunden → Trainer anmelden, weiter zu Kursauswahl │ 
└── Nicht gefunden → Fehlermeldung "Kein gültiger Trainerausweis" │ 
└── NEIN (System im Modus "Teilnehmer-Check-in") 
│ ▼ Suche in Tabelle Teilnehmer 
│ 
├── Gefunden (regulär/vorläufig) → Check-in durchführen 
│ 
├── Gefunden (Schnupperkarte) → Nutzungszähler prüfen 
│ 
│ 
│ 
├── Erstnutzung → Dialog: Name eingeben → Check-in 
│ 
├── < Max → Check-in + Anzeige "(2/3)" 
│ 
└── = Max → Warnung "Karte abgelaufen" → KEIN Check-in 
│ 
├── Gefunden in Tabelle Trainer → Diese Person ist Trainer, 
│ nimmt aber als Teilnehmer teil → Check-in durchführen, 
│ markiert als "Trainer als Teilnehmer" 
│ 
└── Nicht gefunden → Fehlermeldung "Ausweis nicht bekannt"

**Wichtig:** Nur Personen mit einem Eintrag in der Tabelle `Trainer` können einen Kurs starten. Die manuelle Suche für Teilnehmer darf NICHT dazu verwendet werden, jemanden als Trainer einzutragen.

---

## 3. Datenbankschema

### 3.1 SQLite-Datenbankdatei

Dateiname: `fsl-checkin.db`
Speicherort: Programmverzeichnis (konfigurierbar im Admin-Bereich)

### 3.2 Tabellen

```sql
-- =============================================
-- STAMMDATEN
-- =============================================

CREATE TABLE Trainer (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Vorname TEXT NOT NULL,
    Nachname TEXT NOT NULL,
    Barcode TEXT UNIQUE NOT NULL,
    Aktiv INTEGER NOT NULL DEFAULT 1,
    ErstelltAm TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    GeaendertAm TEXT
);

CREATE TABLE Teilnehmer (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Vorname TEXT NOT NULL,
    Nachname TEXT NOT NULL,
    Barcode TEXT UNIQUE NOT NULL,
    Geburtsdatum TEXT,
    AusweisTyp TEXT NOT NULL DEFAULT 'regulaer'
        CHECK (AusweisTyp IN ('regulaer', 'vorlaeufig', 'schnupper')),
    SchnupperAnzahl INTEGER NOT NULL DEFAULT 0,
    SchnupperMax INTEGER NOT NULL DEFAULT 3,
    Aktiv INTEGER NOT NULL DEFAULT 1,
    ErstelltAm TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    GeaendertAm TEXT
);

CREATE TABLE Kurs (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Bezeichnung TEXT NOT NULL,
    Sportart TEXT NOT NULL,
    Zielgruppe TEXT,
    Wochentag TEXT,
    Uhrzeit TEXT,
    ZusatzbeitragErforderlich INTEGER NOT NULL DEFAULT 0,
    ZusatzbeitragBezeichnung TEXT,
    Aktiv INTEGER NOT NULL DEFAULT 1
);

CREATE TABLE TeilnehmerMitgliedschaft (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TeilnehmerId INTEGER NOT NULL REFERENCES Teilnehmer(Id) ON DELETE CASCADE,
    Sportart TEXT NOT NULL,
    GueltigAb TEXT,
    GueltigBis TEXT,
    UNIQUE(TeilnehmerId, Sportart)
);

-- =============================================
-- BUCHUNGSDATEN
-- =============================================

CREATE TABLE Trainingseinheit (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    KursId INTEGER NOT NULL REFERENCES Kurs(Id),
    Datum TEXT NOT NULL,
    StartUhrzeit TEXT NOT NULL,
    EndeUhrzeit TEXT,
    Notiz TEXT
);

CREATE TABLE TrainerAnwesenheit (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TrainingseinheitId INTEGER NOT NULL REFERENCES Trainingseinheit(Id) ON DELETE CASCADE,
    TrainerId INTEGER NOT NULL REFERENCES Trainer(Id),
    CheckinUhrzeit TEXT NOT NULL,
    UNIQUE(TrainingseinheitId, TrainerId)
);

CREATE TABLE TeilnehmerAnwesenheit (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    TrainingseinheitId INTEGER NOT NULL REFERENCES Trainingseinheit(Id) ON DELETE CASCADE,
    TeilnehmerId INTEGER NOT NULL REFERENCES Teilnehmer(Id),
    CheckinUhrzeit TEXT NOT NULL,
    HatZusatzbeitrag INTEGER,
    IstTrainerAlsTeilnehmer INTEGER NOT NULL DEFAULT 0,
    UNIQUE(TrainingseinheitId, TeilnehmerId)
);

-- =============================================
-- SYSTEM & KONFIGURATION
-- =============================================

CREATE TABLE Einstellungen (
    Schluessel TEXT PRIMARY KEY,
    Wert TEXT NOT NULL,
    Beschreibung TEXT
);

CREATE TABLE Protokoll (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Zeitstempel TEXT NOT NULL DEFAULT (datetime('now','localtime')),
    Aktion TEXT NOT NULL,
    Details TEXT,
    PersonTyp TEXT,
    PersonId INTEGER
);

```

### 3.3 Indizes

```sql
CREATE INDEX idx_teilnehmer_barcode ON Teilnehmer(Barcode);
CREATE INDEX idx_trainer_barcode ON Trainer(Barcode);
CREATE INDEX idx_teilnehmer_name ON Teilnehmer(Nachname, Vorname);
CREATE INDEX idx_trainingseinheit_datum ON Trainingseinheit(Datum);
CREATE INDEX idx_trainingseinheit_kurs ON Trainingseinheit(KursId);
CREATE INDEX idx_teilnehmer_anwesenheit_einheit ON TeilnehmerAnwesenheit(TrainingseinheitId);
CREATE INDEX idx_trainer_anwesenheit_einheit ON TrainerAnwesenheit(TrainingseinheitId);
```

---

## Anwendungsablauf (Screens)

### Startbildschirm - Trainer Anmeldung 

┌─────────────────────────────────────────────────────────────┐
│                                                             │
│        FSL-Checkin – Freizeit-Sportverein Lehen e.V.        │
│                                                             │
│         Bitte Trainerausweis scannen                        │
│                                                             │
│         [____________________________________]              │
│         (Eingabefeld hat automatisch Fokus)                 │
│                                                             │
│                                                             │
│                                         [⚙️ Admin]          │
│                                                             │
└─────────────────────────────────────────────────────────────┘

Verhalten:
- Das Eingabefeld hat IMMER den Fokus (kein Klicken nötig)
- Bei Enter wird die Eingabe gegen die Trainer-Tabelle geprüft
- Nur gültige Trainerausweise werden akzeptiert
- Fehlermeldung wenn Barcode kein Trainer ist
- Der Admin-Button öffnet die Passwort-Abfrage zum Admin-Bereich

### 4.2 Kurswahl 

┌─────────────────────────────────────────────────────────────┐
│  FSL-Checkin                                                │
│  Trainer: Max Mustermann                    [Abmelden]      │
│  ───────────────────────────────────────────────────────    │
│                                                             │
│  Kurs auswählen:                                           │
│                                                             │
│  ┌───────────────────────────────────────────────────┐     │
│  │  ○ Judo Kinder         Mo  17:00                  │     │
│  │  ○ Judo Erwachsene     Mo  18:30                  │     │
│  │  ○ Volleyball Mixed    Mi  20:00                  │     │
│  │  ○ Judo Wettkampf      Fr  18:00                  │     │
│  │  ...                                              │     │
│  └───────────────────────────────────────────────────┘     │
│                                                             │
│  [Kurs starten]                                            │
│                                                             │
└─────────────────────────────────────────────────────────────┘

Verhalten:

- Alle aktiven Kurse werden angezeigt (keine Einschränkung pro Trainer)
- Trainer wählt einen Kurs aus der Liste
- "Kurs starten" erstellt eine neue Trainingseinheit in der DB
- Der aktuell angemeldete Trainer wird automatisch als erster Trainer eingetragen

### 4.3 Aktive Trainingseinheit (Hauptbildschirm)

┌─────────────────────────────────────────────────────────────────────┐
│  FSL-Checkin                                                        │
│  Kurs: Judo Kinder │ Datum: 15.01.2025 │ Start: 17:03              │
│  Trainer: Mustermann, Schmidt                                       │
│  ───────────────────────────────────────────────────────────────    │
│                                                                     │
│  Teilnehmer-Ausweis scannen:                                       │
│  [____________________________________]  [🔍 Manuelle Suche]       │
│                                                                     │
│  ┌─────┬──────────────┬──────────────┬─────────────────┬─────────┐ │
│  │  #  │  Nachname     │  Vorname     │  Mitgliedschaft │ Uhrzeit │ │
│  ├─────┼──────────────┼──────────────┼─────────────────┼─────────┤ │
│  │  1  │  Schmidt      │  Anna        │  ✅ Judo        │  17:04  │ │
│  │  2  │  Müller       │  Ben         │  ✅ Judo        │  17:05  │ │
│  │  3  │  Weber        │  Clara       │  ⚠️ kein Judo   │  17:06  │ │
│  │  4  │  Fischer      │  David       │  ✅ Judo        │  17:08  │ │
│  │  5  │  Gast         │  Lisa        │  🟡 Schnupper   │  17:10  │ │
│  │     │               │              │     (2/3)       │         │ │
│  └─────┴──────────────┴──────────────┴─────────────────┴─────────┘ │
│                                                                     │
│  Teilnehmer: 5                                                      │
│                                                                     │
│  [+ Trainer hinzufügen]                         [Kurs beenden]      │
└─────────────────────────────────────────────────────────────────────┘

Verhalten:
- Eingabefeld hat IMMER den Fokus
- Jeder Scan wird sofort in die Datenbank geschrieben
- Die Teilnehmerliste aktualisiert sich in Echtzeit
- Doppelte Scans werden abgefangen (Hinweis "Bereits eingecheckt")
- Die Spalte "Mitgliedschaft" wird nur bei Kursen mit Zusatzbeitrag angezeigt
- Bei Kursen ohne Zusatzbeitrag entfällt diese Spalte oder zeigt "✅ Mitglied"

Mitgliedschaft-Spalte Logik:
- Kurs hat ZusatzbeitragErforderlich = 1 UND ZusatzbeitragBezeichnung = "Judo"
- Prüfe ob Teilnehmer einen Eintrag in TeilnehmerMitgliedschaft mit Sportart = "Judo" hat
- Ja → "✅ Judo"
- Nein → "⚠️ kein Judo"
- Schnupperkarte → "🟡 Schnupper (x/3)"
- Vorläufiger Ausweis → "🔵 Vorläufig"

"Trainer hinzufügen"-Button:
- Öffnet ein Eingabefeld für einen weiteren Trainerausweis-Scan
- Maximalanzahl wird aus Einstellungen gelesen (max_trainer_pro_einheit)
- Wenn Maximum erreicht → Button wird deaktiviert/ausgeblendet

### 4.4 Manuelle Suche (Dialog)

┌──────────────────────────────────────────────────────────┐
│  MANUELLE SUCHE                                     [X]  │
│  ────────────────────────────────────────────────────    │
│                                                          │
│  Suche nach Nummer:  [___________]                       │
│  Suche nach Name:    [___________]                       │
│                                          [Suchen]        │
│                                                          │
│  Ergebnisse:                                             │
│  ┌────────┬──────────────┬──────────────┬──────────┐    │
│  │ Nr.    │ Nachname      │ Vorname      │ Aktion   │    │
│  ├────────┼──────────────┼──────────────┼──────────┤    │
│  │ 99991  │ Mustermann    │ Max          │ [✓ Einchecken] │
│  │ 12501  │ Musterfrau    │ Erika        │ [✓ Einchecken] │
│  └────────┴──────────────┴──────────────┴──────────┘    │
│                                                          │
│  [Abbrechen]                                             │
└──────────────────────────────────────────────────────────┘

Verhalten:
- Suche nach Nummer: exakte Suche oder Teilstring
- Suche nach Name: Teilstring-Suche (LIKE '%eingabe%') in Vor- und Nachname
- Suche ist NICHT case-sensitive
- Ergebnisse zeigen Teilnehmer UND Trainer (als potenzielle Teilnehmer)
- "Einchecken" führt den Check-in durch und schließt den Dialog
- Diese Suche kann NIEMALS jemanden als TRAINER für den Kurs eintragen

### 4.5 Schnupperkarte - Erstregistrierung (Dialog)

┌──────────────────────────────────────────────────────────┐
│  SCHNUPPERKARTE REGISTRIEREN                        [X]  │
│  ────────────────────────────────────────────────────    │
│                                                          │
│  Kartennummer: S0001                                     │
│                                                          │
│  Vorname:  [___________________]                         │
│  Nachname: [___________________]                         │
│                                                          │
│  [Speichern & Einchecken]          [Abbrechen]          │
└──────────────────────────────────────────────────────────┘

Verhalten:
- Erscheint NUR beim ersten Scan einer Schnupperkarte
- Nach Speichern: Teilnehmer wird angelegt mit AusweisTyp = 'schnupper' und SchnupperAnzahl = 1
- Bei weiteren Scans wird direkt eingecheckt und der Zähler erhöht

### 4.6 Zusammenfassung (Nach Kurs beenden)

┌─────────────────────────────────────────────────────────────┐
│  FSL-Checkin – Zusammenfassung                              │
│  ───────────────────────────────────────────────────────    │
│                                                             │
│  Kurs:       Judo Kinder                                    │
│  Datum:      15.01.2025                                     │
│  Zeit:       17:03 – 18:07                                  │
│  Trainer:    Mustermann, Schmidt                            │
│  Teilnehmer: 12                                             │
│                                                             │
│  [Neuen Kurs starten]          [Programm schließen]         │
└─────────────────────────────────────────────────────────────┘

Verhalten:
- "Kurs beenden" setzt EndeUhrzeit in der Trainingseinheit
- "Neuen Kurs starten" geht zurück zur Kursauswahl (gleicher Trainer bleibt angemeldet)
- "Programm schließen" beendet die Anwendung
- Wenn das Programm geschlossen wird OHNE "Kurs beenden", soll die Einheit trotzdem korrekt gespeichert sein (alle Scans sind ja schon in der DB). Die EndeUhrzeit bleibt dann NULL → kann im Admin-Bereich nachträglich korrigiert werden.

### 4.7 Admin-Bereich

┌─────────────────────────────────────────────────────────────┐
│  FSL-Checkin – Admin-Bereich                 [Zurück]       │
│  ───────────────────────────────────────────────────────    │
│                                                             │
│  ┌─────────────────────────────────────────────────────┐   │
│  │  [👤 Trainer verwalten]                             │   │
│  │  [👥 Teilnehmer verwalten]                          │   │
│  │  [📋 Kurse verwalten]                               │   │
│  │  [📊 Auswertungen & Export]                         │   │
│  │  [💾 Backup erstellen]                              │   │
│  │  [📥 Backup wiederherstellen]                       │   │
│  │  [📄 Protokoll einsehen]                            │   │
│  │  [⚙️ Einstellungen]                                 │   │
│  │  [🗑️ DSGVO – Daten löschen]                        │   │
│  └─────────────────────────────────────────────────────┘   │
│                                                             │
└─────────────────────────────────────────────────────────────┘

## 5. Funktionale Anforderungen (Detail)

### 5.1 Sofortspeicherung

Jeder Scan (Trainer oder Teilnehmer) wird SOFORT in die Datenbank geschrieben. Es gibt keinen "Speichern"-Button. Die Datenintegrität muss auch bei Stromausfall, Absturz oder unerwartetem Schließen gewährleistet sein.

### 5.2 Mehrere Trainer pro Einheit

- Die maximale Anzahl Trainer pro Kurseinheit ist konfigurierbar (Einstellung max_trainer_pro_einheit, Standard: 2)
- Dieser Wert ist als Integer in der Einstellungen-Tabelle gespeichert und im Admin-Bereich änderbar
- Auf dem Hauptbildschirm gibt es den Button "+ Trainer hinzufügen" der ein Scan-Feld für einen weiteren Trainerausweis öffnet
- Wenn das Maximum erreicht ist, wird der Button deaktiviert

### 5.3 Trainer als Teilnehmer

Ein Trainer kann sich mit seinem Trainerausweis auch als Teilnehmer an einem Kurs anmelden, den er NICHT leitet. Ablauf:

- Trainer ist NICHT als Kursleiter der aktuellen Einheit eingetragen
- Trainer scannt seinen Ausweis am Teilnehmer-Eingabefeld
- System erkennt: "Das ist ein Trainer, aber nicht der Kursleiter"
- Check-in wird durchgeführt in TeilnehmerAnwesenheit mit IstTrainerAlsTeilnehmer = 1
- In der Teilnehmerliste erscheint die Person normal

Sonderfall: Wenn ein Trainer seinen Ausweis scannt und er IST bereits Kursleiter dieser Einheit → Hinweis "Sie sind bereits als Trainer für diesen Kurs angemeldet"

### 5.4 Schnupperkarten-Verwaltung

- Schnupperkarten sind physisch vorhandene, vorgefertigte Ausweise mit fortlaufenden Nummern
- Beim ersten Scan: Name wird erfasst und der Karte zugeordnet
- Bei jedem Check-in: SchnupperAnzahl wird um 1 erhöht
- Bei SchnupperAnzahl >= SchnupperMax: Check-in wird VERWEIGERT mit Hinweis
- Im Admin-Bereich können Schnupperkarten zurückgesetzt werden (für Wiederverwendung)
- Die Schnupperkarte gilt vereinsweit (nicht pro Kurs)

### 5.5 Zusatzbeitrag-Hinweis

- Kurse können als "Zusatzbeitrag erforderlich" markiert werden (z.B. Judo)
- Wenn ein Teilnehmer sich in so einen Kurs eincheckt, wird geprüft ob er die entsprechende Mitgliedschaft hat
- Ergebnis wird in der Teilnehmerliste angezeigt (✅ / ⚠️)
- Es findet KEINE Sperre statt – nur ein visueller Hinweis
- In der Datenbank wird HatZusatzbeitrag auf 0 oder 1 gesetzt (für spätere Auswertung)

### 5.6 Statistik und Auswertung (Admin-Bereich)

Trainer-Übersicht:

- Filterbar nach Zeitraum (Monat/Quartal/Jahr/benutzerdefiniert)
- Zeigt pro Trainer: Anzahl geleiteter Einheiten, aufgeschlüsselt nach Kurs
- Exportierbar als CSV und PDF

Teilnehmer-Übersicht:

- Filterbar nach Zeitraum und Kurs
- Zeigt pro Teilnehmer: Anzahl besuchter Einheiten
- Exportierbar als CSV und PDF

Kurs-Auslastung:

- Durchschnittliche Teilnehmerzahl pro Kurs
- Trend über Zeit (monatlich)
- Exportierbar als CSV und PDF

### 5.7 Export-Format

Format	Inhalt	Zweck
CSV	Rohdaten (Trainer-Stunden, Teilnehmer-Anwesenheit)	Weiterverarbeitung in Excel/Python
PDF	Formatierte Berichte mit Vereinsname im Header	Archivierung, Unterschrift, Buchhaltung

### 5.8 Backup

- Button im Admin-Bereich: "Backup erstellen"
- Öffnet einen Datei-Dialog zur Auswahl des Speicherorts (USB-Stick, externer Ordner)
- Kopiert die SQLite-Datenbankdatei an den gewählten Ort
- Dateiname enthält Datum: fsl-checkin_backup_2025-01-15.db
- "Backup wiederherstellen": Datei auswählen → aktuelle DB wird ersetzt (mit Bestätigungsdialog + Warnung)
- Im Protokoll wird jedes Backup dokumentiert

### 5.9 DSGVO-Löschung

- Im Admin-Bereich: Teilnehmer/Trainer suchen und vollständig löschen
- Löscht: Stammdaten + alle Anwesenheitsdaten dieser Person
- Bestätigungsdialog mit Texteingabe des Namens (Sicherheit)
- Aktion wird im Protokoll dokumentiert (ohne den gelöschten Namen – nur "Person gelöscht, ID: X")

### 5.10 Protokoll (Audit-Log)

Folgende Aktionen werden protokolliert:

- Trainer-Login
- Kurs gestartet
- Kurs beendet
- Teilnehmer-Check-in
- Schnupperkarte registriert
- Schnupperkarte abgelaufen
- Admin-Login
- Stammdaten geändert (anlegen/bearbeiten/löschen)
- Backup erstellt
- Backup wiederhergestellt
- Einstellung geändert

---

## 6. Nicht-funktionale Anforderungen

### 6.1 Performance

- Barcode-Verarbeitung in < 200ms (Scan → Anzeige in Liste)
- Programmstart in < 3 Sekunden
- Suche nach Name in < 500ms (bei bis zu 5000 Teilnehmern)

### 6.2 Robustheit

- Kein Datenverlust bei Absturz (WAL-Modus für SQLite)
- Graceful Error Handling – keine unbehandelten Exceptions
- Fehlermeldungen in verständlichem Deutsch für Nicht-IT-Nutzer

### 6.3 Usability

- Das Eingabefeld für den Scanner muss IMMER den Fokus haben
- Kein Klicken notwendig für den normalen Scan-Workflow
- Große, lesbare Schrift (Programm läuft evtl. auf einem Bildschirm neben dem Scanner)
- Farbige Hervorhebungen für Warnungen (⚠️ Rot/Orange für fehlenden Zusatzbeitrag)

### 6.4 Sicherheit

- Admin-Passwort als bcrypt-Hash gespeichert
- Kein Klartext-Passwort in der Datenbank oder im Code
- Keine Remote-Verbindung (rein lokales System)

---

## Projektstruktur

FSL-Checkin/
├── FSL-Checkin.sln
├── src/
│   ├── FSLCheckin/                            # Hauptprojekt
│   │   ├── App.axaml
│   │   ├── App.axaml.cs
│   │   ├── Program.cs
│   │   ├── Models/
│   │   │   ├── Trainer.cs
│   │   │   ├── Teilnehmer.cs
│   │   │   ├── Kurs.cs
│   │   │   ├── Trainingseinheit.cs
│   │   │   ├── TrainerAnwesenheit.cs
│   │   │   ├── TeilnehmerAnwesenheit.cs
│   │   │   ├── TeilnehmerMitgliedschaft.cs
│   │   │   ├── Einstellung.cs
│   │   │   └── Protokolleintrag.cs
│   │   ├── ViewModels/
│   │   │   ├── MainWindowViewModel.cs
│   │   │   ├── LoginViewModel.cs
│   │   │   ├── KursauswahlViewModel.cs
│   │   │   ├── AktiveEinheitViewModel.cs
│   │   │   ├── ManuelleSucheViewModel.cs
│   │   │   ├── SchnupperRegistrierungViewModel.cs
│   │   │   ├── ZusammenfassungViewModel.cs
│   │   │   └── Admin/
│   │   │       ├── AdminLoginViewModel.cs
│   │   │       ├── TrainerVerwaltungViewModel.cs
│   │   │       ├── TeilnehmerVerwaltungViewModel.cs
│   │   │       ├── KursVerwaltungViewModel.cs
│   │   │       ├── StatistikViewModel.cs
│   │   │       ├── BackupViewModel.cs
│   │   │       └── EinstellungenViewModel.cs
│   │   ├── Views/
│   │   │   ├── MainWindow.axaml
│   │   │   ├── LoginView.axaml
│   │   │   ├── KursauswahlView.axaml
│   │   │   ├── AktiveEinheitView.axaml
│   │   │   ├── ManuelleSucheView.axaml
│   │   │   ├── SchnupperRegistrierungView.axaml
│   │   │   ├── ZusammenfassungView.axaml
│   │   │   └── Admin/
│   │   │       ├── AdminLoginView.axaml
│   │   │       ├── TrainerVerwaltungView.axaml
│   │   │       ├── TeilnehmerVerwaltungView.axaml
│   │   │       ├── KursVerwaltungView.axaml
│   │   │       ├── StatistikView.axaml
│   │   │       ├── BackupView.axaml
│   │   │       └── EinstellungenView.axaml
│   │   ├── Services/
│   │   │   ├── IDatabaseService.cs
│   │   │   ├── DatabaseService.cs
│   │   │   ├── IBarcodeService.cs
│   │   │   ├── BarcodeService.cs
│   │   │   ├── IExportService.cs
│   │   │   ├── ExportService.cs
│   │   │   ├── IBackupService.cs
│   │   │   ├── BackupService.cs
│   │   │   ├── IProtokollService.cs
│   │   │   ├── ProtokollService.cs
│   │   │   └── IEinstellungenService.cs
│   │   ├── Database/
│   │   │   ├── DatabaseInitializer.cs
│   │   │   ├── DatabaseMigrator.cs
│   │   │   └── Queries.cs
│   │   ├── Helpers/
│   │   │   ├── PasswordHasher.cs
│   │   │   └── DateTimeHelper.cs
│   │   └── Resources/
│   │       ├── Styles.axaml
│   │       └── Icons/
│   └── FSLCheckin.Tests/
│       ├── Services/
│       │   ├── BarcodeServiceTests.cs
│       │   └── DatabaseServiceTests.cs
│       └── ViewModels/
│           └── AktiveEinheitViewModelTests.cs
├── docs/
│   ├── ROADMAP.md
│   ├── benutzerhandbuch.md
│   └── admin-handbuch.md
├── scripts/
│   ├── import_altdaten.py
│   └── auswertung/
│       ├── requirements.txt
│       └── statistik.py
└── README.md

---

## 8. Entwicklungsplan (Phasen)

### Phase 1: Grundgerüst & Datenbank

Ziel: Lauffähige Avalonia-Anwendung mit Datenbank, die auf macOS und Windows startet.

Aufgaben:

- Avalonia-Projekt "FSLCheckin" erstellen (.NET 8, MVVM-Vorlage)
- SQLite-Datenbank einrichten (alle Tabellen, Indizes, Standardwerte)
- DatabaseService implementieren (CRUD für alle Entitäten)
- DatabaseInitializer: Erstellt DB beim ersten Start automatisch
- Einfaches Hauptfenster mit Navigation zwischen Views (ContentControl)
- Testdaten einfügen (1 Trainer, 3 Teilnehmer, 2 Kurse)

Ergebnis: App startet, zeigt Hauptfenster, DB wird erstellt, Testdaten sind vorhanden.

### Phase 2: Trainer-Login & Kursauswahl

Ziel: Trainer kann sich anmelden und einen Kurs starten.
Aufgaben:

- LoginView: Eingabefeld mit Auto-Fokus, Enter-Handler
- BarcodeService: Verarbeitung der Eingabe (Trim, Validierung)
- Prüfung gegen Trainer-Tabelle, Fehlermeldung bei ungültigem Barcode
- KursauswahlView: Liste aller aktiven Kurse (ListBox/DataGrid)
- "Kurs starten": Trainingseinheit in DB anlegen, Trainer eintragen
- Navigation: Login → Kursauswahl → Aktive Einheit
- "Abmelden"-Button: Zurück zum Login

Ergebnis: Trainer kann sich anmelden und Kurs starten.

### Phase 3: Teilnehmer-Check-in (Kernfunktionalität)

Ziel: Teilnehmer können eingecheckt werden, Liste wird angezeigt.
Aufgaben:

- AktiveEinheitView: Eingabefeld (Auto-Fokus!) + Teilnehmerliste (DataGrid)
- Scan-Verarbeitung: Teilnehmer in DB suchen (erst Teilnehmer-Tabelle, dann Trainer-Tabelle)
- Sofortspeicherung in TeilnehmerAnwesenheit
- Anzeige der Teilnehmerliste (Nr., Nachname, Vorname, Uhrzeit)
- Duplikat-Erkennung: "Bereits eingecheckt"-Hinweis
- Fehlerbehandlung: "Ausweis nicht bekannt"-Meldung
- Trainer-als-Teilnehmer-Logik (IstTrainerAlsTeilnehmer = 1)
- Sonderfall: Bereits als Kursleiter angemeldet → Hinweis
- Fokus-Management: Eingabefeld behält IMMER den Fokus (nach jedem Event)

Ergebnis: Kernworkflow funktioniert vollständig.


### Phase 4: Schnupperkarten & Zusatzbeitrag

Ziel: Spezielle Ausweistypen werden korrekt behandelt.
Aufgaben:

- Schnupperkarten-Erkennung (AusweisTyp = 'schnupper')
- SchnupperRegistrierungView: Dialog für Namenseingabe beim ersten Scan
- Nutzungszähler-Logik (SchnupperAnzahl hochzählen)
- Sperre bei SchnupperAnzahl >= SchnupperMax mit Hinweismeldung
- Zusatzbeitrag-Prüfung: TeilnehmerMitgliedschaft gegen Kurs.ZusatzbeitragBezeichnung
- Mitgliedschafts-Spalte in der Teilnehmerliste (✅ / ⚠️ / 🟡 / 🔵)
- Spalte nur anzeigen wenn Kurs.ZusatzbeitragErforderlich = 1

Ergebnis: Alle Ausweistypen werden korrekt verarbeitet.

### Phase 5: Mehrere Trainer & Kurs beenden

Ziel: Zweiter Trainer kann hinzugefügt werden, Kurs kann sauber beendet werden.
Aufgaben:

- "+ Trainer hinzufügen"-Button: Öffnet Scan-Dialog für weiteren Trainerausweis
- Prüfung: Nur Trainerausweise akzeptieren, max. Anzahl aus Einstellungen
- Button deaktivieren wenn Maximum erreicht
- Anzeige aller angemeldeten Trainer im Header
- "Kurs beenden": EndeUhrzeit in DB setzen
- ZusammenfassungView: Kursname, Datum, Zeit, Trainer, Teilnehmeranzahl
- Navigation: Zusammenfassung → "Neuen Kurs starten" (Kursauswahl) / "Programm schließen"

Ergebnis: Vollständiger Workflow von Login bis Kursende.

### Phase 6: Manuelle Suche

Ziel: Teilnehmer ohne Ausweis können manuell gesucht und eingecheckt werden.
Aufgaben:

- ManuelleSucheView als modaler Dialog
- Zwei Suchfelder: Nummer (exakt/Teilstring) und Name (case-insensitive LIKE)
- Ergebnisliste mit Nummer, Nachname, Vorname, "Einchecken"-Button
- Suche durchsucht Teilnehmer-Tabelle UND Trainer-Tabelle (für Trainer-als-Teilnehmer)
- "Einchecken" führt normalen Check-in durch und schließt Dialog
- Sicherstellung: Kein "Als Trainer eintragen"-Option in der Suche
- Nach Schließen: Fokus zurück auf Barcode-Eingabefeld

Ergebnis: Vergessene Ausweise sind kein Problem mehr.

### Phase 7: Admin-Bereich – Stammdaten

Ziel: Trainer, Teilnehmer und Kurse können im Admin-Bereich verwaltet werden.
Aufgaben:

- AdminLoginView: Passwort-Eingabe, Prüfung gegen bcrypt-Hash
- PasswordHasher-Klasse (BCrypt.Net-Next NuGet-Paket)
- Admin-Hauptmenü mit allen Optionen
- TrainerVerwaltungView: DataGrid mit allen Trainern, Buttons für Anlegen/Bearbeiten/Deaktivieren
- TeilnehmerVerwaltungView: DataGrid mit allen Teilnehmern, Buttons für Anlegen/Bearbeiten/Deaktivieren
- KursVerwaltungView: DataGrid mit allen Kursen, Buttons für Anlegen/Bearbeiten/Deaktivieren
- Bei Teilnehmern: Mitgliedschaften zuordnen (Sportart hinzufügen/entfernen)
- Schnupperkarten: Zähler zurücksetzen, Name ändern
- "Zurück"-Button: Zurück zum Startbildschirm

Ergebnis: Alle Stammdaten können gepflegt werden.

### Phase 8: Admin-Bereich – Auswertung & Export

Ziel: Statistiken können eingesehen und als CSV/PDF exportiert werden.
Aufgaben:

- StatistikView mit Tabs oder Bereichsauswahl (Trainer / Teilnehmer / Kurse)
- Zeitraum-Filter: Von-Bis-Datumsauswahl, Schnellfilter (Monat/Quartal/Jahr)
- Trainer-Stunden: Tabelle mit Trainer, Kurs, Anzahl Einheiten im Zeitraum
- Teilnehmer-Anwesenheit: Tabelle mit Teilnehmer, Kurs, Anzahl Besuche
- Kurs-Auslastung: Tabelle mit Kurs, Anzahl Einheiten, Ø Teilnehmer, Min, Max
- CSV-Export: CsvHelper-Bibliothek, Datei-Speichern-Dialog
- PDF-Export: QuestPDF, formatierter Bericht mit Header "FSL-Checkin – Freizeit-Sportverein Lehen e.V."
- Dateiname automatisch: fsl-checkin_trainer-stunden_2025-01_bis_2025-03.csv

Ergebnis: Buchhaltung bekommt ihre Auswertungen.

### Phase 9: Admin-Bereich – System

Ziel: Backup, Protokoll, Einstellungen und DSGVO-Löschung.
Aufgaben:

- BackupView: "Backup erstellen"-Button → Datei-Dialog → DB-Datei kopieren
- Dateiname: fsl-checkin_backup_2025-01-15_17-30.db
- "Backup wiederherstellen": Datei auswählen → Bestätigungsdialog → DB ersetzen → Neustart
- Protokoll-Ansicht: DataGrid mit Zeitstempel, Aktion, Details, filterbar nach Datum
- EinstellungenView: Max Trainer ändern, Schnupper-Max ändern, Admin-Passwort ändern
- DSGVO-Löschung: Person suchen → Bestätigung (Name eintippen) → Alle Daten löschen
- Alle Admin-Aktionen im Protokoll loggen

Ergebnis: System ist vollständig administrierbar.

### Phase 10: Polishing & Deployment

Ziel: Produktionsreife Version für den Vereins-PC.
Aufgaben:

- UI-Feinschliff: Konsistente Styles, Farben, Schriftgrößen (min. 14pt für Listen)
- Alle Fehlerpfade testen (leere DB, ungültige Eingaben, Datenbank gesperrt)
- Edge Cases: Was passiert bei 0 Kursen? 0 Teilnehmern? Sehr langen Namen?
- Windows-Deployment: dotnet publish -c Release -r win-x64 --self-contained
- Testen dass die .exe auf einem frischen Windows 10/11 ohne .NET-Installation läuft
- Benutzerhandbuch schreiben (docs/benutzerhandbuch.md)
- Admin-Handbuch schreiben (docs/admin-handbuch.md)
- README.md mit Kurzbeschreibung und Installationsanleitung

Ergebnis: Fertige .exe die auf dem Vereins-PC läuft.

---

## 9. Altdaten-Import (Separate Phase, nach Bedarf)

Wird als separates Python-Skript (scripts/import_altdaten.py) implementiert. Format der Altdaten ist noch unbekannt. Das Skript wird angepasst sobald das Quellformat feststeht. Es liest die Altdaten ein und schreibt sie in die fsl-checkin.db.

---

## 10. Optionale Erweiterungen (Zukunft, NICHT Teil der initialen Entwicklung)

- Englische Sprachversion (UI-Strings externalisieren)
- Erweiterte Rechteverwaltung (mehrere Admin-Level für Vorstand)
- Barcode-Generierung für neue Ausweise
- Erweiterte Python-Auswertung mit Diagrammen (Matplotlib/Plotly)
- Automatisches Backup beim Programmstart
- Dunkelmodus

---

## 11. Technische Hinweise für die Implementierung

SQLite-Konfiguration

```csharp
// Bei jeder Datenbankverbindung:
connection.Execute("PRAGMA journal_mode=WAL;");
connection.Execute("PRAGMA foreign_keys=ON;");
connection.Execute("PRAGMA busy_timeout=5000;");
```

Fokus-Management (KRITISCH)

Das Barcode-Eingabefeld muss IMMER den Fokus haben. Nach JEDER Aktion:

- Nach Anzeige einer Fehlermeldung
- Nach Hinzufügen eines Eintrags zur Liste
- Nach Schließen eines Dialogs
- Nach Klick irgendwo im Fenster
- Nach Timer-Events

```csharp
// Nach JEDER Aktion im AktiveEinheitViewModel:
BarcodeInput.Focus();
BarcodeInput.Clear();
```

Barcode-Eingabe-Erkennung

```csharp
private void OnBarcodeInputKeyDown(object sender, KeyEventArgs e)
{
    if (e.Key == Key.Return)
    {
        string barcode = BarcodeInput.Text?.Trim();
        if (!string.IsNullOrEmpty(barcode))
        {
            ProcessBarcode(barcode);
        }
        BarcodeInput.Clear();
        BarcodeInput.Focus();
    }
}
```

Dependency Injection

```csharp
services.AddSingleton<IDatabaseService, DatabaseService>();
services.AddSingleton<IBarcodeService, BarcodeService>();
services.AddSingleton<IExportService, ExportService>();
services.AddSingleton<IBackupService, BackupService>();
services.AddSingleton<IProtokollService, ProtokollService>();
services.AddSingleton<IEinstellungenService, EinstellungenService>();
```

NuGet-Pakete

```xml
<PackageReference Include="Avalonia" Version="11.*" />
<PackageReference Include="Avalonia.Desktop" Version="11.*" />
<PackageReference Include="Microsoft.Data.Sqlite" Version="8.*" />
<PackageReference Include="Dapper" Version="2.*" />
<PackageReference Include="BCrypt.Net-Next" Version="4.*" />
<PackageReference Include="CsvHelper" Version="31.*" />
<PackageReference Include="QuestPDF" Version="2024.*" />
<PackageReference Include="Microsoft.Extensions.DependencyInjection" Version="8.*" />
<PackageReference Include="CommunityToolkit.Mvvm" Version="8.*" />
```

---

## 12. Testdaten für die Entwicklung

Beim ersten Start (leere Datenbank) werden folgende Testdaten eingefügt:

```sql
-- Trainer
INSERT INTO Trainer (Vorname, Nachname, Barcode) VALUES ('Max', 'Mustermann', '99991');
INSERT INTO Trainer (Vorname, Nachname, Barcode) VALUES ('Erika', 'Musterfrau', '10001');

-- Teilnehmer
INSERT INTO Teilnehmer (Vorname, Nachname, Barcode, AusweisTyp)
VALUES ('Anna', 'Schmidt', '20001', 'regulaer');
INSERT INTO Teilnehmer (Vorname, Nachname, Barcode, AusweisTyp)
VALUES ('Ben', 'Müller', '20002', 'regulaer');
INSERT INTO Teilnehmer (Vorname, Nachname, Barcode, AusweisTyp)
VALUES ('Clara', 'Weber', '20003', 'vorlaeufig');
INSERT INTO Teilnehmer (Vorname, Nachname, Barcode, AusweisTyp)
VALUES ('Schnuppergast', '', 'S0001', 'schnupper');

-- Kurse
INSERT INTO Kurs (Bezeichnung, Sportart, Zielgruppe, Wochentag, Uhrzeit, ZusatzbeitragErforderlich, ZusatzbeitragBezeichnung)
VALUES ('Judo Kinder', 'Judo', 'Kinder', 'Montag', '17:00', 1, 'Judo');
INSERT INTO Kurs (Bezeichnung, Sportart, Zielgruppe, Wochentag, Uhrzeit, ZusatzbeitragErforderlich, ZusatzbeitragBezeichnung)
VALUES ('Judo Erwachsene', 'Judo', 'Erwachsene', 'Montag', '18:30', 1, 'Judo');
INSERT INTO Kurs (Bezeichnung, Sportart, Zielgruppe, Wochentag, Uhrzeit, ZusatzbeitragErforderlich, ZusatzbeitragBezeichnung)
VALUES ('Volleyball Mixed', 'Volleyball', 'Erwachsene', 'Mittwoch', '20:00', 0, NULL);

-- Mitgliedschaften
INSERT INTO TeilnehmerMitgliedschaft (TeilnehmerId, Sportart) VALUES (1, 'Judo');
INSERT INTO TeilnehmerMitgliedschaft (TeilnehmerId, Sportart) VALUES (2, 'Judo');

-- Einstellungen
INSERT INTO Einstellungen (Schluessel, Wert, Beschreibung)
VALUES ('max_trainer_pro_einheit', '2', 'Maximale Anzahl Trainer pro Kurseinheit');
INSERT INTO Einstellungen (Schluessel, Wert, Beschreibung)
VALUES ('schnupper_max_nutzungen', '3', 'Maximale Nutzungen einer Schnupperkarte');
INSERT INTO Einstellungen (Schluessel, Wert, Beschreibung)
VALUES ('vereinsname', 'Freizeit-Sportverein Lehen e.V.', 'Name des Vereins');
-- Admin-Passwort: kein Standardwert; wird beim ersten Klick auf "Admin" im Programm festgelegt
INSERT INTO Einstellungen (Schluessel, Wert, Beschreibung)
VALUES ('sprache', 'de', 'UI-Sprache');
INSERT INTO Einstellungen (Schluessel, Wert, Beschreibung)
VALUES ('db_version', '1', 'Schema-Version');
```

---

## 13. Akzeptanzkriterien

Das System gilt als fertig wenn:

- ✅ Trainer kann sich mit Trainerausweis-Barcode anmelden
- ✅ Nicht-Trainerausweise werden am Login abgelehnt
- ✅ Trainer kann Kurs aus der Liste auswählen und starten
- ✅ Teilnehmer können per Barcodescanner eingecheckt werden
- ✅ Jeder Check-in wird sofort persistent in der DB gespeichert
- ✅ Doppelte Check-ins werden mit Hinweis abgefangen
- ✅ Manuelle Suche nach Name und Nummer funktioniert
- ✅ Manuelle Suche kann niemanden als Trainer eintragen
- ✅ Trainer kann sich als Teilnehmer an fremdem Kurs einchecken
- ✅ Schnupperkarten: Erstregistrierung mit Namenseingabe funktioniert
- ✅ Schnupperkarten: Nutzungslimit wird erzwungen
- ✅ Zusatzbeitrag-Hinweis wird in Teilnehmerliste korrekt angezeigt
- ✅ Zweiter/dritter Trainer kann hinzugefügt werden (bis Maximum)
- ✅ Kurs kann beendet werden, Zusammenfassung wird angezeigt
- ✅ Admin-Bereich ist passwortgeschützt
- ✅ Stammdaten (Trainer, Teilnehmer, Kurse) können verwaltet werden
- ✅ Auswertungen sind filterbar nach Zeitraum
- ✅ Export als CSV und PDF funktioniert
- ✅ Backup kann erstellt und wiederhergestellt werden
- ✅ Programm läuft auf Windows 10/11 und macOS (Entwicklung)
- ✅ Barcode-Eingabefeld hat immer automatisch den Fokus
- ✅ Alle Fehlermeldungen sind verständlich (Deutsch)
- ✅ Fenstertitel zeigt "FSL-Checkin – Freizeit-Sportverein Lehen e.V."

---

## 14. Änderungen gegenüber dem ursprünglichen Plan (Stand 15.12.2026)

- **Technik:** Avalonia 12 (nicht 11), .NET 8, Dapper, BCrypt.Net-Next, QuestPDF.
- **Datenbank-Speicherort:** `%LOCALAPPDATA%\FSL-Checkin\`. Vorrang: Umgebungsvariable `FSL_CHECKIN_DB`, dann `settings.json` (`DatabasePath`), dann Standardpfad. Debug-Builds nutzen `fsl-checkin-dev.db` mit Testdaten, Release-Builds `fsl-checkin.db` ohne Testdaten.
- **Admin-Bereich** (früher „Dev“): Kein Standardpasswort. Das Passwort wird beim ersten Klick auf „Admin“ festgelegt (mind. 8 Zeichen) und im Admin-Menü geändert. Kein Reset-Mechanismus (Notfall: Zeile `admin_passwort_hash` in `Einstellungen` löschen). Erreichbar nur vom Startbildschirm, nicht während eines laufenden Kurses.
- **Trainingseinheiten:** Pro Kurs und Tag genau eine Einheit (UNIQUE auf KursId + Datum). Erneutes Starten setzt sie fort, auch nach „Kurs beenden“; fehlende Trainer werden ergänzt (bis `Kurs.MaxTrainer`). Es gibt immer nur eine offene Einheit, parallele Kurse sind nicht nötig.
- **Kurse:** Beim ersten Start werden die 26 Kurse des Kursplans (ab 09.11.2026) angelegt. Judo ist ein Kurs (Do 17:30–19:00, max. 3 Trainer). Neue Felder in `Kurs`: `EndeUhrzeit`, `Aufnahmestopp` (sperrt Schnupperkarten in diesem Kurs), `MaxTrainer` (ersetzt die Einstellung `max_trainer_pro_einheit`). Sortierung: Montag bis Sonntag, dann Uhrzeit.
- **Abrechnung:** nach Kurszeit laut Plan, nicht nach tatsächlicher Dauer.
- **Ausweisnummern:** Scan-Code = Mitgliedsnummer (5-stellig, führende Nullen) + Typ-Ziffer (8 = Übungsleiter, 5 = Mitglied), z. B. `999918`. Ziffern für Schnupperkarten und vorläufige Ausweise sind noch offen. Wer Trainer- und Mitgliedsausweis hat, ist eine Person, die Mitgliedsnummer ist der gemeinsame Schlüssel.
- **Mitgliederliste:** CSV-Export aus ProWinner mit den Spalten `"MNr.";"Name";"Geb-Dat";"BS NR";"Judo";"Strasse";"Ort";"Telefon 1";"Telefon 2";"Email";"Fehler"`. Übernommen werden nur Mitgliedsnummer, Name, Geburtsdatum und Judo (Datensparsamkeit). Der Import erfolgt im Admin-Bereich (statt Python-Skript), damit der Vorstand ihn selbst bedienen kann.
- **Schnupperkarten:** Blanko-Karten mit fester Nummer; Name beim ersten Scan; nach 3 Nutzungen „Bitte anmelden“. Abgelaufene Karten werden weggeworfen (kein Reset). Die manuelle Suche muss dieselben Regeln einhalten (Limit, Aufnahmestopp).
- **Auslieferung:** Installer `FSL-Checkin-Setup.exe` (self-contained, kein .NET nötig); die Daten liegen getrennt im Benutzerordner.
- **Datensicherung:** automatisch beim Programmstart, nach jedem Kurs und beim Beenden nach `%LOCALAPPDATA%\FSL-Checkin\Backups` (eine Datei pro Tag, die letzten 60). Erzeugt mit `VACUUM INTO`, vor dem Ersetzen geprüft. Zweiter Speicherort vorerst keiner; Wiederherstellen folgt.
- **Demo-Modus:** `FSL-Checkin.exe --demo` nutzt `fsl-checkin-demo.db` mit Beispieldaten; die echte Datenbank bleibt unberührt. Der Installer legt dafür eine zweite Verknüpfung an.
- **Installer:** Inno Setup, Installation pro Benutzer (ohne Administratorrechte), gebaut mit `scripts/build-installer.ps1`.