# RaceMind API

Compose znajduje się w katalogu głównym repozytorium. Polecenia `docker compose` wykonuj z root projektu, nie z `backend/`.

Backend wymaga .NET 10. Polecenia wykonuj z katalogu `backend/`.

## ASP.NET Core Identity i PostgreSQL

RaceMind używa ASP.NET Core Identity z EF Core/Npgsql. Użytkownicy, aktywności i zaszyfrowane poświadczenia Garmin są przechowywane w PostgreSQL. Identity API udostępnia chronione tokeny Bearer oraz refresh tokeny Data Protection; nie są to własne JWT.

Lokalnie ustaw connection string:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=racemind;Username=racemind;Password=<PASSWORD>" --project src/RaceMind.Api
```

Schemat odtwarzają migracje EF Core:

```powershell
dotnet tool restore
dotnet ef database update --project src/RaceMind.Infrastructure --startup-project src/RaceMind.Api
```

Nie używaj `EnsureCreated` i nie kasuj woluminu PostgreSQL. W produkcji migracje uruchamiaj jako kontrolowany krok wdrożenia. Key ring Data Protection musi być trwały i współdzielony między instancjami.

## Endpointy

RaceMind udostępnia dokładnie pięć endpointów uwierzytelniania: `POST /api/auth/register`, `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout` i `GET /api/auth/me`. Są obsługiwane przez cienki kontroler oraz adapter Identity; `MapIdentityApi` nie jest używane, więc endpointy 2FA, resetu hasła, potwierdzania e-maila i zarządzania kontem nie istnieją.

Żądania przeglądarkowe z nagłówkiem `X-RaceMind-Session: browser` otrzymują token dostępu w JSON i token odświeżający w sesyjnym ciasteczku `HttpOnly`. W tym trybie `POST /api/auth/refresh` korzysta z ciasteczka, a frontend wysyła pusty obiekt JSON. Klienci bez nagłówka otrzymują dotychczasową odpowiedź Bearer Identity i przekazują `refreshToken` w JSON.

Swagger działa w środowisku Development pod `/swagger`.

## Automatyczna synchronizacja Garmin

Pierwszy zapis klucza Garmin uruchamia w tle import całej dostępnej historii. Stan oczekującego importu jest zapisany w bazie, dzięki czemu po błędzie lub restarcie API można go ponowić bez dublowania już zapisanych treningów. Migracja jednorazowo uruchamia import historii również dla kont z istniejącym kluczem.

Po zakończeniu pełnego importu zadanie cykliczne sprawdza ostatnich siedem dni kalendarzowych według UTC i uwzględnia treningi z wyprzedzających stref czasowych. Kolejny cykl zaczyna się po 10 minutach od zakończenia poprzedniego. Dodatkowy zakres można pobrać przez `POST /api/garmin/import`.

## Predykcja

Moduł predykcji korzysta wyłącznie z zapisanych aktywności i nie wywołuje Garmina podczas obliczeń. Udostępnia:

- `GET /api/predictions/activities/{activityId}` — przeliczenie jednej aktywności wzorem Riegla,
- `GET /api/predictions/overview` — średnią ważoną maksymalnie trzech najlepszych źródeł dla każdego dystansu z ostatnich 90 dni,
- każdy poprawny bieg może być użyty jako referencja; użytkownik nie musi oznaczać benchmarku.

Domyślne cele to 5 km, 10 km, półmaraton i maraton. Wynik `insufficientData` oznacza brak poprawnych biegów w oknie; moduł nie tworzy sztucznej predykcji. `asOfActivityId` wyznacza moment oceny, ale nie wymaga oznaczenia tego biegu jako benchmark.

## Docker Compose

Z katalogu głównego skopiuj `.env.example` do `.env`, ustaw `POSTGRES_PASSWORD`, a następnie uruchom usługi:

```powershell
Copy-Item .env.example .env
docker compose up --build
```

Compose najpierw uruchamia jednorazowy kontener `racemind-migrations`, który wykonuje migracje EF Core, a dopiero potem API. API będzie dostępne pod `http://localhost:5095`. Compose zapewnia trwałe wolumeny PostgreSQL i kluczy Data Protection.

W środowisku produkcyjnym migracje uruchamiaj jako kontrolowany krok wdrożenia, a nie równolegle z wieloma instancjami API.

## Sprawdzanie

```powershell
dotnet restore
dotnet build --no-restore
dotnet test --no-build
dotnet format --verify-no-changes
```

