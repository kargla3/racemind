# RaceMind frontend

Frontend React + TypeScript znajduje się obok `backend/`. Sesja Bearer Identity jest przechowywana wyłącznie w pamięci przeglądarki. Po odświeżeniu strony trzeba zalogować się ponownie; tokeny nie trafiają do `localStorage`, `sessionStorage` ani URL.

## Uruchomienie

Wymagany jest Node.js 22 (plik `.nvmrc`). Skopiuj `.env.example` do `.env.local`, ustaw parametry i uruchom backend:

```bash
cp .env.example .env.local
npm ci
npm run dev
```

Frontend działa pod `http://localhost:5173`, a `/api` jest przekazywane do backendu.

| Parametr | Znaczenie |
| --- | --- |
| `VITE_API_BASE_URL` | publiczna ścieżka/adres API, domyślnie `/api` |
| `API_PROXY_TARGET` | adres uruchomionego backendu, lokalnie `http://localhost:5095` |
| `DEV_HOST` | host serwera Vite |
| `DEV_PORT` | port serwera Vite |
| `VITE_API_TIMEOUT_MS` | limit czasu pojedynczego żądania |

Dostępne sprawdzenia: `npm run typecheck`, `npm run lint`, `npm run format:check`, `npm run test` oraz `npm run build`.

Pierwszy zakres obejmuje rzeczywiste `/api/auth/login`, `/register`, `/refresh`, `/me` i `/logout`. Ekran po zalogowaniu jest neutralnym punktem przejściowym; następny etap doda bramkę i konfigurację Garmin.
