# RaceMind — model i obsługa poświadczeń Garmin

## 1. Cel

Minimalny model poświadczeń użytkownika jest przechowywany w PostgreSQL. Konta, hasła i tożsamość obsługuje ASP.NET Core Identity. Każdy użytkownik może zapisać własny Garmin Personal API Key. Dokument nie zawiera rzeczywistych sekretów ani danych treningowych.

W repozytorium umieść ten plik jako backend/docs/credentials.md. Nie używaj kolekcji, ścieżek dokumentów ani identyfikatorów Firebase.

## 2. Rodzaje danych uwierzytelniających

| Element | Rola | Przechowywanie |
| --- | --- | --- |
| UserId | Własny Guid konta Identity | Klucz użytkownika Identity i FK poświadczeń |
| Hasło RaceMind | Logowanie | Wyłącznie hash zarządzany przez Identity; nigdy tekst jawny ani własny format hasha |
| Tokeny Identity | Dostęp do RaceMind i odnowienie sesji | Standardowy mechanizm Identity; nie są częścią wiersza Garmin |
| Garmin Personal API Key | Uzyskiwanie tokenu dostępu do danych Garmin | Zaszyfrowany w garmin_credentials |
| Garmin access token | Zapytania do Garmin | Cache pamięciowy według UserId i wersji poświadczeń |
| Materiał szyfrujący / key ring | Ochrona poświadczeń i, zależnie od konfiguracji, tokenów Identity | Trwały, chroniony i współdzielony magazyn kluczy backendu |
| Connection string PostgreSQL | Dostęp backendu do bazy | User Secrets lub mechanizm sekretów hostingu, poza repozytorium |

Wbudowane tokeny Bearer Identity nie są JWT. Tożsamość RaceMind i token dostępu Garmin są niezależne. Nie zapisuj tokenów Identity w tabeli poświadczeń Garmin.

## 3. Minimalny model relacyjny

Tabela: **garmin_credentials**. Jeden wiersz na użytkownika.

| Kolumna PostgreSQL | Typ | Odpowiednik C# | Znaczenie |
| --- | --- | --- | --- |
| user_id | uuid, PK i FK | Guid UserId | Odwołanie do AspNetUsers.Id |
| encrypted_api_key | text, NOT NULL | string EncryptedApiKey | Kompletny chroniony zapis klucza |
| credential_version | uuid, NOT NULL | Guid CredentialVersion | Nowy identyfikator przy dodaniu lub wymianie klucza |
| updated_at | timestamptz, NOT NULL | DateTime UpdatedAtUtc | Czas ostatniego zapisu w UTC |

Relacja: ApplicationUser 1 → 0..1 GarminCredentials. UserId jest zarazem kluczem głównym, więc baza uniemożliwia kilka niezależnych wierszy Garmin jednego użytkownika. Nie dodawaj osobnego Id ani jawnego klucza.

ApplicationUser korzysta z IdentityUser<Guid>. Zachowaj domyślną tabelę AspNetUsers i mapuj FK przez EF Core. Usunięcie poświadczeń nigdy nie usuwa użytkownika; przy usuwaniu użytkownika poświadczenia mogą być usuwane kaskadowo zgodnie z uzgodnioną polityką kont.

Konfiguracja tabeli i FK należy do Infrastructure/Persistence/Configurations, a jej utworzenie do migracji EF Core. Model aplikacyjny i interfejsy nie zależą od Npgsql ani DbContext.

## 4. Czego nie zapisujemy

- Access tokenu Garmin i jego ważności w tej tabeli.
- Tokenów sesji RaceMind, hasła i poświadczeń połączenia z bazą.
- Flagi isConnected: istnienie wiersza oznacza zapisane poświadczenia, nie potwierdzenie ich aktualnej ważności.
- Treningów i dodatkowego profilu sportowego.
- Wymyślonej daty wygaśnięcia klucza, jeśli Garmin jej nie udostępnia.

Wersja poświadczeń rozpoznaje zmianę klucza użytkownika; nie zastępuje identyfikatora klucza kryptograficznego użytego do szyfrowania.

## 5. Ochrona klucza

- ISecretProtector zapewnia odwracalną ochronę z poufnością i integralnością; hash ani Base64 nie wystarczą.
- Korzystaj ze sprawdzonej biblioteki, np. ASP.NET Core Data Protection. Powiąż chronioną wartość z UserId, np. przez osobny purpose; nie twórz własnej kryptografii.
- EncryptedApiKey zawiera kompletny chroniony zapis wygenerowany przez adapter. Pozostałe warstwy nie rozkładają go na elementy.
- Key ring jest trwały, chroniony i dostępny dla wszystkich instancji backendu. Utrata go może uniemożliwić odczyt istniejących poświadczeń i tokenów.
- Materiał pozwalający odszyfrować dane nie jest przechowywany jawnie obok szyfrogramów w tej samej bazie. Użyj mechanizmu sekretów hostingu lub ochrony zewnętrznym kluczem. Nie commituj kluczy i lokalnych katalogów danych.
- Użytkownik może używać wyłącznie własnych poświadczeń. UserId pobieraj przez ICurrentUser, nie z publicznego body, query ani adresu.
- Nie zwracaj klucza, szyfrogramu ani tokenu Garmin w API i nie loguj treści operacji zapisu.

## 6. Interfejsy

| Interfejs | Odpowiedzialność |
| --- | --- |
| ICurrentUser | Guid bieżącego użytkownika z uwierzytelnionych claims |
| IGarminConnectionService | Logika dodania, wymiany, statusu i usunięcia |
| IGarminCredentialStore | Zapytania i zapis EF Core w zakresie właściciela |
| ISecretProtector | Ochrona klucza w kontekście właściciela |
| IGarminTokenProvider | Token Garmin i cache oparty o UserId oraz CredentialVersion |

IGarminCredentialStore nie wywołuje Garmin API. Serwis nie dostaje DbContext ani typów dostawcy. Nie twórz ogólnego repozytorium CRUD do obsługi tego przypadku.

## 7. Zapis i wymiana

1. Zweryfikuj sesję Identity i pobierz UserId.
2. Zweryfikuj wejście: klucz nie może być pusty ani przekraczać uzasadnionych limitów rozmiaru żądania.
3. Zaszyfruj klucz dla UserId i wygeneruj nową CredentialVersion.
4. Zapisz wszystkie pola w jednej operacji lub krótkiej transakcji.
5. Po udanym zapisie unieważnij cache poprzedniej wersji i zwróć potwierdzenie bez sekretów.

Początkowo wdrażamy samą komunikację z bazą. Zapisany klucz nie jest wtedy przedstawiany jako zweryfikowane połączenie. Po dołączeniu Garmin przed punktem 4 uzyskaj token z nowego klucza; błąd nie może nadpisać działających poświadczeń.

Unikalność egzekwuje PK user_id. CredentialVersion oznacz jako token współbieżności EF Core albo zastosuj równoważny warunkowy zapis. Obsłuż konflikt równoległego utworzenia i DbUpdateConcurrencyException jawnie, bez cichego nadpisania nowszego klucza. Warunkowa aktualizacja musi sprawdzać wersję odczytaną przed operacją; nie wystarczy ustawienie nowego GUID.

Nie trzymaj transakcji otwartej podczas wywołania Garmin. Przy błędzie szyfrowania, walidacji, weryfikacji lub zapisu poprzedni wiersz pozostaje nienaruszony.

## 8. Odczyt, tokeny i usuwanie

- Status sprawdza własny wiersz bez odszyfrowania klucza i nie oznacza poprawności dostępu Garmin.
- Backend odszyfrowuje klucz tylko na potrzeby uzyskania tokenu.
- Cache i blokady odnawiania są rozdzielone według UserId i CredentialVersion.
- Access token Garmin może wygasnąć. Nowy uzyskuje się z zapisanego klucza; nie jest to refresh token Identity.
- Usunięcie poświadczeń usuwa wiersz i cache; operacja jest idempotentna.
- Ponowne dodanie otrzymuje nowy GUID. Wymiana lub usunięcie uniemożliwiają dalsze zatwierdzanie operacji starej wersji.
- Dla zapisu wyników importu sprawdzaj wersję w tej samej transakcji, która zatwierdza dane. Zastosuj odpowiednią blokadę/warunkowy zapis, aby kontrola wersji nie miała luki między sprawdzeniem a zapisem.
- Usunięcie lokalne nie unieważnia automatycznie klucza po stronie Garmin i nie usuwa danych treningowych ani konta Identity.

## 9. Endpointy

| Endpoint | Zachowanie |
| --- | --- |
| PUT /api/garmin/connection | Zapis lub wymiana własnego klucza |
| GET /api/garmin/connection | Informacja o zapisanych poświadczeniach bez ich zawartości |
| DELETE /api/garmin/connection | Usunięcie własnego wiersza i cache |
| POST /api/garmin/test | Docelowy test tokenu i odczytu Garmin |

Każdy wymaga uwierzytelnienia Identity. Publiczny kontrakt nie przyjmuje UserId. Błąd klucza Garmin nie oznacza błędu sesji RaceMind. Dokładne pola DTO ustalamy oddzielnie; nie zwracaj encji EF jako odpowiedzi.

## 10. Weryfikacja

- Migracja tworzy tabelę i FK w rzeczywistym PostgreSQL.
- Użytkownik zapisuje, zastępuje, sprawdza status i usuwa własny klucz.
- Wiersz ma cztery uzgodnione kolumny; w bazie nie ma jawnego klucza.
- Klucz można odszyfrować po restarcie aplikacji.
- Dwa konta nie mogą odczytać ani nadpisać swoich poświadczeń wzajemnie.
- Szyfrogram nie działa w kontekście innego UserId.
- Równoległe utworzenia i wymiany nie omijają unikalności ani kontroli wersji.
- Błąd nie niszczy poprzednich poświadczeń.
- Import starej wersji nie zatwierdza danych po usunięciu lub wymianie klucza.
- Usunięcie i ponowne dodanie nie wykorzystuje starego cache.
- Odpowiedzi i logi nie ujawniają sekretów.

Testy repozytorium uruchamiaj na PostgreSQL w Testcontainers lub izolowanej bazie. Testy adaptera kryptograficznego sprawdzają rzeczywiste szyfrowanie; testy serwisów mogą podstawiać interfejsy.

## 11. Migracja danych i źródła

Przy przenoszeniu istniejących poświadczeń ze starego UID przygotuj mapowanie do nowego UserId Identity oraz ponowne szyfrowanie z właściwym kontekstem. Zachowaj możliwość odtworzenia poprzedniego stanu do czasu potwierdzenia migracji. Jeśli istnieją wyłącznie dane lokalne niewymagające zachowania, opisz ten fakt zamiast implementować pozorny migrator.

- [ASP.NET Core Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity?view=aspnetcore-10.0)
- [Identity API i tokeny](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0)
- [Npgsql EF Core](https://www.npgsql.org/efcore/)
- [ASP.NET Core Data Protection](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/introduction?view=aspnetcore-10.0)
- [Garmin Personal API FAQ](https://developer.garmin.com/gc-developer-program/personal/personal-faq/)
