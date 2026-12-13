# RaceMind API

Backend wymaga SDK .NET 10 lub nowszego. Wszystkie polecenia wykonuj z katalogu `backend/`.

```powershell
dotnet restore
dotnet build --no-restore
dotnet test --no-build
dotnet format --verify-no-changes
```

## Firebase Authentication i Swagger UI

1. W konsoli Firebase włącz dostawcę **Email/Password** w **Authentication → Sign-in method**.
2. Skopiuj **Web API Key** projektu Firebase do .NET User Secrets.

   ```powershell
   dotnet user-secrets set "Firebase:ApiKey" "<FIREBASE_WEB_API_KEY>" --project src/RaceMind.Api
   dotnet user-secrets set "Firebase:ProjectId" "<FIREBASE_PROJECT_ID>" --project src/RaceMind.Api
   ```

   W innym środowisku przekaż ustawienie `Firebase__ApiKey` przez konfigurację środowiska. W razie braku klucza operacje uwierzytelniania zwracają `503`.
3. Uruchom aplikację poleceniem `dotnet run --project src/RaceMind.Api` i otwórz [Swagger UI](http://localhost:5095/swagger/index.html).
4. Wybierz **Try it out** dla `POST /api/auth/register` i podaj e-mail oraz hasło w polach `email` i `password`. Sprawdź `POST /api/auth/login` z danymi utworzonego konta.

Obie operacje są publiczne i zwracają `idToken`, `refreshToken` oraz `expiresIn` w sekundach. `GET /health`, rejestracja i logowanie są publiczne. Pozostałe endpointy, w tym `GET /api/auth/me`, wymagają nagłówka `Authorization: Bearer <idToken>`. `GET /api/auth/me` zwraca UID odczytany wyłącznie ze zweryfikowanego tokenu Firebase. Dokumentacja Swagger jest dostępna w środowisku `Development`.

| Kod | Znaczenie |
| --- | --- |
| 201 | Konto utworzone, tokeny zwrócone |
| 200 | Logowanie zakończone, tokeny zwrócone |
| 400 | Błąd walidacji, w tym odrzucenie hasła przez politykę Firebase |
| 401 | Niepoprawne dane logowania lub wyłączone konto |
| 409 | E-mail jest już używany przy rejestracji |
| 429 | Przekroczony limit prób. Nagłówek `Retry-After` jest zwracany, gdy czas jest znany |
| 502 | Nieoczekiwana odpowiedź Firebase |
| 503 | Firebase jest niedostępny lub wymaga poprawnej konfiguracji |

Rejestracja i logowanie mają wspólny limit 10 żądań na minutę na adres IP połączenia. `GET /health` sprawdza dostępność procesu API.

Testy jednostkowe adaptera HTTP korzystają z kontrolowanego `HttpMessageHandler` i działają bez połączenia z Firebase.

Szczegóły protokołu opisuje [Firebase Authentication REST API](https://firebase.google.com/docs/reference/rest/auth).

## Uruchomienie w Dockerze

Compose uruchamia API na porcie `5095` hosta. Obraz nie zawiera sekretów ani pliku konta serwisowego.

1. Utwórz plik `.env` na podstawie `.env.example` i wpisz Web API Key oraz Project ID Firebase.
2. Umieść plik konta serwisowego poza repozytorium, domyślnie jako
   `backend/secrets/firebase-service-account.json`, albo ustaw własną ścieżkę w
   `FIREBASE_SERVICE_ACCOUNT_FILE`.
3. Z katalogu `backend/` zbuduj i uruchom usługę:

   ```powershell
   Copy-Item .env.example .env
   New-Item -ItemType Directory -Force secrets
   docker compose up --build
   ```

   API będzie dostępne pod `http://localhost:5095`, a Swagger pod
   `http://localhost:5095/swagger/index.html`.

Compose montuje nazwany wolumen `dataprotection-keys`, dzięki czemu klucze ASP.NET Data
Protection pozostają dostępne po restarcie kontenera. Nie usuwaj tego wolumenu, jeśli w
Firestore są zapisane zaszyfrowane klucze Garmin.

## Poświadczenia Garmin

Poświadczenia Garmin są zarządzane przez chronione endpointy:

- `PUT /api/garmin/connection` z body `{ "apiKey": "..." }` zapisuje lub wymienia klucz,
- `GET /api/garmin/connection` zwraca wyłącznie status i wersję poświadczeń,
- `DELETE /api/garmin/connection` usuwa zapis bieżącego użytkownika.

Klucz jest szyfrowany przez ASP.NET Core Data Protection przed zapisem w Firestore. Serwer potrzebuje `Firebase:ProjectId`, dostępu do Firestore przez Application Default Credentials oraz trwałego key ring Data Protection. Klucz Garmin i jego szyfrogram nie są zwracane w odpowiedziach.

## Import i odczyt aktywności

Import jest uruchamiany ręcznie dla zakresu dat i pobiera stronicowaną listę aktywności z Garmina:

```http
POST /api/garmin/import
Content-Type: application/json

{ "from": "2026-01-01", "toExclusive": "2026-02-01" }
```

Znormalizowane dane są zapisywane w Firestore pod `users/{uid}/activities/{activityKey}`.
Pełne szczegóły nie są archiwizowane; są pobierane z Garmina na żądanie:

- `GET /api/activities` — stronicowana lista aktywności z Firestore; filtr typu przez `sportTypeKey`,
- `GET /api/activities/{activityKey}` — dane znormalizowane z Firestore,
- `GET /api/activities/{activityKey}/details` — pełne szczegóły z Garmina.
