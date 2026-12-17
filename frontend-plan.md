# RaceMind — plan realizacji frontendu

## 1. Cel i kolejność prac

Zbuduj responsywny frontend w React i TypeScript, działający na telefonie oraz komputerze, docelowo instalowalny jako PWA. Interfejs ma być prosty, czytelny i inspirowany aplikacjami Apple: spokojne tło, wyraźna hierarchia tekstu, dużo przestrzeni i niewiele elementów na ekranie.

**Najpierw implementuj logowanie do rzeczywistego backendu**, następnie kontrolę obecności klucza Garmin. Docelowy przepływ po każdym udanym logowaniu to: pobranie użytkownika → sprawdzenie statusu połączenia → formularz klucza przy jego braku albo główna strona z timeline’em treningów przy zapisanym kluczu. Nie zaczynaj od wykresów ani atrap danych.

Kolejność funkcjonalna:

1. Fundament projektu, konfiguracja i minimalny zestaw wspólnych komponentów.
2. Logowanie, sesja, refresh, me i logout.
3. Sprawdzanie klucza po każdym loginie, formularz uzupełnienia i bramka wejścia do aplikacji — domknięcie pierwszego przepływu.
4. Rejestracja oraz układ aplikacji z dolną nawigacją: Treningi / Profil.
5. Timeline z kartami treningów, synchronizacja, szczegóły i predykcja z aktywności.
6. Profil ze statystykami i predykcją overview.
7. Instalowanie PWA i dopracowanie zachowania na telefonach.

Nie dodawaj terminów realizacji, AI, płatności, panelu administratora, 2FA ani odzyskiwania hasła w tym zakresie. Dane syntetyczne i odpowiedzi testowe są dozwolone wyłącznie w testach.

## 2. Stos technologiczny

| Obszar | Wybór |
| --- | --- |
| Interfejs | React + TypeScript z strict mode |
| Uruchamianie i build | Vite, szablon react-ts |
| Nawigacja | React Router, prosty routing SPA |
| Style | CSS Modules + centralne zmienne CSS |
| Formularze | React Hook Form + Zod |
| HTTP | Wspólny klient oparty na fetch |
| Sesja | AuthProvider + wydzielony sessionManager |
| Stan formularzy i ekranów | Lokalny stan React; bez Redux na początku |
| Testy | Vitest + React Testing Library; Playwright dla przepływu logowania |
| Spójność kodu | ESLint + Prettier |
| PWA | Manifest; service worker dopiero w odpowiednim etapie |

Nie dodawaj jednocześnie kilku bibliotek komponentów, stylowania ani zarządzania stanem. Bibliotekę wykresów wybierz dopiero przy implementacji statystyk. Cache danych serwerowych można dodać przy listach i statystykach; nie jest potrzebny do pierwszego formularza logowania.

Dobierz wzajemnie zgodne, stabilne wersje bibliotek i środowiska Node przy implementacji. Przypnij zależności lockfile i opisz wersję Node w .nvmrc oraz package.json.

## 3. Miejsce w repozytorium i struktura

Cały kod, konfiguracja narzędzi, testy i dokumentacja frontendu znajdują się w frontend/, obok backend/. Ten plan pozostaje w katalogu głównym jako frontend-plan.md. Istniejący plan.md opisuje backend.

Starsze instrukcje zabraniające tworzenia frontendu dotyczyły poprzedniego zakresu. Aktualne polecenie użytkownika dopuszcza frontend według tego planu. Nie przebudowuj z tego powodu backendu ani niezwiązanych modułów.

Struktura fundamentu i pierwszego przepływu (kolejne moduły opisano niżej):

```text
frontend/
├── public/
│   └── favicon.svg
├── src/
│   ├── app/
│   │   ├── App.tsx
│   │   ├── providers/
│   │   │   └── AppProviders.tsx
│   │   ├── router/
│   │   │   ├── router.tsx
│   │   │   ├── RequireAuth.tsx
│   │   │   ├── RequireGarminConnection.tsx
│   │   │   └── PublicOnlyRoute.tsx
│   │   ├── navigation/
│   │   │   ├── BottomNavigation.tsx
│   │   │   └── BottomNavigation.module.css
│   │   ├── pages/
│   │   │   └── ProfilePage.tsx
│   │   └── layouts/
│   │       ├── AuthLayout.tsx
│   │       ├── AuthLayout.module.css
│   │       ├── AppLayout.tsx
│   │       └── AppLayout.module.css
│   ├── config/
│   │   ├── app.config.ts
│   │   └── env.d.ts
│   ├── features/
│   │   ├── garmin/
│   │   │   ├── api/
│   │   │   │   ├── garmin.api.ts
│   │   │   │   └── garmin.contracts.ts
│   │   │   ├── model/
│   │   │   │   ├── GarminConnectionProvider.tsx
│   │   │   │   └── useGarminConnection.ts
│   │   │   ├── components/
│   │   │   │   └── GarminKeyForm.tsx
│   │   │   ├── pages/
│   │   │   │   └── GarminSetupPage.tsx
│   │   │   └── index.ts
│   │   └── auth/
│   │       ├── api/
│   │       │   ├── auth.api.ts
│   │       │   └── auth.contracts.ts
│   │       ├── model/
│   │       │   ├── AuthProvider.tsx
│   │       │   ├── auth.types.ts
│   │       │   ├── sessionManager.ts
│   │       │   ├── login.schema.ts
│   │       │   └── useAuth.ts
│   │       ├── components/
│   │       │   ├── LoginForm.tsx
│   │       │   └── LoginForm.module.css
│   │       ├── pages/
│   │       │   └── LoginPage.tsx
│   │       └── index.ts
│   ├── shared/
│   │   ├── api/
│   │   │   ├── httpClient.ts
│   │   │   ├── ApiError.ts
│   │   │   └── problemDetails.ts
│   │   ├── ui/
│   │   │   ├── Button/
│   │   │   │   ├── Button.tsx
│   │   │   │   └── Button.module.css
│   │   │   ├── TextField/
│   │   │   │   ├── TextField.tsx
│   │   │   │   └── TextField.module.css
│   │   │   ├── PasswordField/
│   │   │   ├── Card/
│   │   │   ├── Alert/
│   │   │   ├── Spinner/
│   │   │   └── index.ts
│   │   └── lib/
│   │       └── safeReturnPath.ts
│   ├── styles/
│   │   ├── tokens.css
│   │   ├── global.css
│   │   └── layout.css
│   ├── test/
│   │   └── setup.ts
│   ├── main.tsx
│   └── vite-env.d.ts
├── e2e/
│   └── auth.spec.ts
├── .env.example
├── .env.local                 # ignorowany przez Git
├── .gitignore
├── .nvmrc
├── .prettierrc.json
├── eslint.config.js
├── index.html
├── package.json
├── package-lock.json
├── tsconfig.json
├── tsconfig.app.json
├── tsconfig.node.json
├── vite.config.ts
├── vitest.config.ts
├── playwright.config.ts
└── README.md
```

Przy generowaniu przez Vite zachowaj sensowny aktualny układ jego plików konfiguracyjnych; lista nie wymaga przepisywania działającego szablonu. Testy jednostkowe umieszczaj obok testowanego pliku, np. sessionManager.test.ts.

W kolejnych etapach dodawaj poniższe moduły. Twórz pliki przy realizacji funkcji, bez pustych katalogów i niedziałających stron na zapas.

| Miejsce | Zawartość |
| --- | --- |
| features/activities/api | Odczyt paginowanej listy, szczegółów i DTO |
| features/activities/model | Stan paginacji, filtry i formatowanie prezentacji treningu |
| features/activities/components | ActivityCard, ActivityTimeline, ActivityDetails i ich CSS Modules |
| features/activities/pages | TimelinePage.tsx oraz ActivityDetailsPage.tsx |
| features/statistics | statistics.api.ts, kontrakty i StatisticsSection do profilu |
| features/predictions | predictions.api.ts, kontrakty, ActivityPredictionSection, OverviewPredictionSection i wspólne PredictionResults |
| app/pages/ProfilePage.tsx | Kompozycja danych użytkownika, statystyk, overview, statusu Garmin i wylogowania |

Profil jest kompozycją w app: składa sekcje z publicznych eksportów funkcji. Statistics nie importuje Predictions i odwrotnie. Widok szczegółów oraz jego sekcję predykcji składa warstwa app lub przekazuje ją jako element do układu szczegółów, bez cyklicznych zależności modułów.

### Odpowiedzialności

| Katalog | Co zawiera |
| --- | --- |
| app | Składanie aplikacji, providerów, routingu i układów stron |
| config | Jedyny punkt odczytu i walidacji publicznej konfiguracji aplikacji |
| features/auth | Kontrakty, stan i logika uwierzytelniania oraz jego ekrany |
| features/garmin | Status zapisanych poświadczeń, formularz klucza i synchronizacja |
| features/<funkcja> | Kod związany z konkretną funkcją, zamiast globalnych katalogów wszystkich hooków i serwisów |
| shared/api | Transport HTTP i wspólna interpretacja błędów, bez komponentów React |
| shared/ui | Wielokrotnego użytku komponenty bez wiedzy o Garminie, tokenach i endpointach |
| shared/lib | Małe współdzielone funkcje; nie magazyn całej logiki aplikacji |
| styles | Wspólny język wizualny: wartości, reset, tło, typografia i układ |

Zależności prowadzą od app do features i shared. Shared nie importuje modułów biznesowych ani app. Transport przyjmuje funkcje obsługi sesji przez konfigurację, zamiast importować AuthProvider. Unikaj cyklu httpClient → auth.api → httpClient: wywołania login/refresh korzystają z transportu bez automatycznego odnawiania.

## 4. Jedna konfiguracja parametrów uruchomienia

**Użytkownik edytuje jeden plik: frontend/.env.local.** Repozytorium zawiera frontend/.env.example z poniższym wzorem:

```dotenv
# Adres API widoczny dla przeglądarki. Bez końcowego ukośnika.
VITE_API_BASE_URL=/api

# Adres już uruchomionego backendu, używany tylko przez lokalne proxy Vite.
# Port jest przykładowy: dopasuj go do rzeczywistego launchSettings backendu.
API_PROXY_TARGET=http://localhost:5000

# Parametry serwera frontendu.
DEV_HOST=127.0.0.1
DEV_PORT=5173

# Timeout pojedynczego żądania HTTP, w milisekundach.
VITE_API_TIMEOUT_MS=15000
```

Zasady:

- vite.config.ts wczytuje ten sam plik przez loadEnv, waliduje DEV_HOST, DEV_PORT i API_PROXY_TARGET oraz przekazuje /api do backendu bez usuwania prefiksu. Założenie: backend udostępnia ścieżki /api/…; sprawdź je w OpenAPI.
- app.config.ts odczytuje i waliduje VITE_API_BASE_URL oraz VITE_API_TIMEOUT_MS. Tylko ten moduł odczytuje te wartości z import.meta.env.
- Komponenty i moduły funkcjonalne importują typowaną konfigurację. Nie powtarzają adresów, portów i timeoutów.
- Wymagaj poprawnego URL HTTP(S) backendu, dodatniego całkowitego timeoutu oraz portu 1–65535. Błędna konfiguracja daje czytelny błąd uruchomienia.
- W Vite ustaw strictPort, żeby zajęty port powodował jasny błąd zamiast cichej zmiany adresu.
- Parametry DEV_* i API_PROXY_TARGET waliduj i wymagaj tylko przy uruchamianiu serwera development. Produkcyjny build nie wymaga adresu lokalnego backendu i nie eksportuje tych parametrów do bundla.
- Wartości VITE_* trafiają do kodu przeglądarki. Nie umieszczaj tam haseł bazy, kluczy Garmin, tokenów ani innych sekretów.
- app.config.ts zawiera także stałe produktu, np. nazwę RaceMind i locale pl-PL; nie zamieniaj każdego ustawienia wizualnego w parametr środowiskowy.
- Pliki narzędzi, np. vite.config.ts, nadal istnieją. „Jedna konfiguracja” oznacza jedno miejsce zmiany parametrów uruchomienia, nie łączenie konfiguracji wszystkich narzędzi w jeden plik.

Uruchomienie po implementacji projektu, z katalogu frontend/:

```bash
cp .env.example .env.local
npm ci
npm run dev
```

Przed uruchomieniem ustaw API_PROXY_TARGET i uruchom istniejący backend według jego instrukcji. Powyższe polecenie uruchamia frontend i lokalne proxy; nie uruchamia PostgreSQL ani .NET i nie zmienia ich konfiguracji.

README ma zawierać te polecenia, wymagania Node oraz tabelę powyższych parametrów. Przy sprawdzaniu na telefonie ustaw DEV_HOST=0.0.0.0 i wejdź na adres komputera w sieci lokalnej. Proxy nadal łączy się z backendem z komputera, więc localhost w API_PROXY_TARGET nie wskazuje wtedy telefonu. Instalację PWA sprawdzaj na HTTPS; zwykły adres HTTP w LAN nie zastępuje bezpiecznego kontekstu.

VITE_* są podstawiane podczas builda. Produkcja otrzymuje te same publiczne parametry przez środowisko procesu budowania; ich zmiana wymaga ponownego builda. API_PROXY_TARGET i DEV_* dotyczą developmentu, nie stanowią produkcyjnego reverse proxy.

## 5. Jeden system wizualny

### Kierunek interfejsu

Inspiracja: czytelność i porządek aplikacji Apple, z własną identyfikacją RaceMind. Jasny motyw w pierwszej wersji. Delikatne szarości, białe powierzchnie, jeden niebieski akcent, oszczędne obramowania i cienie. Żadnych ciężkich gradientów, dekoracyjnych animacji ani rozbudowanych efektów szkła w formularzu logowania.

Interfejs i komunikaty po polsku, nazwy w kodzie po angielsku. Używaj systemowego fontu; nie pobieraj ani nie dołączaj plików San Francisco.

### Centralne wartości: src/styles/tokens.css

Punkt wyjścia dla tokenów:

```css
:root {
  color-scheme: light;

  --color-bg: #f5f5f7;
  --color-surface: #ffffff;
  --color-surface-muted: #ececf0;
  --color-text: #1d1d1f;
  --color-text-secondary: #5f6368;
  --color-border: #d1d1d6;
  --color-control-border: #76767b;
  --color-accent: #0066cc;
  --color-accent-hover: #0055aa;
  --color-on-accent: #ffffff;
  --color-danger: #b42318;
  --color-success: #176b3a;
  --color-focus: #0066cc;

  --font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif;
  --font-body: 1rem;
  --font-caption: 0.875rem;
  --font-title: 2rem;
  --line-height-body: 1.5;
  --font-weight-regular: 400;
  --font-weight-medium: 500;
  --font-weight-semibold: 600;

  --space-1: 0.25rem;
  --space-2: 0.5rem;
  --space-3: 0.75rem;
  --space-4: 1rem;
  --space-6: 1.5rem;
  --space-8: 2rem;
  --space-12: 3rem;

  --radius-control: 0.75rem;
  --radius-card: 1.25rem;
  --radius-pill: 999px;
  --border-width: 1px;
  --control-min-height: 2.75rem;
  --focus-width: 3px;
  --focus-offset: 3px;
  --auth-content-max-width: 26rem;
  --content-max-width: 75rem;
  --bottom-nav-height: 4rem;
  --shadow-card: 0 2px 12px rgb(0 0 0 / 4%);
  --motion-fast: 150ms;
}
```

Tokeny definiują wartości tylko w tym pliku. Zmiana koloru akcentu, tła, odstępów lub promienia ma aktualizować wszystkie korzystające z nich komponenty. Przyszły dark mode dodaje nadpisania tych samych semantycznych tokenów, a nie osobne kopie komponentów.

Podział stylów:

- tokens.css: kolory, typografia, odstępy, rozmiary kontrolek, promienie i ruch.
- global.css: reset, font, tło dokumentu, domyślny tekst, focus-visible i prefers-reduced-motion. Import raz w main.tsx.
- layout.css: wspólne kontenery i reguły responsywnego układu. Główny breakpoint nawigacji 48rem utrzymuj tutaj; nie powtarzaj go w każdej stronie.
- shared/ui/<Component>/<Component>.module.css: jedyne źródło wyglądu danego komponentu i jego wariantów.
- CSS Modules ekranu: wyłącznie jego kompozycja i lokalny układ. Nie kopiują wyglądu przycisków, pól i kart.

„Opisane w jednym miejscu” oznacza centralne tokeny oraz jedną implementację każdego wspólnego komponentu. Nie twórz jednego ogromnego arkusza ze stylami wszystkich przyszłych ekranów.

### Wspólne komponenty

| Komponent | Kontrakt i zachowanie |
| --- | --- |
| Button | Wariant primary, secondary, ghost i danger; rozmiar, fullWidth, loading, disabled. Natywny button, type=button domyślnie, jawny submit w formularzu |
| TextField | Widoczny label, id, pomoc, error, required, autocomplete i aria-describedby; wspólne stany focus/error/disabled |
| PasswordField | Bazuje na TextField, pokazuje/ukrywa hasło przez dostępny przycisk; nie przejmuje stylów pola do osobnej kopii |
| Card | Powierzchnia, promień, padding i opcjonalny nagłówek; bez narzuconej logiki biznesowej |
| Alert | Info/error/success, tekst i odpowiednia semantyka dostępności; błędy formularza widoczne w miejscu działania |
| Spinner | Wskaźnik oczekiwania z tekstową informacją dla czytnika ekranu |
| PredictionResults | Wspólna prezentacja dystansu, czasu i tempa w module predictions; używana pod treningiem i w profilu, z osobnym opisem znaczenia wyniku |

Nie opakowuj każdego div w osobny komponent. Dodawaj wspólne moduły dla powtarzalnego zachowania albo wyglądu.

### Dostępność i telefon

- Pola i główne przyciski mają obszar interakcji co najmniej 44 × 44 CSS px. Inputy mają font co najmniej 16 px.
- Zachowaj kontrast tekstu co najmniej 4.5:1; obramowania istotne do rozpoznania pól i wskaźnik focus także wymagają odpowiedniej widoczności. Kolor nie jest jedynym nośnikiem błędu.
- Obsługuj Tab, Enter, menedżery haseł i wklejanie hasła. Placeholder nie zastępuje label.
- Użyj width=device-width i viewport-fit=cover; uwzględnij env(safe-area-inset-*) w układzie aplikacji.
- Formularz ma się przewijać po otwarciu klawiatury; nie blokuj body sztywną wysokością 100vh. Używaj min-height: 100dvh z odpowiednim fallbackiem.
- Przy powiększeniu tekstu i szerokości 320 CSS px interfejs nie wymaga przewijania w poziomie.
- Nie wyłączaj zoomu użytkownika. Respektuj prefers-reduced-motion.

## 6. Pierwszy etap: rzeczywiste logowanie

### Uzgodnienie z istniejącym API

Przed kodowaniem sprawdź OpenAPI i implementację backendu. W dokumentach dostępnych do przygotowania planu nie ma jego aktualnego kodu. Poniższe ścieżki są oczekiwanym kontraktem, nie dowodem ich obecnego wdrożenia:

| Operacja | Oczekiwana ścieżka | Zastosowanie |
| --- | --- | --- |
| Login | POST /api/auth/login | Uwierzytelnienie i otrzymanie tokenów |
| Me | GET /api/auth/me | Bieżący użytkownik; źródło prawdy o tożsamości |
| Refresh | POST /api/auth/refresh | Odnowienie sesji |
| Logout | POST /api/auth/logout | Zakończenie sesji według kontraktu backendu |
| Register | POST /api/auth/register | Osobny następny etap |

Dopasuj nazwy i DTO do rzeczywistego API. Szczegóły endpointów trzymaj w auth.api.ts, a DTO w auth.contracts.ts. Nie wymyślaj dodatkowych pól, nie zakładaj struktury JWT i nie dekoduj tokenu Identity jako JWT. Nie wymagaj mapowania wszystkich gotowych endpointów Identity; zakres to wyłącznie powyższe operacje.

### Sposób przechowywania sesji w pierwszej wersji

Zachowaj istniejący Bearer Identity. Access token i refresh token przechowuj **wyłącznie w pamięci** sessionManager, bez localStorage, sessionStorage, IndexedDB i cache PWA. AuthProvider udostępnia status sesji i użytkownika, nie rozprowadza tokenów po komponentach UI.

Konsekwencja tej decyzji jest jawna: pełne przeładowanie strony, zamknięcie karty lub ponowne otwarcie PWA wymaga ponownego logowania. Nawigacja wewnątrz SPA zachowuje sesję. W tym etapie nie pokazuj opcji „Zapamiętaj mnie”.

Trwała sesja przeglądarkowa jest osobnym rozszerzeniem. Preferowany kierunek to odpowiednio skonfigurowane cookies HttpOnly po stronie backendu i ochrona CSRF. Nie można uzyskać HttpOnly przez kod React ani niejawnie przełączyć istniejącego Bearer API na cookies. Ten plan nie wymaga przebudowy backendu do rozpoczęcia frontendu.

### Ekran /login

- Nazwa RaceMind, nagłówek „Zaloguj się” i krótki opis.
- Widoczne pola „Adres e-mail” i „Hasło”.
- type=email, autocomplete=username; dla hasła autocomplete=current-password.
- Jeden główny przycisk „Zaloguj się”, z czytelnym stanem oczekiwania.
- Przycisk pokazania hasła nie wysyła formularza.
- Walidacja e-maila i obecności hasła; nie stosuj reguł tworzenia nowego hasła do logowania i nie usuwaj spacji z wpisanego hasła.
- Błędy przy polach oraz komunikat ogólny dla błędu logowania, sieci, timeoutu i ograniczenia prób.
- Nie ujawniaj na ekranie, czy podany e-mail istnieje. Nie wyświetlaj surowego wyjątku backendu.
- Nie dodawaj niedziałających linków odzyskania hasła, rejestracji, social login ani Apple login. Link rejestracji pojawia się po jej wdrożeniu.

Na komputerze formularz jest w karcie o szerokości do 26rem. Na telefonie zajmuje dostępną szerokość z bezpiecznymi marginesami; ważniejsza jest przestrzeń formularza niż dekoracyjna karta. Nie dodawaj drugiej kolumny marketingowej.

### Przepływ sesji

1. Po starcie aplikacja ma stan anonymous, jeśli nie ma sesji w pamięci. Stany modelu to anonymous, authenticating, authenticated, signingOut i error.
2. Login wysyła pojedyncze żądanie z danymi formularza. Zablokuj ponowne wysłanie podczas oczekiwania.
3. Po otrzymaniu tokenów przechowaj je w sessionManager i pobierz /me. Nie uznawaj samego wpisania e-maila za ustaloną tożsamość.
4. Po poprawnym /me pobierz z backendu status zapisanych poświadczeń Garmin. Dopiero po rozstrzygnięciu tego sprawdzenia pokaż formularz uzupełnienia klucza lub timeline. Ten odczyt wykonuj po każdym udanym loginie; nie ufaj statusowi poprzedniej sesji ani innego użytkownika. Nie pokazuj po drodze chwilowo timeline’u lub formularza.
5. Wygaśnięty access token może być odnawiany refresh tokenem w ramach otwartej sesji. Zapisuj expiresAt z expiresIn z odpowiedzi API; nie odczytuj daty z wnętrza tokenu.
6. Jeden sessionManager koordynuje refresh. Równoległe żądania czekają na tę samą obietnicę; nie wysyłają kilku odnowień.
7. Nie uruchamiaj refresh po błędnych danych logowania ani w odpowiedzi na błąd samego refresh. Nie twórz pętli ponowień.
8. Błąd potwierdzający nieważną sesję usuwa ją i kieruje na login. Timeout, brak sieci i 5xx to problemy łączności/usługi, a nie automatyczny dowód nieważnego hasła lub sesji.
9. Logout wywołuje API, po czym zawsze usuwa lokalną sesję oraz dane użytkownika, również przy błędzie sieci. Nie deklaruj zdalnego unieważnienia, jeśli żądanie się nie powiodło.
10. Po logout późna odpowiedź login/refresh/me nie może przywrócić użytkownika. Anuluj operacje lub kontroluj generację sesji; dotyczy to także ponownego zalogowania innym kontem.

### Routing i bramka Garmin

| Ścieżka interfejsu | Dostęp i przeznaczenie |
| --- | --- |
| /login | Formularz logowania; zalogowany przechodzi przez sprawdzenie statusu Garmin |
| /register | Rejestracja po wdrożeniu tej funkcji |
| / | Punkt wejścia: anonimowy → /login; zalogowany bez klucza → /garmin/setup; zalogowany z kluczem → /timeline |
| /garmin/setup | Formularz brakującego klucza; wymaga sesji, ale nie wymaga klucza |
| /timeline | Główna strona z kartami treningów; wymaga sesji i zapisanego klucza |
| /activities/:activityId | Szczegóły treningu, poniżej predykcja z tego treningu; wymaga sesji i klucza |
| /profile | Profil, statystyki, overview, status Garmin i logout; wymaga sesji i klucza |

Nie dodawaj osobnej trasy /account jako docelowej strony po loginie. Docelowy profil jest pod /profile, a domyślna strona po loginie to /timeline, jeśli klucz istnieje.

RequireAuth i RequireGarminConnection mają osobne zadania. Formularz /garmin/setup znajduje się poza bramką wymagającą klucza, żeby nie powodować pętli przekierowań. W trakcie odczytu statusu pokaż neutralny ekran oczekiwania. Przy błędzie odczytu pokaż błąd z ponowieniem oraz możliwością wylogowania; błąd sieci lub 5xx nie oznacza braku klucza.

Bramka sprawdza **obecność zapisanych poświadczeń w bazie backendu**, nie istnienie sekretu w przeglądarce ani powodzenie ostatniej synchronizacji. Stan formularza, localStorage lub flaga ustawiona po kliknięciu przycisku nie są źródłem prawdy. GET statusu nie musi wykonywać zewnętrznego połączenia z Garminem.

Stan statusu połączenia jest rozdzielony od sesji: unknown, loading, missing, present i error. Unieważniaj go po każdym nowym loginie, logout, zmianie konta oraz zapisie lub usunięciu klucza. Odpowiedź dotycząca starej sesji nie może otworzyć aplikacji dla nowego użytkownika. W ramach tej samej sesji współdziel odczyt między guardem i ekranami, bez sprawdzania w pętli przy każdym renderze.

Anonimowe wejście bezpośrednio na szczegóły lub profil kieruje na login. Zalogowany bez klucza trafia na setup również przy ręcznie wpisanym URL. Bezpieczny wewnętrzny return path można wykorzystać dopiero po przejściu bramki; domyślnie po loginie i zapisaniu klucza otwórz timeline. Nie akceptuj zewnętrznych URL ani ścieżek zaczynających się od //.

Nieznana ścieżka ma prosty ekran 404 z działającym powrotem. Guardy React służą nawigacji i UX; faktyczne uprawnienia zawsze egzekwuje backend.

## 7. Wspólny klient HTTP

- Jeden klient obsługuje bazowy URL, timeout, AbortSignal, JSON i ujednolicone ApiError.
- Rozróżnia status HTTP, błąd sieci, timeout i anulowanie. Poprawnie obsługuje 204 i odpowiedzi bez JSON.
- Odczytuje Problem Details i błędy walidacji, ale wyświetla kontrolowane komunikaty po polsku. Nie pokazuje stosów wyjątków.
- Wysyła Bearer tylko do zaufanego API skonfigurowanego dla aplikacji, nie do dowolnego URL przekazanego przez funkcję wywołującą.
- Login i refresh nie podlegają własnej automatycznej obsłudze 401. Nie ponawiaj automatycznie operacji zapisujących dane po niejednoznacznym błędzie transportu.
- Przy zwykłym chronionym odczycie dopuszczaj najwyżej jedno odnowienie i jedno powtórzenie po 401. Dla przyszłych mutacji preferuj odnowienie przed wysłaniem według expiresAt; politykę powtórzeń określ osobno.
- Anuluj zapytania po zmianie użytkownika i wyczyszczeniu sesji. Po dołączeniu cache klucze i czyszczenie muszą rozdzielać użytkowników.
- Nie loguj haseł, tokenów, poświadczeń Garmin ani pełnych odpowiedzi zdrowotnych. Nie przekazuj tokenów w URL.
- UI nie wywołuje fetch bezpośrednio. Formularz korzysta z useAuth, a auth.api korzysta z klienta transportowego.

## 8. Ekrany i przepływ po zalogowaniu

### Uzupełnienie klucza Garmin — /garmin/setup

Ten ekran pojawia się po **każdym logowaniu**, jeśli backend potwierdzi brak zapisanego klucza. Jeżeli klucz został zapisany wcześniej i nadal znajduje się w bazie, użytkownik nie wpisuje go ponownie. Nie jest to jednorazowy onboarding oznaczany flagą „ukończono”.

Widok zawiera:

- Nagłówek „Połącz Garmin” i krótkie wyjaśnienie, po co potrzebny jest klucz Personal API.
- Jedno maskowane pole klucza, możliwość wklejenia oraz pokazania/ukrycia wartości.
- Główny przycisk „Zapisz klucz” ze stanem zapisu.
- Błąd walidacji lub zapisu w miejscu formularza i możliwość wylogowania.

Nie pokazuj przycisku pomijania tego kroku ani nie otwieraj timeline’u lub profilu przed zapisaniem klucza. Dolny pasek aplikacji nie jest wyświetlany na tym ekranie; logout pozostaje dostępny bez niego.

Klucz przesyłaj wyłącznie do własnego backendu przez HTTPS w produkcji. Nie kontaktuj się z Garminem bezpośrednio z przeglądarki. Nie utrwalaj klucza w konfiguracji, URL, logach ani magazynach przeglądarki. Po potwierdzonym zapisie usuń wartość z formularza i odśwież status połączenia w backendzie. Dopiero status potwierdzający obecność poświadczeń odblokowuje aplikację i kieruje domyślnie na /timeline.

Jeśli zapis mógł się powieść, ale odczyt statusu się nie udał, umożliw ponowienie odczytu bez żądania ponownego wpisania i bez automatycznego powtarzania zapisu. Nie prezentuj potwierdzonego połączenia, jeśli backend potwierdził tylko zapis.

Zapisany, ale wygasły albo odrzucony przez Garmina klucz to inna sytuacja niż brak klucza. Pokaż komunikat o problemie i możliwość wymiany klucza w profilu; nie usuwaj poświadczeń automatycznie i nie zamieniaj każdego błędu synchronizacji w wymuszony setup.

### Główna strona — /timeline

Główny widok po zalogowaniu z kluczem to chronologiczny timeline treningów. Najnowsze znajdują się na górze; przy jednakowym czasie porządek jest stabilny według identyfikatora. Można grupować po dacie, bez rozbudowanych ozdobników.

Każdy trening jest osobną ramką, opartą na wspólnym Card i komponencie ActivityCard. Pokaż:

| Informacja | Prezentacja |
| --- | --- |
| Nazwa i rodzaj aktywności | Nagłówek karty, czytelna ikona z etykietą sportu |
| Data i godzina | Lokalny czas użytkownika |
| Dystans | Kilometry z odpowiednią precyzją |
| Czas | Czytelny czas trwania z jawną, spójną podstawą elapsed |
| Średnie tempo | min/km dla biegu, obliczone lub odczytane zgodnie z kontraktem API |
| Średnie tętno | bpm, jeżeli dostępne |

Nie wypełniaj karty pełną telemetrią. Dla sportów innych niż bieg dopasuj podstawowe metryki, np. prędkość zamiast tempa, bez ukrywania zaimportowanych aktywności. Brak danych nie jest zerem.

Karta ma działający link do /activities/{id}, dostępny dotykiem i klawiaturą. Nie zagnieżdżaj przycisków wewnątrz linku obejmującego kartę. Powrót ze szczegółów powinien zachować załadowane strony i pozycję przewijania timeline’u w obrębie sesji.

Pobieraj listę stronicowaną z API. „Załaduj więcej” może być pierwszą prostą realizacją; nie pobieraj całej historii i nie wywołuj endpointu predykcji osobno dla każdej karty. Pokaż niezależnie stan ładowania, błąd z ponowieniem, koniec listy oraz pustą historię.

Sam zapis klucza nie oznacza, że aktywności zostały już zaimportowane. Przy pustej historii pokaż to wprost i udostępnij „Synchronizuj”, jeśli backend obsługuje import. Stan synchronizacji prezentuj na timeline’ie i w profilu. Nie uruchamiaj wielokrotnie importu przez renderowanie strony. Gdy import jest zadaniem w tle, pokaż jego rzeczywisty status; nie wymyślaj procentu postępu.

Po zakończonym imporcie odśwież początek timeline’u, statystyki i overview. Błąd synchronizacji nie ukrywa już zapisanych treningów.

### Szczegóły treningu — /activities/:activityId

Kolejność ekranu:

1. Powrót do timeline’u, nazwa, sport oraz data i godzina treningu.
2. Podstawowe metryki: dystans, elapsed, tempo, tętno i przewyższenia, jeśli dostępne.
3. Opis aktywności i pozostałe dostępne szczegóły w czytelnych sekcjach, np. tętno, dynamika biegu, moc i obciążenie. Nie renderuj surowego JSON ani pustych sekcji.
4. **Pod szczegółami sekcja „Predykcja z tego treningu”.**

Sekcja predykcji pobiera GET /api/predictions/activities/{activityId} po otwarciu prawidłowej aktywności biegowej i pokazuje wyniki dla 5 km, 10 km, półmaratonu i maratonu: dystans, czas oraz tempo. Używa wyłącznie odpowiedzi backendu. Nie pobiera overview w miejsce wyniku pojedynczej aktywności i nie łączy go z innymi treningami.

Dodaj krótkie objaśnienie: to ekwiwalent tego wysiłku, a spokojny bieg nie jest maksymalnym wynikiem zawodów. Obsłuż insufficientData i 422 jako brak możliwości wyliczenia, z przyczyną. Dla aktywności niebiegowej pokaż informację o dostępności predykcji tylko dla biegów, bez błędnego przeliczania innego sportu.

Szczegóły i predykcja mają osobne stany ładowania/błędu. Niedostępna predykcja nie usuwa szczegółów treningu; można ponowić wyłącznie jej odczyt. Cudza albo nieistniejąca aktywność daje ekran 404, bez ujawniania danych.

### Dolny pasek nawigacji

W AppLayout umieść wspólny BottomNavigation z dokładnie dwoma elementami:

| Etykieta | Trasa | Zawartość |
| --- | --- | --- |
| Treningi | /timeline | Główna strona z timeline’em |
| Profil | /profile | Konto, statystyki i overview |

Pasek jest na dole również w szerszym układzie desktopowym, z treścią ograniczoną do wspólnej szerokości. Nie zastępuj go dodatkowym sidebar’em. Użyj ikon z etykietami tekstowymi i wyraźnego aktywnego elementu. To nawigacja między stronami: semantyczny nav i linki, a nie komponent ARIA tabs wymagający innego zachowania klawiatury. Aktywny link ma aria-current.

Pasek jest widoczny na timeline’ie, profilu i szczegółach aktywności. Szczegóły pozostają w sekcji Treningi. Nie pokazuj go na loginie, rejestracji ani setupie klucza.

Wysokość pochodzi z --bottom-nav-height, a dolny odstęp uwzględnia safe-area-inset-bottom. AppLayout rezerwuje tyle miejsca pod treścią, żeby ostatnia karta i predykcja nie były zasłonięte przez pasek. Wygląd nawigacji jest zdefiniowany raz w BottomNavigation.module.css z użyciem centralnych tokenów, a nie osobno na każdej stronie.

### Profil — /profile

Profil składa sekcje w następującej kolejności:

1. Dane konta z /me, przede wszystkim e-mail; pozostałe pola tylko jeśli faktycznie są w API.
2. **Statystyki treningowe** z backendu: liczba aktywności, dystans, czas i średnie tempo oraz podsumowania tygodniowe zgodne z kontraktem. Domyślnie pokaż ostatnie cztery tygodnie; parametry zakresu dopasuj do rzeczywistego API.
3. **„Obecne możliwości” — predykcja overview** dla 5 km, 10 km, półmaratonu i maratonu, domyślnie z 90 dni.
4. Status Garmin i akcje wymiany klucza/synchronizacji zgodne z dostępnym API.
5. Wylogowanie.

Overview pobiera GET /api/predictions/overview?windowDays=90. Pokaż datę oceny zwróconą przez backend — odpowiada ona zakończeniu najnowszego treningu, a nie automatycznie dzisiejszej dacie. Przy dłuższej przerwie nie podpisuj starej oceny jako aktualnej na dziś. Dostępne źródła i ostrzeżenia pokaż w krótkim rozwijanym opisie, bez zasypywania technicznymi wagami.

Statystyki i overview pobierają się niezależnie. Błąd jednej sekcji nie blokuje konta, drugiej sekcji ani wylogowania. Brak treningów oznacza czytelny pusty stan statystyk oraz brak prognozy, bez wymyślonych zer lub czasów.

W profilu można wymienić klucz, ale nigdy odczytać istniejący sekret. Jeżeli backend udostępnia usunięcie klucza i użytkownik je wykona, unieważnij status i skieruj na /garmin/setup, ponieważ po usunięciu nie jest już spełniony warunek wejścia do głównych ekranów. Nie kasuj przy tym zaimportowanych aktywności.

### Kontrakty danych i podział odpowiedzialności

Sprawdź istniejące OpenAPI przed wdrożeniem. Oczekiwane operacje wynikające z uzgodnionego backendu:

| Operacja | Endpoint do potwierdzenia w kodzie |
| --- | --- |
| Obecność zapisanych poświadczeń bez sekretu | GET /api/garmin/connection |
| Dodanie/wymiana klucza | PUT /api/garmin/connection |
| Import aktywności | POST /api/garmin/import |
| Lista treningów | GET /api/activities |
| Szczegóły | GET /api/activities/{id} |
| Statystyki tygodniowe | GET /api/statistics/weekly |
| Predykcja z jednego treningu | GET /api/predictions/activities/{activityId} |
| Predykcja obecnych możliwości | GET /api/predictions/overview?windowDays=90 |

Nie zakładaj nazwy pola typu hasApiKey ani formatu paginacji, jeśli nie istnieją w kontrakcie. Status musi jednoznacznie odróżniać brak poświadczeń od błędu i nie zawierać sekretu. Jeżeli API nie zapewnia koniecznej operacji, opisz konkretną lukę i potrzebną zmianę; nie zastępuj jej wymyśloną odpowiedzią frontendu.

Frontend nie implementuje własnego Riegla ani selekcji najlepszych treningów i nie odtwarza statystyk przez pobranie całej historii. Daty z API zachowują semantykę UTC, a prezentacja uwzględnia strefę użytkownika. Wspólne formatowanie dystansu, czasu i tempa zapobiega różnicom między kartą, szczegółami i profilem.

Starszy dokument opisujący regresję HR nie definiuje aktualnego UX predykcji; obowiązują nowsze uzgodnienia z użytkownikiem i rzeczywisty kontrakt dwóch endpointów.

### Rejestracja

Dodaj /register, formularz e-mail/hasło/potwierdzenie hasła i walidację zgodną z polityką backendu. Potwierdzenie hasła jest lokalnym polem, chyba że API jawnie wymaga go w DTO. Po sukcesie pokaż potwierdzenie i przejście do logowania; nie zakładaj, że register zwraca tokeny. Po późniejszym loginie zawsze obowiązuje ta sama kontrola obecności klucza. Ponownie użyj TextField, PasswordField, Button, Alert i AuthLayout.

## 9. PWA i wdrożenie

Po działającym logowaniu i rzeczywistych ekranach dodaj manifest, ikony, start_url, scope, theme_color i display=standalone. Zapewnij HTTPS i sprawdź dodanie do ekranu głównego na Androidzie oraz iOS. Instrukcja instalacji zależy od przeglądarki; nie zakładaj wspólnego programowego przycisku instalacji na wszystkich urządzeniach.

Service worker, jeżeli zostanie dodany, obsługuje wyłącznie statyczną powłokę i kontrolowaną aktualizację wersji. Nie cache’uje /api, nagłówków Authorization, login, refresh, me ani danych zdrowotnych. Bez internetu pokaż czytelny stan niedostępności danych, bez fikcyjnego sukcesu. Ekran wylogowania i błędy nie mogą odsłaniać danych poprzedniego użytkownika.

Frontend można publikować jako statyczny build na Netlify. Backend .NET działa na osobnym odpowiednim hostingu. Dla produkcyjnego /api skonfiguruj rzeczywiste reverse proxy u dostawcy hostingu; lokalne proxy Vite nie działa po zbudowaniu dist. Alternatywny bezpośredni adres API wymaga jawnego CORS z dozwolonym originem frontendu.

Dla routingu SPA dodaj fallback do index.html dla tras interfejsu, z regułą /api przed fallbackiem. Brakujący endpoint API ma dać błąd API, nie HTML strony. Nie umieszczaj prawdziwych tokenów i kluczy w przykładach konfiguracji wdrożenia.

## 10. Standard kodu i testy

- Komponenty i pliki komponentów: PascalCase. Hooki: useSomething. Zmienne i funkcje: camelCase.
- Funkcyjne komponenty React, named exports, jawne typy propsów i brak any bez uzasadnienia.
- Nie kopiuj konwencji C# do TypeScript. Styl TypeScript i CSS egzekwują wspólne ESLint i Prettier.
- Nie umieszczaj logiki sesji i HTTP w JSX strony. Efekty muszą być bezpieczne przy ponownym uruchomieniu w StrictMode.
- Testuj zachowania i granice modułów, nie wewnętrzne szczegóły CSS ani każdy prosty wrapper.

Najważniejsze sprawdzenia pierwszego etapu:

1. Poprawny login → /me → status Garmin: brak klucza prowadzi na setup, obecny klucz na timeline. Sprawdzenie wykonuje się po każdym nowym loginie, bez dziedziczenia statusu innego konta.
2. Niepoprawne dane, walidacja, brak sieci, timeout, 429 i 5xx mają odrębne właściwe zachowanie.
3. Formularz nie wysyła się podwójnie; Enter i menedżer haseł działają.
4. Równoległe 401 powodują jedno odnowienie; nieważny refresh kończy sesję, a błąd sieci nie jest mylony z nieważnym hasłem.
5. Logout czyści dane; późna odpowiedź nie przywraca sesji. Kolejne konto nie widzi danych poprzedniego.
6. Chroniona trasa nie pokazuje treści anonimowo; return path nie pozwala na zewnętrzne przekierowanie.
7. Pełne przeładowanie strony wymaga loginu zgodnie z wariantem sesji w pamięci; nigdzie nie zapisują się tokeny w trwałym magazynie.
8. Układ działa przy szerokości 320, 390 i 1440 px, powiększeniu tekstu oraz nawigacji klawiaturą.
9. Co najmniej jeden smoke test z rzeczywistym backendem potwierdza login, me, status Garmin, zapis klucza i logout. Atrapy HTTP w testach nie są dowodem działania integracji.

Sprawdzenia głównych ekranów:

- Brak klucza po kolejnym loginie ponownie wymusza setup; zapisany klucz go pomija. Błąd pobrania statusu nie udaje braku klucza. Bezpośredni URL nie omija bramki.
- Zapis klucza odświeża status i odblokowuje aplikację. Późne odpowiedzi starej sesji nie zmieniają nowego konta, a odczyt statusu nie ujawnia sekretu.
- Timeline pokazuje właściwe karty, kolejność i paginację; brak danych, błąd listy oraz nieudany import mają osobne stany. Powrót ze szczegółów przywraca pozycję.
- Dolny pasek ma dwie pozycje, właściwy stan aktywny także w szczegółach oraz rezerwę miejsca nad safe area. Nie zasłania ostatniej treści.
- Szczegóły używają wyłącznie predykcji po activityId. Profil używa overview. Błąd predykcji nie usuwa pozostałych danych ekranu.
- Profil niezależnie pokazuje statystyki i overview, właściwą datę oceny oraz komunikaty insufficientData. Usunięcie klucza, jeśli wdrożone, kieruje na setup bez kasowania treningów.

Wymagane skrypty package.json:

```text
npm run dev          # Vite z jednym zestawem parametrów .env.local
npm run build        # typecheck + build produkcyjny
npm run preview      # lokalny podgląd builda; nie zastępuje produkcyjnego proxy
npm run typecheck
npm run lint
npm run format:check
npm run test         # testy jednostkowe, tryb jednorazowy
npm run test:e2e
```

Dla E2E używaj konta i środowiska testowego. Poświadczenia testów dostarcza mechanizm sekretów uruchamiającego test, nie publiczne VITE_*. Nie automatyzuj kasowania kont ani danych produkcyjnych.

## 11. Kryterium ukończenia pierwszego etapu

- Projekt uruchamia się według README po ustawieniu jednego pliku parametrów frontendu i uruchomieniu backendu.
- Formularz łączy się z prawdziwym API; działają login, me, refresh i logout.
- Po loginie jest rzeczywisty odczyt statusu Garmin, formularz brakującego klucza i prawidłowe przekierowanie. Nie ma chwilowego ujawnienia głównych ekranów przed rozstrzygnięciem statusu.
- Kolory, typografia, odstępy i warianty kontrolek mają jedno źródło; nie ma kopii stylów przycisków w ekranach.
- Wygląd jest spójny i wygodny na telefonie oraz komputerze.
- Błędy i ograniczenie trwałości sesji są jawne; brak sekretnych wartości w konfiguracji publicznej.
- Build, typowanie, lint, formatowanie i odpowiednie testy przechodzą. Raport odróżnia testy z atrapami od sprawdzenia rzeczywistego backendu.

### Kryteria ukończenia docelowego przepływu aplikacji

- Z kluczem użytkownik otwiera timeline z prawdziwymi kartami treningów; bez klucza przy każdym loginie otrzymuje formularz uzupełnienia.
- Kliknięcie karty otwiera szczegóły, a pod nimi wynik endpointu predykcji pojedynczej aktywności.
- Dolny pasek przełącza między Treningami i Profilem oraz jest spójny we wszystkich głównych ekranach.
- Profil pokazuje rzeczywiste statystyki i wynik overview z datą oceny, a także umożliwia logout i zarządzanie kluczem zgodnie z zakresem API.
- Nie ma martwych linków, demonstracyjnych danych, udawanego potwierdzenia połączenia ani wspólnego stanu różnych użytkowników.

## 12. Dokumentacja referencyjna

- [Vite — zmienne środowiskowe i ich ekspozycja w przeglądarce](https://vite.dev/guide/env-and-mode)
- [Vite — lokalne proxy i parametry serwera](https://vite.dev/config/server-options)
- [React Router — routing SPA](https://reactrouter.com/start/declarative/routing)
- [Microsoft — Identity dla SPA, Bearer i cookies](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0)
- [Apple Human Interface Guidelines](https://developer.apple.com/design/human-interface-guidelines/)
- [MDN — instalowalne PWA](https://developer.mozilla.org/en-US/docs/Web/Progressive_web_apps/Guides/Making_PWAs_installable)

Wartości tokenów, struktura katalogów i kolejność etapów są decyzjami projektu RaceMind, nie wymaganiami narzucanymi przez Apple ani React.
