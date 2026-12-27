# Teststrategie – ARA

Raumbuchungsplattform Ordination Kliebergasse · Diplomarbeit 5AAIF, HTL Spengergasse · Arbeitspaket 6.1 (Issue #18) · Version 0.1 (Entwurf) · Stand: 22.12.2026 · Verantwortlich: Leth Alkhabour

## 1 Ziel und Geltungsbereich

Dieses Dokument legt fest, welche Tests es in ARA gibt, wer sie macht, wann sie laufen, mit welchem Werkzeug und wo die Ergebnisse landen. Es baut auf Kapitel 11 des Pflichtenhefts (11.1 Teststrategie, 11.2 Nachweis der Abnahmekriterien) auf und macht es für die tägliche Arbeit konkret.

Am Ende soll jedes Abnahmekriterium A01 bis A11 aus dem Lastenheft (Kapitel 8) durch einen Test, ein Protokoll oder eine Vorführung nachgewiesen sein. Die Abnahme durch die Auftraggeberin ist am 25.06.2027, eine Vorprüfung gibt es bei der MVP-Präsentation am 15.05.2027.

**Gilt für:** Backend (`backend/`), Frontend (`frontend/`, sobald angelegt) und die nicht funktionalen Anforderungen NF01 bis NF10.

**Gilt nicht für:** produktiven Betrieb und Hosting (Nicht-Ziel laut Lastenheft). Getestet wird nur in der Entwicklungs- und Testumgebung, Zahlungen nur im Testmodus des Zahlungsanbieters.

| Meilenstein | Termin | Was aus Testsicht fertig sein muss |
|---|---|---|
| M2 Walking Skeleton | 15.02.2027 | Unit- und Integrationstests für Registrierung, Anmeldung, Zeitfenster, Ausweis-Upload und Reservierung; CI läuft bei jedem Pull Request |
| M3 MVP | 15.05.2027 | Automatisierte Tests für alle Muss-Funktionen F01 bis F13, darunter A03 (Doppelbuchung) und A06 (Berechtigungen); Vorprüfung der Abnahmekriterien bei der MVP-Präsentation |
| M4 Fertig | 15.06.2027 | Protokolle für Lasttest (NF04), Usability-Test (NF01), Browsertest (NF07) und Pentest-Bericht (A07); keine offenen Fehler mit hohem Risiko |
| Projektabnahme | 25.06.2027 | Abnahmetest mit der Auftraggeberin anhand von A01 bis A11 |

## 2 Testarten

| Testart | Was wird geprüft | Verantwortlich | Wann | Werkzeug | Ergebnis landet in |
|---|---|---|---|---|---|
| Unit-Tests | Geschäftsregeln in `Ara.Core` ohne Datenbank, z. B. Stornofrist (48 Stunden), Preisberechnung, freie Zeitfenster, Überschneidung von Intervallen | jede/r für das eigene Modul | laufend ab M2, mit jedem Pull Request | xUnit, Projekt `Ara.Core.Tests` | CI-Log, Pre-push-Hook |
| Integrationstests | Echte HTTP-Anfragen gegen die API: Statuscodes, Problem Details, Rollen (401/403/404), Datenbankzugriff, Abläufe aus Pflichtenheft 6.1 bis 6.7 | jede/r für das eigene Modul | laufend ab M2, mit jedem Pull Request | xUnit, Projekt `Ara.Api.Tests` mit `AraApiFactory` (WebApplicationFactory, SQLite im Arbeitsspeicher) und `DatenbankTest` (frische In-Memory-Datenbank mit Migrationen pro Test) | CI-Log, Pre-push-Hook |
| Architekturtests | `Ara.Core` hängt nicht von EF Core, SQLite, `Ara.Infrastructure` oder `Ara.Api` ab; es gibt genau die Rollen Studierende und Personal | Leth | schon umgesetzt, läuft bei jedem Testlauf mit | xUnit, `ArchitekturTests` in `Ara.Core.Tests` | CI-Log, Pre-push-Hook |
| Frontend-Tests | Komponenten (Formulare mit Validierung, Kalender, Fehleranzeige laut Pflichtenheft 8.4), geschützte Routen je Rolle | Omar | ab M2 bzw. sobald das Frontend steht | **Vorschlag, mit Omar abzustimmen:** Vitest und React Testing Library (beide in Pflichtenheft 4.4 als Bibliotheken genannt) | CI-Log |
| End-to-End-Tests (optional) | Ganzer Ablauf im Browser: Registrieren, Anmelden, Zeitfenster wählen, Ausweis hochladen, reservieren, Testzahlung | Omar, mit Leth | M3 bis M4, wenn Zeit bleibt | **Vorschlag, mit Omar abzustimmen:** Playwright (in Pflichtenheft 4.4 genannt) | CI-Log oder lokales Protokoll |
| Lasttest | NF04: 95 % aller Aufrufe unter 2 Sekunden bei 50 gleichzeitigen Nutzenden; zusätzlich Verhalten von SQLite unter Last (Pflichtenheft 4.2) | Julius (AP 6.3, Issue #46) | Mai 2027, vor M4 | **Vorschlag, mit Julius abzustimmen:** k6 oder NBomber | Lasttest-Protokoll |
| Usability-Test | NF01: Eine Testperson ohne Einschulung schafft eine Buchung inklusive Testzahlung in höchstens 5 Minuten; Bedienbarkeit ab 360 px; verständliche Fehlermeldungen | Omar (AP 6.4, Issue #72) | Mai 2027, vor M4 | Testablauf mit mind. 3 Personen, Stoppuhr, Beobachtungsbogen | Usability-Protokoll |
| Browsertest | NF07: jeweils zwei aktuellste Hauptversionen von Chrome, Firefox, Safari und Edge, Desktop und Smartphone | Omar (AP 6.5, Issue #72) | Mai 2027, vor M4 | manuell nach Testfallliste; dazu Lighthouse und axe DevTools für NF02 | Browsertest-Protokoll |
| Penetrationstest | A07 und NF05: OWASP Top 10 (2021) laut Pflichtenheft 9.5, automatisch und manuell laut 9.7 | Kamel (AP 4.6, Issue #58) | Sprint 10, ab 16.05.2027, damit bis 15.06.2027 Zeit für Korrekturen bleibt | OWASP ZAP (Baseline- und aktiver Scan, OpenAPI-Import), manuelle Angriffe | Pentest-Bericht, OWASP-Checkliste, Befunde als GitHub-Issues |
| Abnahmetest | A01 bis A11 gemeinsam mit der Auftraggeberin, in der Testumgebung | Leth (Leitung), Team führt vor | Vorprüfung 15.05.2027 (M3), Abnahme 25.06.2027 | Vorführung nach Abnahmeprotokoll, dazu die Protokolle der anderen Testarten | Abnahmeprotokoll, von der Auftraggeberin unterschrieben |

### Was die automatisierten Tests konkret abdecken müssen

Aus dem Pflichtenheft ergeben sich diese Pflichttests:

- **Konten (6.1):** Integrationstest für Registrierung, E-Mail-Bestätigung, Anmeldung, Passwort vergessen und Konto löschen, mit einem Fake-E-Mail-Versand, der die Links abfängt. Gleiche Antwort bei vorhandener und unbekannter E-Mail-Adresse.
- **Berechtigungen (A06):** Für jeden Endpunkt ohne Anmeldung 401, mit falscher Rolle 403, mit fremder Buchung 404.
- **Doppelbuchung (A03):** Mindestens 20 parallele Reservierungen auf dasselbe Zeitfenster, genau eine gewinnt, die anderen bekommen 409, genau ein aktiver Datensatz. Laut Pflichtenheft 6.3 läuft dieser Test mit einer gemeinsamen SQLite-Datei und getrennten Verbindungen, weil die In-Memory-Datenbank mit einer einzigen Verbindung echte Parallelität nicht zeigt.
- **Ablauf von Reservierungen (A04):** Test mit fester Zeit über `TimeProvider`, damit niemand 30 Minuten warten muss.
- **Buchungen (6.3):** benachbarte und überlappende Intervalle, Buchung nach Fristablauf, verspätete Zahlungsmeldung, alter Preis nach Preisänderung.
- **Zahlung und Storno (6.4, A05):** Webhook mit gültiger, falscher und fehlender Signatur, doppelte Zustellung (Idempotenz), Stornierung mit Fake-Anbieter.
- **E-Mails und Echtzeit (6.6):** pro E-Mail ein Test mit Fake-Versand; SignalR-Client empfängt `ZeitfensterGeaendert` nach `POST /buchungen`.
- **Auswertung (A10):** Testbestand mit zeitversetzter Erstattung; Ansicht, CSV und PDF liefern dieselben Summen.

Schon vorhanden (Stand 22.12.2026): `GrundgeruestTests` (Status, 404 als Problem Details, 401 statt Umleitung, Rollen beim Start, OpenAPI abrufbar), `DatenbankTests` (Benutzer speichern und lesen) und `ArchitekturTests`.

## 3 Automatisierung

**Pre-push-Hook** (`.githooks/pre-push`, einmalig einrichten mit `git config core.hooksPath .githooks`):

- Ändert ein Push Code im Backend (`.cs`, `.csproj`, `.sln`, `.json` usw.), baut der Hook `backend/Ara.sln` und führt `dotnet test` aus. Schlägt eins davon fehl, wird der Push abgebrochen.
- Ändert ein Push Code im Frontend, baut der Hook das Frontend (`npm run build`). Frontend-Tests laufen dort noch nicht (siehe Kapitel 7).
- Reine Doku-Änderungen lösen nichts aus.
- `git push --no-verify` überspringt den Hook. Das ist nur für Notfälle gedacht, denn die CI prüft sowieso.

**CI auf GitHub** (`.github/workflows/backend.yml`, wird in Issue #17 eingeführt):

- Läuft bei jedem Pull Request auf `main`: `dotnet build` und `dotnet test` für die ganze Solution.
- Wird in der Branch-Protection von `main` als **erforderliche Prüfung** eingetragen. Ein roter Pull Request kann nicht gemergt werden.
- Geplant laut Pflichtenheft 9.5 (A06:2021): `dotnet list package --vulnerable` und später `npm audit` in der CI, dazu Dependabot.
- Sobald das Frontend Tests hat, kommt ein eigener Job dazu (Build und Tests).

**Regeln für alle:**

- Jeder Pull Request mit Code bringt Tests mit (steht schon in `backend/README.md`, im Projekthandbuch und in der Checkliste der PR-Vorlage). Das gilt auch fürs Frontend, sobald das Testwerkzeug feststeht.
- `dotnet test` muss lokal grün sein, bevor ein Pull Request aufgemacht wird.
- Ein gefundener Fehler bekommt zuerst einen Test, der ihn zeigt, dann die Korrektur.
- Neue Tests gegen die Datenbank erben von `DatenbankTest`, Tests über HTTP verwenden `IClassFixture<AraApiFactory>` (siehe `backend/README.md`).

## 4 Testdaten und Umgebungen

| Umgebung | Wofür | Datenbank | E-Mail | Zahlung |
|---|---|---|---|---|
| Automatisierte Tests (lokal und CI) | Unit-, Integrations-, Architekturtests | SQLite im Arbeitsspeicher, pro Test bzw. pro Testklasse frisch; für A03 eine temporäre SQLite-Datei | Fake-E-Mail-Versand im Test | Fake-Zahlungsanbieter hinter `IZahlungsanbieter` |
| Entwicklung (lokal) | Entwickeln, manuelles Ausprobieren | `src/Ara.Api/ara.db` (nicht im Repo) | Mailpit, keine E-Mail geht an echte Adressen | Stripe im Testmodus, PayPal-Sandbox |
| Testumgebung | Lasttest, Usability- und Browsertest, Pentest, MVP-Präsentation, Abnahme | eigene SQLite-Datei mit Testdaten | Mailpit | Stripe im Testmodus, PayPal-Sandbox |

**Regeln für Testdaten (DSGVO):**

- Keine echten personenbezogenen Daten. Testkonten haben erfundene Namen und Adressen (z. B. „Anna Muster“, `anna@uni.at` wie in `DatenbankTests`).
- Kein echter Studierendenausweis. Für Upload-Tests gibt es Musterdateien (PDF, JPEG, PNG), dazu absichtlich falsche Dateien für die Negativtests (umbenannte `.exe`, über 10 MB).
- Zahlungen nur mit den Testkarten und Testkonten der Anbieter. Es fließt kein echtes Geld.
- API-Schlüssel, Webhook-Secrets und das Startpasswort des Personal-Kontos liegen in `dotnet user-secrets` bzw. in Umgebungsvariablen, nie im Repository.
- Testpersonen beim Usability-Test werden im Protokoll nur mit Kürzel geführt (z. B. „TP1“), nicht mit Namen.
- Die Testumgebung wird vor Lasttest und Pentest frisch aufgesetzt, damit die Ergebnisse vergleichbar sind.

## 5 Protokollierung

| Was | Wo | Wer |
|---|---|---|
| Automatisierte Tests | Log des GitHub-Actions-Laufs am Pull Request (grün/rot), lokal die Ausgabe von `dotnet test` | automatisch |
| Lasttest, Usability-Test, Browsertest | Markdown-Protokoll je Testart im Repository, **Vorschlag:** Ordner `Projektmanagment/Testprotokolle/` | Julius, Omar |
| Penetrationstest | Pentest-Bericht mit ZAP-Report und ausgefüllter OWASP-Checkliste, gleicher Ordner | Kamel |
| Abnahme | Abnahmeprotokoll A01 bis A11, von der Auftraggeberin unterschrieben, als PDF im gleichen Ordner | Leth |
| Fehler | GitHub-Issue mit der Vorlage „Fehler“ (Label `bug`) | wer ihn findet |

**Vorlage für manuelle Testprotokolle**

Kopf des Protokolls: Testart, Version bzw. Commit, Umgebung, Datum, verantwortliche Person. Danach diese Tabelle:

```markdown
| Testfall-ID | Beschreibung | Erwartet | Ergebnis | Datum | Tester |
|---|---|---|---|---|---|
| BT-01 | Registrierung in Firefox (Desktop) | Konto angelegt, Bestätigungs-E-Mail in Mailpit | bestanden | 20.05.2027 | Omar |
| BT-02 | Kalender in Safari (iPhone, 360 px) | Tagesansicht ohne horizontales Scrollen | nicht bestanden, siehe #123 | 20.05.2027 | Omar |
```

Für das Ergebnis gibt es nur „bestanden“ oder „nicht bestanden, siehe #Issue“. Die Präfixe der Testfall-IDs sind ein Vorschlag: `LT` Lasttest, `US` Usability, `BT` Browsertest, `PT` Pentest, `AT` Abnahmetest (z. B. `AT-A03`).

**Fehler melden**

- Jeder Fehler aus einem Test wird ein GitHub-Issue mit der Vorlage „Fehler“: Was passiert, was sollte passieren, Schritte zum Nachstellen, Fehlermeldung oder Screenshot, Branch.
- Im Issue steht die Testfall-ID, im Protokoll die Issue-Nummer. So ist der Weg in beide Richtungen nachvollziehbar.
- Pentest-Befunde bekommen zusätzlich das Risiko (hoch, mittel, niedrig) laut Pflichtenheft 9.7.
- Die Korrektur kommt über einen Pull Request mit `Closes #<Issue-Nr>` und einem Test, der den Fehler abdeckt.

## 6 Abnahme

### Abnahmekriterien

Die Kriterien stammen aus dem Lastenheft (Kapitel 8), die Nachweise und Verantwortlichen aus dem Pflichtenheft (11.2).

| ID | Kriterium (kurz) | Testart | Nachweis | Verantwortlich | Bis |
|---|---|---|---|---|---|
| A01 | Registrieren, Konto per E-Mail bestätigen, anmelden | Integrationstest, Abnahmetest | Integrationstest mit Fake-E-Mail-Versand, Vorführung mit Mailpit | Leth | M2 (Test), Abnahme |
| A02 | Ganze Buchung mit Ausweis-Upload und Testzahlung, danach „bezahlt“, Bestätigungs-E-Mail da, in der Admin-Oberfläche sichtbar | Integrationstests der Einzelschritte, E2E (optional), Abnahmetest | Vorführung des gesamten Ablaufs | Team | M3 |
| A03 | Mind. 20 gleichzeitige Buchungsversuche auf dasselbe Zeitfenster ergeben genau eine Reservierung | Integrationstest (parallel), Lasttest als Ergänzung | Automatisierter Test, Protokoll aus der CI | Julius | M2/M3 |
| A04 | Abgebrochene Zahlungen und abgelaufene Reservierungen geben das Zeitfenster frei | Unit- und Integrationstest mit `TimeProvider`, Abnahmetest | Test mit fester Zeit, Vorführung | Julius | M3 |
| A05 | Stornierung durch Studierende (in der Frist) und Personal gibt das Zeitfenster frei und löst eine Testerstattung aus | Integrationstest mit Fake-Anbieter, Abnahmetest | Test, Vorführung mit Testerstattung im Stripe-Testmodus | Kamel | M3 |
| A06 | Studierende kommen nicht an Admin-Funktionen oder fremde Konten | Integrationstests je Endpunkt, Pentest (manuell) | Berechtigungstests (401, 403, 404), Protokoll aus der CI | Leth | M2, vollständig M3 |
| A07 | Pentest ohne Befunde mit hohem Risiko, OWASP-Top-10-Checkliste erfüllt, Ausweise verschlüsselt | Penetrationstest | Pentest-Bericht, OWASP-Checkliste (Pflichtenheft 9.5) | Kamel | M4 |
| A08 | Konto und Studierendenausweis einer Testperson vollständig löschbar, Datenschutz-Checkliste erfüllt | Integrationstest (Anonymisierung), Abnahmetest | Vorführung Kontolöschung, Datenschutz-Checkliste | Kamel, Leth | M3 |
| A09 | Personal ändert Öffnungszeiten, Sperrzeiten, Preise; Kalender zeigt es sofort | Integrationstest (SignalR), Frontend-Test, Abnahmetest | Vorführung Admin-Oberfläche mit aktualisiertem Kalender | Omar | M3 |
| A10 | Buchungsliste nach Zeitraum filtern, Export als CSV und PDF | Integrationstest (gleiche Summen in Ansicht, CSV, PDF), Abnahmetest | Vorführung Export | Julius | M3 |
| A11 | NF01, NF04 und NF07 durch Testprotokolle nachgewiesen | Usability-Test, Lasttest, Browsertest | Testprotokolle | Omar, Julius | M4 |

### Nicht funktionale Anforderungen

| ID | Anforderung (kurz) | Nachweis laut Lastenheft | Testart in ARA |
|---|---|---|---|
| NF01 | Buchung ohne Einschulung in max. 5 Minuten, ab 360 px bedienbar | Usability-Test mit mind. 3 Personen | Usability-Test |
| NF02 | WCAG 2.1 AA | Prüfung mit Lighthouse/axe | Browsertest (Lighthouse, axe DevTools) |
| NF03 | Kein Zeitfenster doppelt, jede bestätigte Buchung hat eine bestätigte Zahlung | Lasttest, siehe A03 | Integrationstest A03, Lasttest |
| NF04 | 95 % unter 2 Sekunden bei 50 gleichzeitigen Nutzenden | Lasttest-Protokoll | Lasttest |
| NF05 | Schutz gegen OWASP Top 10, Passwort-Hash, verschlüsselte Ausweise, HTTPS | Penetrationstest, Sicherheits-Scan, Checkliste (A07) | Penetrationstest |
| NF06 | DSGVO-konforme Verarbeitung | Checkliste (A08) | Datenschutz-Checkliste, Abnahmetest |
| NF07 | Zwei aktuellste Hauptversionen von Chrome, Firefox, Safari, Edge | Browsertest-Protokoll | Browsertest |
| NF08 | Installation durch eine dritte Person nach Anleitung | Installation nach Anleitung durch Dritte | Installationstest vor M4 |
| NF09 | Deutsch, Euro, TT.MM.JJJJ, Europe/Vienna | Review | Code-Review, Unit-Tests der Formatierung |
| NF10 | Änderungen des Personals werden protokolliert | Review | Code-Review, Integrationstest |

### Ablauf der Abnahme

1. Vor der MVP-Präsentation (15.05.2027) geht das Team A01 bis A10 einmal in der Testumgebung durch und trägt das Ergebnis ins Abnahmeprotokoll ein.
2. Was dabei nicht klappt, wird ein Issue und bis M4 (15.06.2027) behoben.
3. Am 25.06.2027 führt das Team die Kriterien der Auftraggeberin vor. A03, A06 und A11 werden über die Protokolle belegt, A07 über den Pentest-Bericht.
4. Die Auftraggeberin bestätigt die Abnahme mit Unterschrift auf dem Abnahmeprotokoll.

Kann-Funktionen (F14, F15) sind laut Lastenheft 8.2 nicht abnahmerelevant.

## 7 Offene Punkte

Der Entwurf ist **noch nicht mit dem Team abgestimmt**. Bis zur Version 1.0 müssen alle bestätigen, was sie betrifft:

| Wer | Muss bestätigen |
|---|---|
| Leth | CI-Workflow aus Issue #17 als erforderliche Prüfung für `main`; Ablageort der Protokolle (`Projektmanagment/Testprotokolle/`); Präfixe der Testfall-IDs; Vorlage für das Abnahmeprotokoll |
| Julius | Werkzeug für den Lasttest (k6 oder NBomber); Testszenario und Testumgebung für NF04; Umsetzung von A03 mit SQLite-Datei und getrennten Verbindungen; Tests für A04 mit `TimeProvider`; Termin für den Lasttest im Mai 2027 |
| Kamel | Umfang und Termin des Pentests (ab 16.05.2027); ZAP-Konfiguration; Fake-Zahlungsanbieter für die Integrationstests; Stripe-Testmodus und PayPal-Sandbox für Testumgebung und Abnahme; Musterdateien für den Ausweis-Upload; Datenschutz-Checkliste für A08 |
| Omar | Werkzeug für Frontend-Tests (Vorschlag Vitest und React Testing Library); ob Playwright-Tests gemacht werden; Testpersonen für den Usability-Test (mind. 3); Geräte- und Browserliste für NF07; ob Frontend-Tests in Pre-push-Hook und CI laufen sollen |
| Team | Regel „jeder Pull Request mit Code bringt Tests mit“ gilt auch fürs Frontend; Abnahmeprotokoll vor dem 15.05.2027 gemeinsam durchgehen |
| Auftraggeberin (über Leth) | Teilnahme des Personals am Usability-Test (Lastenheft 8.1); Termin und Ablauf der Abnahme am 25.06.2027 |

Ergebnisse der Abstimmung kommen als Kommentar in Issue #18 und als neue Version in dieses Dokument.

## 8 Änderungen an diesem Dokument

Änderungen schlägt jede Person über einen Pull Request vor; Leth gibt frei.

| Version | Datum | Änderung | Wer |
|---|---|---|---|
| 0.1 | 22.12.2026 | Entwurf | Leth |
