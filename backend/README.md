# ARA Backend

ASP.NET Core (.NET 10) mit SQLite. Aufbau nach Clean Architecture light:

| Projekt | Inhalt |
|---|---|
| `src/Ara.Api` | Controller, Anmeldung (Identity mit Cookie), Swagger, Fehlerbehandlung |
| `src/Ara.Core` | Entitäten und Geschäftsregeln, kennt keine Datenbank |
| `src/Ara.Infrastructure` | `AraDbContext`, Migrationen, später Zahlung, E-Mail, Dateiablage |
| `tests/Ara.Core.Tests` | Unit-Tests ohne Datenbank |
| `tests/Ara.Api.Tests` | Integrationstests mit SQLite im Arbeitsspeicher |

## Voraussetzungen

- .NET SDK 10 (`dotnet --list-sdks` zeigt `10.0.x`)
- Rider oder Visual Studio: `backend/Ara.sln` öffnen

## Starten

```bash
cd backend
dotnet tool restore      # einmalig: holt dotnet-ef
dotnet run --project src/Ara.Api
```

Dann im Browser: https://localhost:7075/swagger

Beim Start legt die API die Datenbank `src/Ara.Api/ara.db` an, spielt die Migrationen ein und erstellt die Rollen `Studierende` und `Personal`. Die Datei ist in `.gitignore` und kommt nicht ins Repo.

## E-Mail in der Entwicklung (Mailpit)

Die API verschickt E-Mails (z. B. Bestätigungslinks) per SMTP mit MailKit. In der Entwicklung geht nichts an echte Adressen, sondern alles an [Mailpit](https://mailpit.axllent.org/), einen lokalen Test-Mailserver mit Weboberfläche. `appsettings.Development.json` zeigt schon darauf (`localhost:1025`, ohne TLS).

Mailpit starten, entweder mit Docker:

```bash
docker run -d --name mailpit -p 8025:8025 -p 1025:1025 axllent/mailpit
```

oder ohne Docker: `mailpit.exe` von den [GitHub-Releases](https://github.com/axllent/mailpit/releases) holen und starten (ohne Parameter, nimmt dieselben Ports).

Danach alle verschickten Mails unter http://localhost:8025 ansehen. Läuft Mailpit nicht, schlägt der Versand fehl und die API antwortet mit 500.

Einstellungen im Abschnitt `Email` (`SmtpHost`, `SmtpPort`, `StartTls`, `Absender`, `AbsenderName`, optional `Benutzername` und `Passwort`). Zugangsdaten für einen echten Mailserver nur mit `dotnet user-secrets` setzen, nie in appsettings.json. In den Tests ersetzt `FakeEmailVersand` den echten Versand, siehe `AraApiFactory.Emails`.

## Konten und Anmeldung

Endpunkte unter `/api/v1/konten` (Details in Swagger): `registrieren`, `email-bestaetigen`, `bestaetigung-senden`, `anmelden`, `abmelden`, `ich`.

- Anmeldung mit Cookie `ara.auth` (HttpOnly, Secure, nur über https). CORS ist nicht eingerichtet: Das Frontend spricht die API in der Entwicklung am einfachsten über einen Vite-Proxy (`/api` → `https://localhost:7075`) an, dann ist das Cookie ein normales First-Party-Cookie.
- Keine Antwort verrät, ob es zu einer Adresse ein Konto gibt: Registrieren und Bestätigung-senden antworten immer mit 202, Anmelden bei jedem Fehler mit demselben 401.
- Bestätigungslinks zeigen auf das Frontend (`Frontend:BasisUrl`, in der Entwicklung `http://localhost:5173`): `/email-bestaetigen?benutzerId=..&token=..`. Die Seite schickt beide Werte unverändert an `POST /api/v1/konten/email-bestaetigen`. Gültig 24 Stunden.
- Nach 5 falschen Passwörtern ist das Konto 15 Minuten gesperrt.
- Anmelden, Registrieren und Bestätigung-senden sind zusammen auf 10 Anfragen pro Minute und IP-Adresse begrenzt (Abschnitt `AnfrageBegrenzung`), danach 429 mit `Retry-After`.

## OpenAPI und TypeScript-Typen

Die Schnittstelle ist in OpenAPI 3.1 beschrieben. Beim Start in der Entwicklung unter `https://localhost:7075/openapi/v1.json` (Swagger-Oberfläche: `/swagger`), und **eingecheckt als [`openapi/ara-v1.json`](openapi/ara-v1.json)**.

- Die Datei wird bei **jedem `dotnet build`** neu geschrieben. Wer einen Endpunkt ändert, committet sie mit. Die CI bricht ab, wenn sie veraltet ist.
- Beschreibungen kommen aus den XML-Kommentaren (`/// <summary>`) der Controller. Jeder Endpunkt braucht eine Beschreibung und `ProducesResponseType` für jeden Statuscode, Fehler mit `ProblemDetails` und `"application/problem+json"` (prüft `OpenApiTests`).

**Typen für das Frontend** (Werkzeug: [openapi-typescript](https://openapi-ts.dev), dazu `openapi-fetch` für typsichere Aufrufe):

```bash
cd frontend
npm install -D openapi-typescript
npm install openapi-fetch
npx openapi-typescript ../backend/openapi/ara-v1.json -o src/api/schema.d.ts
```

Am besten als Skript in `frontend/package.json`: `"api:typen": "openapi-typescript ../backend/openapi/ara-v1.json -o src/api/schema.d.ts"`. Beispiel:

```ts
import createClient from "openapi-fetch";
import type { paths } from "./schema";

export const api = createClient<paths>({ baseUrl: "/", credentials: "include" });

const { data, error } = await api.POST("/api/v1/konten/anmelden", {
  body: { email, passwort },
});
// error ist ProblemDetails (401, 429 ...), data ist IchAntwort
```

## Tests

```bash
cd backend
dotnet test
```

- Tests gegen die Datenbank: von `DatenbankTest` erben (frische In-Memory-Datenbank pro Test).
- Tests über HTTP: `IClassFixture<AraApiFactory>` verwenden, siehe `GrundgeruestTests.cs`.

## Datenbank ändern (Migration)

Neue Entität in `Ara.Core` anlegen, als `DbSet` in `AraDbContext` eintragen, Konfiguration als `IEntityTypeConfiguration` in `Ara.Infrastructure/Persistenz`. Danach:

```bash
cd backend
dotnet ef migrations add <Name> -p src/Ara.Infrastructure -s src/Ara.Api -o Persistenz/Migrationen
```

Nur eine Person erstellt gleichzeitig Migrationen (Absprache mit Julius), sonst gibt es Konflikte.

## Regeln

- `Ara.Core` darf nichts von EF Core, SQLite oder `Ara.Infrastructure` verwenden (prüft `ArchitekturTests`).
- Endpunkte liegen unter `/api/v1/...`, Fehler kommen als Problem Details.
- **Berechtigungen (A06):** Jeder Controller-Endpunkt verlangt standardmäßig eine Anmeldung. Öffentlich nur mit `[AllowAnonymous]`, nur für eine Rolle mit `[Authorize(Policy = Berechtigungen.NurPersonal)]` bzw. `NurStudierende` (falsche Rolle: 403). Studierende sehen nur eigene Datensätze, fremde liefern 404. **Jeder neue Endpunkt kommt in `BerechtigungenTests.Regeln`**, sonst schlägt der Test fehl; die Tests prüfen dann automatisch 401 ohne Anmeldung und 403 mit falscher Rolle.
- Beträge in Cent, Zeiten in UTC.
- Geheimnisse (API-Schlüssel) nie ins Repo, sondern mit `dotnet user-secrets` im Projekt `Ara.Api`.
- Jeder Pull Request mit Code bringt Tests mit, `dotnet test` muss grün sein.

## Dokumentation

- [`docs/UML_Backend_Grundgeruest.pdf`](docs/UML_Backend_Grundgeruest.pdf): UML-Klassendiagramme mit Erklärung aller Klassen und Methoden (die `.html`-Version braucht Internet für die Diagramme)
- Architektur-Dokument: Arbeitspaket 2.1
