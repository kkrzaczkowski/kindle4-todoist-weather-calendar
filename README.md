# Kindle dashboard API

REST API that renders a 600×800 grayscale PNG for a Kindle 4. The Kindle fetches the image over plain HTTP on the LAN about every 30 minutes. This repository contains the API and Docker packaging only.

`GET /dashboard` returns the image. `GET /health` returns `{"status":"ok"}` for container health checks.

The dashboard is in Polish and shows:

- today and tomorrow weather for Racibórz, including condition, high/low, and precipitation probability
- weekday, date, sunrise, and sunset
- battery from the `batt` query parameter
- next upcoming Google Calendar events grouped by date
- Todoist tasks grouped as overdue, today, and upcoming

Example Kindle request:

```sh
wget -O /tmp/dashboard.png "http://NAS_IP:8080/dashboard?batt=85"
```

Kindle 4 `wget` needs plain HTTP. Do not put TLS in front of this URL unless the device can speak HTTPS.

## Security

The API listens on the LAN with no authentication. Do **not** expose port 8080 (or whichever port you choose) to the public internet.

## Requirements

- QNAP TS-351 (or another linux/amd64 host) with Container Station
- Google Cloud service account JSON
- Todoist personal API token
- Network access from the NAS to Open-Meteo, Google Calendar, and Todoist

If Google or Todoist credentials are missing, the API still starts. `/dashboard` returns HTTP 200 with a PNG; failed sections show a short Polish error line.

When `APPLICATIONINSIGHTS_CONNECTION_STRING` is set, the API sends logs to Azure Application Insights. That includes Google Calendar, Todoist, and weather API calls, every exception, and each `GET /health` request. Tokens, the Google JSON key, and the connection string itself are not logged. If the connection string is empty, the same messages stay on the console.

## Google Calendar setup

1. In Google Cloud, create a project and enable the **Google Calendar API**.
2. Create a **service account** and download its JSON key.
3. Copy the service account email (`...@....iam.gserviceaccount.com`).
4. In Google Calendar, open **Settings and sharing** for each calendar and share it with that email. **See all event details** is enough.
5. Put each calendar ID in `GOOGLE_CALENDAR_IDS` (comma-separated). For a Google account calendar the ID is usually the Gmail address. Other calendars show the ID under **Integrate calendar**.

A service account has no personal `primary` calendar of its own in the usual sense. If `GOOGLE_CALENDAR_IDS` is empty, the API tries `primary`. That works only when `primary` is actually readable by the service account. Otherwise set explicit calendar IDs.

Provide the key in one of these ways:

- mount the JSON file and set `GOOGLE_CALENDAR_CREDENTIALS_FILE`
- set `GOOGLE_CALENDAR_CREDENTIALS_JSON` to the JSON contents

## Todoist setup

1. Open Todoist **Settings → Integrations → Developer**.
2. Copy the API token into `TODOIST_API_TOKEN`.
3. The dashboard loads incomplete tasks from all projects that are overdue, due today, or due in the next 14 days in `Europe/Warsaw`.

## Configuration

| Variable | Default | Purpose |
| --- | --- | --- |
| `DASHBOARD_PORT` | `8080` | Listen port on `0.0.0.0` |
| `ASPNETCORE_URLS` | unset | Optional Kestrel bind URLs; overrides `DASHBOARD_PORT` when set |
| `DASHBOARD_TIMEZONE` | `Europe/Warsaw` | Date, weather day boundary, Todoist grouping |
| `WEATHER_LATITUDE` | `50.0919` | Open-Meteo latitude |
| `WEATHER_LONGITUDE` | `18.2193` | Open-Meteo longitude |
| `WEATHER_LOCATION_NAME` | `Racibórz` | Weather location name used in configuration |
| `GOOGLE_CALENDAR_CREDENTIALS_JSON` | unset | Service account JSON |
| `GOOGLE_CALENDAR_CREDENTIALS_FILE` | unset | Path to the JSON file |
| `GOOGLE_CALENDAR_IDS` | empty | Comma-separated calendar IDs |
| `GOOGLE_CALENDAR_MAX_EVENTS` | `6` | Upcoming events to draw |
| `TODOIST_API_TOKEN` | unset | Todoist personal token |
| `CACHE_MINUTES` | `10` | Cache TTL for weather, calendar, and Todoist |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | unset | Application Insights connection string. Enables Azure log export when set |

Battery is never cached. `GET /dashboard?batt=85` draws `85%`. If `batt` is missing or not an integer 0–100, the image still returns and battery is shown as `—`.

Weather, calendar, and Todoist responses are cached for about 10 minutes so a 30-minute Kindle poll does not hammer the upstream APIs.

## Docker on QNAP

1. Copy `.env.example` to `.env` and fill in the token, calendar IDs, and Application Insights connection string if you use Azure logging.
2. Save the Google service account JSON as `secrets/google-service-account.json`.
3. Build and start the linux/amd64 container:

```sh
docker compose up -d --build
```

4. Check:

```sh
curl -sS http://127.0.0.1:8080/health
curl -sS -D - -o /tmp/dashboard.png "http://127.0.0.1:8080/dashboard?batt=85"
```

`/dashboard` responds with `Content-Type: image/png`. The PNG is 600×800, 8-bit grayscale, no alpha channel, which is what Kindle `eips` expects.

Container Station can also import `docker-compose.yml`. Keep the published port on the LAN only.

## Local run without Docker

Requires the .NET 10 SDK.

```sh
export DASHBOARD_PORT=8080
dotnet run --project src/KindleDashboard
curl -o dashboard.png "http://127.0.0.1:8080/dashboard?batt=85"
```

## Tests

```sh
dotnet test KindleDashboard.sln
```

Tests use fixtures and fakes. They do not need Google or Todoist credentials.

## License

Application code: MIT, see [LICENSE](LICENSE).

Bundled Noto Sans fonts: SIL Open Font License 1.1, see `src/KindleDashboard/Fonts/OFL.txt`.
