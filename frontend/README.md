# RaceMind frontend

Frontend React + TypeScript znajduje się obok `backend/`. Token dostępu Bearer Identity pozostaje w pamięci. Backend przechowuje token odświeżający w sesyjnym ciasteczku `HttpOnly`, dzięki czemu aplikacja odtwarza sesję po przeładowaniu strony. W produkcji udostępnij frontend i `/api` pod tym samym originem HTTPS.

## Uruchomienie

Wymagany jest Node.js 22 (plik `.nvmrc`). Skopiuj `.env.example` do `.env.local`, ustaw parametry i uruchom backend:

```bash
cp .env.example .env.local
npm ci
npm run dev
```

Frontend działa pod `http://localhost:5173`, a `/api` jest przekazywane do backendu.

## Docker Compose

Z katalogu głównego repozytorium uruchom cały stos:

```powershell
Copy-Item .env.example .env
# Ustaw POSTGRES_PASSWORD w pliku .env
docker compose up --build
```

Frontend będzie dostępny pod `http://localhost:5173`. W Compose `API_PROXY_TARGET` wskazuje na usługę `racemind-api`, nie na `localhost`.

| Parametr | Znaczenie |
| --- | --- |
| `VITE_API_BASE_URL` | publiczna ścieżka/adres API, domyślnie `/api` |
| `API_PROXY_TARGET` | adres uruchomionego backendu, lokalnie `http://localhost:5095` |
| `DEV_HOST` | host serwera Vite |
| `DEV_PORT` | port serwera Vite |
| `VITE_API_TIMEOUT_MS` | limit czasu pojedynczego żądania |

Dostępne sprawdzenia: `npm run typecheck`, `npm run lint`, `npm run format:check`, `npm run test` oraz `npm run build`.

Pierwszy zakres obejmuje rzeczywiste `/api/auth/login`, `/register`, `/refresh`, `/me` i `/logout`. Ekran po zalogowaniu jest neutralnym punktem przejściowym; następny etap doda bramkę i konfigurację Garmin.
