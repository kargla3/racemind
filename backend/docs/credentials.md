# RaceMind — model i obsługa poświadczeń Garmin

## Cel dokumentu

Ten dokument definiuje uzgodniony, minimalny sposób przechowywania poświadczeń Garmin użytkownika. Nie opisuje modelu treningów i nie zawiera rzeczywistych sekretów. W repozytorium umieść go pod ścieżką `backend/docs/credentials.md`.

Każdy zarejestrowany użytkownik RaceMind może zapisać własny Garmin Personal API Key. Backend przypisuje go do UID ze zweryfikowanego tokenu Firebase, szyfruje i zapisuje w Cloud Firestore.

## Rodzaje poświadczeń i ich role

| Element | Do czego służy | Gdzie jest przechowywany |
| --- | --- | --- |
| UID Firebase | Identyfikuje właściciela danych; sam nie jest sekretem ani dowodem zalogowania | Wynika ze zweryfikowanego ID tokenu i wskazuje ścieżkę dokumentu |
| Firebase ID token | Uwierzytelnia żądania użytkownika do RaceMind | Klient przesyła go w nagłówku Bearer; nie zapisujemy go w dokumencie Garmin |
| Garmin Personal API Key | Umożliwia backendowi uzyskiwanie tokenów dostępu do danych Garmin właściciela | Wyłącznie jako zaszyfrowana wartość w dokumencie użytkownika |
| Garmin access token | Służy do wykonywania zapytań do Garmin API | W pamięci backendu, oddzielnie dla UID i wersji poświadczeń |
| Materiał szyfrujący | Chroni zapisane klucze Garmin | Po stronie serwera, poza Firestore i repozytorium, w bezpiecznym magazynie kluczy lub sekretów |
| Poświadczenia serwerowe Firebase | Pozwalają backendowi korzystać z usług Firebase zgodnie z uprawnieniami IAM | Tożsamość usługi i ADC albo bezpieczna konfiguracja serwera; nigdy dokument użytkownika |

Klucz Garmin i token Firebase pełnią różne role. Firebase potwierdza, kto korzysta z RaceMind; zapisany klucz Garmin pozwala pobierać dane tej osoby z zewnętrznej usługi.

## Ścieżka w Cloud Firestore

```text
users/{firebaseUid}/integrations/garmin
```

To adres dokumentu w bazie, nie endpoint HTTP:

| Fragment | Znaczenie |
| --- | --- |
| users | Kolekcja użytkowników |
| {firebaseUid} | Identyfikator dokumentu konkretnego użytkownika |
| integrations | Podkolekcja integracji tego użytkownika |
| garmin | Dokument poświadczeń Garmin |

UID wynika ze ścieżki, dlatego nie powielamy go jako pola dokumentu. Backend zawsze wyznacza ścieżkę na podstawie zweryfikowanej tożsamości. Klient nie wybiera właściciela w body, query ani URL endpointu zarządzania własnym połączeniem.

## Minimalny model dokumentu

| Pole | Typ w Firestore | Działanie |
| --- | --- | --- |
| encryptedApiKey | string | Kompletny chroniony zapis klucza wygenerowany przez ISecretProtector |
| credentialVersion | string | Nowy GUID przy dodaniu lub wymianie klucza; pozwala rozpoznać nieaktualne poświadczenia i unieważnić cache |
| updatedAt | timestamp | Czas ostatniego zapisu, ustawiany po stronie backendu w UTC |

Ilustracja zawartości, wyłącznie z placeholderami:

```json
{
  "encryptedApiKey": "<chroniony-zapis-klucza>",
  "credentialVersion": "<guid>",
  "updatedAt": "<timestamp>"
}
```

W Firestore updatedAt ma być wartością timestamp, nie tekstem z przykładu. Ustawiaj ją przez znacznik czasu serwera Firestore albo kontrolowany czas UTC backendu, nigdy na podstawie czasu przesłanego przez klienta.

Nie dodawaj teraz access tokenu, daty jego ważności, flagi isConnected, pól treningowych ani dodatkowego profilu użytkownika. Wersja poświadczeń nie jest identyfikatorem materiału szyfrującego: to osobne pojęcia.

## Szyfrowanie i dostęp

- Backend musi odzyskać oryginalny klucz, dlatego stosuj szyfrowanie odwracalne, nie samo hashowanie.
- ISecretProtector zapewnia poufność i integralność przy użyciu sprawdzonej biblioteki lub zarządzanej usługi kryptograficznej. Base64 samo w sobie nie jest szyfrowaniem.
- Ochronę powiąż z UID właściciela, aby skopiowany szyfrogram nie był poprawnym poświadczeniem innego użytkownika.
- encryptedApiKey zawiera metadane wymagane przez wybrany mechanizm odszyfrowania; nie projektuj własnego formatu kryptograficznego.
- Materiał odszyfrowujący nie może znajdować się obok szyfrogramu w Firestore ani w repozytorium. Zachowuj możliwość odczytu po restarcie i ponownym wdrożeniu.
- Jeśli adapter używa ASP.NET Core Data Protection, key ring musi być trwały, współdzielony między instancjami i chroniony. Nie usuwaj starych kluczy, dopóki są potrzebne do odszyfrowania zapisanych danych.
- Tylko backend ma dostęp do zapisanego dokumentu; bezpośredni dostęp klienta jest zablokowany regułami. Serwerowy klient Firestore omija Security Rules, więc backend sam egzekwuje UID właściciela.
- Klucz ani jego szyfrogram nie wracają w odpowiedziach HTTP i nie trafiają do logów. Wyłącz logowanie treści żądań zawierających klucz.

## Odpowiedzialności interfejsów

| Interfejs | Odpowiedzialność |
| --- | --- |
| ICurrentUser | Udostępnia UID zweryfikowanego użytkownika |
| IGarminConnectionService | Koordynuje zapis, odczyt stanu, wymianę i usunięcie własnego połączenia |
| IGarminCredentialStore | Odczytuje, zapisuje i usuwa zaszyfrowany dokument w zakresie właściciela |
| ISecretProtector | Chroni i odszyfrowuje klucz w kontekście właściciela |
| IGarminTokenProvider | Po dodaniu komunikacji Garmin uzyskuje token z odszyfrowanego klucza i zarządza jego cache |

IGarminCredentialStore nie wywołuje Garmin API. Szczegóły Firestore pozostają w Infrastructure. Application nie zależy od klas SDK, np. Firestore Timestamp.

## Dodanie i wymiana klucza

1. Użytkownik loguje się do RaceMind i przesyła własny klucz przez HTTPS do chronionego endpointu.
2. Backend wyznacza UID z tokenu Firebase i sprawdza poprawność wejścia.
3. ISecretProtector szyfruje klucz w kontekście tego UID.
4. Backend generuje nową credentialVersion i zapisuje wszystkie trzy pola atomowo.
5. Backend unieważnia cache poprzedniej wersji i zwraca jedynie potwierdzenie operacji.

Nie zmieniaj istniejącego dokumentu, jeśli szyfrowanie lub zapis nowego klucza się nie powiedzie. Używaj wersji lub preconditions przy operacjach wymagających ochrony przed zapisem na podstawie nieaktualnego odczytu.

### Najpierw baza, następnie Garmin

W pierwszym etapie implementujemy wyłącznie przechowywanie poświadczeń. Istnienie dokumentu oznacza wtedy **zapisany klucz, bez potwierdzenia jego poprawności w Garmin API**. Nie zwracaj informacji connected lub verified na podstawie samego istnienia dokumentu.

Gdy klient Garmin będzie gotowy, przed zapisem lub wymianą dodatkowo uzyskaj token z nowego klucza. Dopiero po udanej weryfikacji zatwierdź zmianę dokumentu. Nieudana weryfikacja pozostawia wcześniejsze poświadczenia bez zmian. Wywołanie Garmin wykonuj przed transakcją zapisu, nie w jej wnętrzu.

Nie dodawaj produkcyjnego walidatora zawsze zwracającego sukces ani sztucznych odpowiedzi API. Rozdziel test trwałego zapisu od testu rzeczywistego dostępu Garmin.

## Odczyt i użycie

- Odczyt statusu sprawdza wyłącznie dokument bieżącego użytkownika i nie odszyfrowuje klucza bez potrzeby.
- Dostęp do Garmin wymaga pobrania własnego dokumentu, odszyfrowania klucza i uzyskania tokenu.
- Cache i koordynację odnowienia tokenów rozdzielaj według pary UID i credentialVersion.
- Access token nie jest zapisywany w tym dokumencie. Po restarcie backend uzyskuje nowy z klucza.
- Przed użyciem wyniku operacji zależnej od poświadczeń sprawdź, czy dokument nadal istnieje i ma tę samą wersję. Wymiana lub usunięcie nie może zostać cofnięte przez zaległą operację.
- Klucz Garmin i access token mają własne zasady wygaśnięcia. Wygaśnięcie tokenu obsługuje backend; nieważny klucz wymaga wymiany przez użytkownika. Nie zgaduj daty ważności klucza, jeśli Garmin jej nie udostępnia.

## Usunięcie

- Usuń własny dokument i unieważnij odpowiadający mu cache tokenu.
- Powtórzone usunięcie może zakończyć się sukcesem także wtedy, gdy dokument już nie istnieje.
- Zatrzymaj dalsze użycie starej wersji; ponowne dodanie otrzymuje nowy GUID.
- Nie usuwaj przy tej operacji konta Firebase ani danych treningowych.
- Usunięcie w RaceMind nie oznacza unieważnienia klucza w Garmin Connect. Użytkownik zarządza nim również po stronie Garmin.

## Endpointy RaceMind

| Endpoint | Zachowanie |
| --- | --- |
| PUT /api/garmin/connection | Zapis lub wymiana własnego klucza; po implementacji klienta Garmin poprzedzone jego weryfikacją |
| GET /api/garmin/connection | Odczyt informacji o zapisanych poświadczeniach, bez klucza, szyfrogramu i tokenów |
| DELETE /api/garmin/connection | Usunięcie własnych poświadczeń i cache |
| POST /api/garmin/test | Docelowy test tokenu i odczytu Garmin; nie należy do etapu samego zapisu w bazie |

Wszystkie endpointy wymagają tokenu Firebase. UID nie jest parametrem publicznego kontraktu. Dokładne pola DTO ustalimy osobno; powyższy dokument uzgadnia model przechowywania i zachowanie, nie pełne kontrakty HTTP.

## Weryfikacja

- Użytkownik może zapisać, zastąpić, odczytać status i usunąć własne poświadczenia.
- Dokument ma dokładnie uzgodnione pola, a w Firestore nie pojawia się jawny klucz.
- Zapisane poświadczenia można odszyfrować po restarcie backendu.
- Dwaj użytkownicy nie mogą odczytać ani nadpisać swoich poświadczeń wzajemnie.
- Skopiowany szyfrogram nie jest poprawny w kontekście innego UID.
- Wymiana zmienia credentialVersion i unieważnia stary cache.
- Błąd szyfrowania, zapisu lub docelowej weryfikacji Garmin nie niszczy wcześniejszego dokumentu.
- Usunięcie i ponowne dodanie nie pozwala wykorzystać cache starego połączenia.
- Odpowiedzi i logi nie ujawniają klucza, szyfrogramu ani tokenu Garmin.
- Testy repozytorium korzystają z Firestore Emulator; testy kryptografii sprawdzają rzeczywisty adapter. Testy serwisów mogą podstawiać zależności interfejsowe.

## Dokumentacja dostawców

- [Firebase — weryfikacja ID tokenów](https://firebase.google.com/docs/auth/admin/verify-id-tokens)
- [Firestore — odczyt i zapis z serwera](https://firebase.google.com/docs/firestore/client/libraries)
- [Garmin Personal API FAQ](https://developer.garmin.com/gc-developer-program/personal/personal-faq/)

Warunki używania Garmin Personal API, w tym ograniczenia komercyjnej obsługi wielu użytkowników, pozostają opisane w planie. Ten dokument nie zmienia ich ani modelu dostępu do usług dostawcy.
