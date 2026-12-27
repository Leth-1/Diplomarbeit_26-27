# Projektjournal – ARA

Hier steht kurz, **wer was wann gemacht hat**. So behalten alle den Überblick.

## So trägst du etwas ein

1. Neue Einträge **oben** in die Tabelle einfügen (neueste zuerst).
2. **Datum** im Format TT.MM.JJJJ.
3. **Wer:** Leth, Julius, Kamel, Omar oder Team (wenn alle beteiligt waren).
4. **Bereich:** Organisation, Projektmanagement, Backend, Datenbank, Sicherheit/Payment, Frontend oder Git/Repo.
5. **Was:** ein Satz, was gemacht wurde. Wenn es einen Pull Request gibt, Nummer dazuschreiben (z. B. PR #5).

Die Stunden kommen weiterhin in die Stundeneintragung, nicht hierher.

## Einträge

| Datum | Wer | Bereich | Was |
|---|---|---|---|
| 27.12.2026 | Leth | Backend | Rollen auf allen Endpunkten: Anmeldung standardmäßig Pflicht, Richtlinien NurPersonal/NurStudierende, Test mit Soll-Liste aller Endpunkte (401/403) für A06 (PR #93, #22) |
| 27.12.2026 | Leth | Backend | OpenAPI vollständig beschrieben und als backend/openapi/ara-v1.json eingecheckt (bei jedem Build aktuell, CI prüft das); TypeScript-Typen für das Frontend mit openapi-typescript (PR #92, #23) |
| 22.12.2026 | Leth | Backend | Konten: E-Mail-Versand mit MailKit/Mailpit, Registrierung mit E-Mail-Bestätigung (ohne User Enumeration), Anmelden/Abmelden mit Sperre und Rate Limiting; 48 Tests (PR #90, #19–#21) |
| 22.12.2026 | Leth | Git/Repo | CI mit GitHub Actions (Build, Tests, Prüfung auf verwundbare Pakete) als Pflicht-Check für main; Microsoft- und EF-Core-Pakete auf 10.0.16 (zwei Sicherheitslücken behoben) (PR #88, #17) |
| 22.12.2026 | Leth | Projektmanagement | Teststrategie 0.1 (PR #87) und Projekthandbuch 1.1 mit agiler Arbeitsweise und Definition of Done (PR #89, Feedback Herr Graf #85) zur Abstimmung im Team vorgelegt |
| 16.12.2026 | Leth | Git/Repo | Pre-push-Hook führt zusätzlich `dotnet test` aus: Push wird abgebrochen, wenn ein Backend-Test fehlschlägt |
| 15.12.2026 | Leth | Projektmanagement | Pflichtenheft 1.0 (Endfassung zur Freigabe): Kapitel 9 (OWASP Top 10, Schutzmaßnahmen, Pentest) und 10 (Rechtsgrundlagen, Verzeichnis, DSFA, Betroffenenrechte) ergänzt, 6.4/6.5/7.3 an Datenmodell und Schnittstellen angeglichen, offene Punkte P1–P9, Bearbeitungshinweise entfernt |
| 15.12.2026 | Julius | Projektmanagement | Pflichtenheft: Datenbankvergleich, Datenmodell, Verfügbarkeit und Preise, Buchungslogik sowie Auswertung und Export ausgearbeitet und an Leth zum Review übergeben (PR #83). |
| 15.12.2026 | Kamel | Projektmanagement | Pflichtenheft: Storno auf 48 Stunden mit Einzelfall-Ausnahmen durch das Personal, Erstattungsablauf, Stripe Identity gestrichen, Korrekturen nach Review (PR #81) |
| 15.12.2026 | Leth | Projektmanagement | Omars Kapitel 4.4 und 8 (mit Sitemap und 10 Mockups) ins Haupt-Pflichtenheft übernommen, separates PDF entfernt; Pflichtenheft jetzt Version 0.3 in einem Dokument |
| 13.12.2026 | Omar | Frontend | Pflichtenheft Kapitel 4.4 (Frameworkvergleich React, Angular, Vue) und 8 (Benutzeroberfläche mit Sitemap und Mockups) geschrieben, als PDF im Ordner Projektmanagment abgelegt (PR #80) |
| 11.12.2026 | Leth | Git/Repo | Pre-push-Hook: Push wird abgebrochen, wenn geänderter Code nicht kompiliert; `.gitattributes` für einheitliche Zeilenenden (PR #79) |
| 10.12.2026 | Kamel | Projektmanagement | Pflichtenheft: Kapitel zu Zahlung, Storno, Studierendenausweis sowie Sicherheits- und Datenschutzkonzept ausgearbeitet (Issue #51; umfasst Konzeption für #48, #49, #50, #52, #53, #55, #56, #57) |
| 29.11.2026 | Leth | Projektmanagement | Pflichtenheft 0.2: Gerüst mit Aufteilung der Kapitel (Abgabe 11.12.2026), Kapitel von Leth fertig (Einleitung, Architektur, Backend-Technologie, Konten und Rollen, Benachrichtigungen, Schnittstellen, Tests, Entwicklung) (PR #77) |
| 29.11.2026 | Leth | Backend | Entscheidung: Registrierung ohne User Enumeration (gleiche Antwort für neue und vorhandene E-Mail-Adressen), Issue #20 angepasst |
| 29.11.2026 | Leth | Git/Repo | Kanban-Board „ARA Kanban“ angelegt, alle Issues eingeordnet |
| 28.11.2026 | Leth | Projektmanagement | Projekthandbuch 1.0: Organisation, Projektstrukturplan, Meilensteine, Risikoliste, Kommunikation, Arbeitsweise (PR #76, Issue #14) |
| 28.11.2026 | Leth | Projektmanagement | Arbeit mit GitHub-Issues eingeführt: Vorlagen für Aufgaben, Fehler und Pull Requests, Meilensteine, Labels, 62 Issues aus den Arbeitspaketen, Kanban-Board (PR #13) |
| 28.11.2026 | Leth | Backend | Backend-Grundgerüst angelegt: Solution mit Ara.Api, Ara.Core, Ara.Infrastructure und zwei Testprojekten, SQLite, Identity mit Cookie, Swagger, Problem Details, erste Tests, dazu UML-Diagramme mit Erklärung (`backend/docs`) (PR #12) |
| 28.11.2026 | Leth | Git/Repo | Pull Requests auf `main` brauchen jetzt die Freigabe von Leth (CODEOWNERS), nur Leth darf direkt auf `main` pushen (PR #11) |
| 25.11.2026 | Leth | Projektmanagement | Lastenheft 1.0 (Studierendenausweis statt Checkbox, Freigabedatum, Korrekturen) ins Repo übernommen, ersetzt Version 0.4 (PR #10) |
| 25.11.2026 | Leth | Git/Repo | Unterschriebene Freigabe ins Repo übernommen, README auf aktuellen Stand gebracht (PR #9) |
| 24.11.2026 | Team | Projektmanagement | Lastenheft 0.4 mit Fr. Dr. Greslechner besprochen und von ihr freigegeben (unterschrieben am 24.11.2026 in Wien) |
| 24.11.2026 | Team | Projektmanagement | Im Gespräch mündlich vereinbart: Statt der Checkbox „Ich bin Student/in“ laden Studierende ihren Studierendenausweis hoch, der verschlüsselt gespeichert und vom Personal geprüft wird. Wird in Lastenheft 1.0 übernommen, schriftliche Bestätigung ausstehend. |
| 17.11.2026 | Leth | Git/Repo | README auf aktuellen Stand gebracht: Lastenheft 0.4, Checkbox statt Studiennachweis, Dokumente, Arbeitsweise (PR #6) |
| 17.11.2026 | Leth | Projektmanagement | Projektjournal angelegt (PR #5) |
| 10.11.2026 | Leth | Git/Repo | `.gitignore` angelegt (PR #4) |
| 10.11.2026 | Leth | Git/Repo | GitHub-Regeln eingerichtet: `main` nur per Pull Request, nur `feature/...`-Branches erlaubt |
| 10.11.2026 | Leth | Git/Repo | Ordner `Projektmanagment` mit Lastenheft, Erklärung und Logo ins Repo übernommen (PR #3) |
| 10.11.2026 | Leth | Projektmanagement | Lastenheft 0.4: Studiennachweis-Upload durch Checkbox „Ich bin Student/in“ ersetzt (Datensparsamkeit), Logo in die Kopfzeile eingefügt |
| 10.11.2026 | Leth | Projektmanagement | Erklärung als PDF erstellt |
| 10.11.2026 | Leth | Projektmanagement | Checkliste für den Projektstart erstellt |
| 09.11.2026 | Leth | Organisation | Projektlogo (Ara, flach, Querformat) fertiggestellt |
| 05.11.2026 | Leth | Projektmanagement | Lastenheft überarbeitet (Version 0.2 und 0.3): fehlende Kapitel ergänzt, Abgleich mit der Arbeitsauftrag-Präsentation |
| 05.11.2026 | Leth | Git/Repo | README mit Projektbeschreibung, Team und Meilensteinen (PR #1) |
| 15.10.2026 | Team | Projektmanagement | Arbeitsauftrag-Präsentation und Lastenheft Version 0.1 |
| 25.09.2026 | Team | Organisation | Thema eingereicht, Freigaben von Betreuer, Abteilungsvorstand und Direktion |
| 23.09.2026 | Leth | Organisation | Erklärung erstellt, danach von allen vier unterschrieben |
| 22.09.2026 | Team | Organisation | Kickoff-Meeting, Projektauftrag erteilt |
