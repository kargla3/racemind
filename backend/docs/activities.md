# RaceMind — model aktywności i organizacja PostgreSQL

## 1. Decyzja architektoniczna

Przechowuj szeroki model treningu w PostgreSQL przez EF Core i Npgsql, a pełne odpowiedzi źródłowe i oryginalny plik w prywatnym magazynie plików za interfejsem. Nie używaj Firebase ani Firestore. Nowe analizy można dodać przez ponowne przetworzenie źródeł bez ponownego pobierania całej historii z Garmina.

Dokument określa docelowy kierunek modelowania na podstawie oficjalnego kontraktu Personal API. Dostępność pomiarów i niejednoznaczne jednostki trzeba potwierdzić na danych konkretnego konta. Relacyjny model poświadczeń opisany w credentials.md pozostaje niezależny. W repozytorium umieść ten plik w backend/docs/activities.md.

Nazwy pól RaceMind w tym dokumencie są propozycją własnego kontraktu. Nie są kopiami nazw i struktur Garmin. Model domenowy nazwij Activity, ponieważ zapis dostawcy obejmuje zarówno zawody, jak i zwykłe treningi. Początkowo importujemy bieganie; zachowujemy typ i podtyp dla późniejszej rozbudowy.

## 2. Co zostało sprawdzone w Garmin API

Analiza obejmuje OpenAPI 3.0.1, Garmin Connect Personal API 1.0.0, osadzone w oficjalnym bundle strony Swaggera, oraz oficjalny klient Python z organizacji Garmin. Nie wykonywano żądań z kluczem użytkownika.

| Operacja Garmin GET | Zastosowanie |
| --- | --- |
| /activitylist-service/activities/search/activities | Stronicowana lista podsumowań i wybór aktywności do importu |
| /activity-service/activity/{activityId} | Szczegóły jednej aktywności |
| /activity-service/activity/{activityId}/workouts | Związany trening strukturalny i jego kroki, gdy dostępne |
| /download-service/files/activity/{activityId} | Pobranie oryginalnego zapisu w archiwum ZIP |
| /activity-service/activity/activityTypes/simple | Słownik rodzajów sportu i podtypów |

Ważne obserwacje z kontraktu:

- Lista i szczegóły są różnymi reprezentacjami. Nie zastępuj bogatszego zapisu listą przy kolejnym imporcie.
- Pola są zależne od urządzenia, sportu i aktywności; brak listy required w schemacie nie daje gwarancji kompletności.
- Część nazw i jednostek różni się między odpowiedziami.
- Filtry dat listy są inkluzywne i dotyczą czasu lokalnego aktywności; nie odpowiadają bezpośrednio zakresowi UTC RaceMind.
- Domyślne wykluczanie dzieci aktywności wielosportowych może pominąć etap biegowy. Strategię importu trzeba ustalić jawnie.

Plik oryginalny nie zastępuje odpowiedzi JSON: późniejsze zmiany nazwy, opisu i innych danych Connect mogą wymagać odświeżenia szczegółów. Nie zakładaj, że każdy ZIP zawiera FIT ani że plik zawiera wszystkie metryki interfejsu Garmin Connect.

## 3. Trzy warstwy przechowywania

| Warstwa | Zawartość | Miejsce |
| --- | --- | --- |
| Model znormalizowany | Tożsamość, czas, podstawowe miary i szerokie grupy metryk | Tabela activities: kolumny relacyjne i jsonb |
| Dane powtarzalne | Splity, powiązane jednostki strukturalne, manifesty artefaktów | Osobne tabele z FK do activities |
| Pełne źródła | Pełny element listy, szczegóły JSON, workouts JSON i oryginalny ZIP | Prywatny magazyn przez IActivityArtifactStore |

Nie przenoś dawnego ograniczenia 1 MiB dokumentu do projektu SQL. O rozdzieleniu decydują zapytania, rozmiar danych i koszt aktualizacji. Nie zapisuj binarnych plików jako Base64 w jsonb ani nie dodawaj jednego wiersza SQL na każdą sekundę treningu bez konkretnej potrzeby.

Lokalny magazyn plików może być trwałym katalogiem ignorowanym w Git. Produkcyjnie użyj magazynu zgodnego z S3 lub trwałego woluminu, niezależnego od Firebase i Google Cloud Storage. Efemeryczny katalog kontenera nie jest wystarczający.

## 4. Tabele, klucze i relacje

| Tabela | Tożsamość i relacje | Zawartość |
| --- | --- | --- |
| AspNetUsers | Guid Id zarządzany przez Identity | Konta aplikacji |
| garmin_credentials | UserId jako PK i FK do AspNetUsers | Poświadczenia według credentials.md |
| activities | Guid Id, UserId FK do AspNetUsers | Jeden zapis aktywności dla właściciela |
| activity_split_summaries | Guid Id i ActivityId FK | Podsumowania fragmentów, identyfikator rewizji i klucz fragmentu |
| activity_workouts | Guid Id i ActivityId FK | Powiązane jednostki strukturalne, indeks i definicja kroków |
| activity_artifacts | Guid Id i ActivityId FK | Metadane prywatnych źródeł, typ zasobu i hash |

Własne tabele i kolumny mają jawne mapowanie snake_case. Nazwy tabel Identity pozostają domyślne. Klucz właściciela to UserId z Identity, nie UID zewnętrznego dostawcy. Nie twórz drugiej tabeli kont dublującej Identity.

activities ma unikalne ograniczenie **(user_id, provider, source_activity_id)**. Id nadaje backend; source_activity_id jest tekstem zachowującym dokładną wartość identyfikatora Garmin. Powtórzenie importu aktualizuje ten sam wiersz, także przy równoległych żądaniach.

Nie używaj CredentialVersion w unikalności aktywności: wymiana klucza nie tworzy nowego treningu. Dla ścieżek plików activityKey może być deterministycznym SHA-256 tekstu "garmin:" + sourceActivityId; nie musi być kluczem głównym tabeli SQL.

Przy każdym zapytaniu filtruj właściciela. Tabele podrzędne autoryzuj przez powiązanie z activities.UserId, nie tylko przez znajomość ich Id. Sam FK nie zastępuje kontroli uprawnień.

Po podłączeniu innego konta Garmin zachowaj źródłowego właściciela i jawnie rozstrzygnij mieszanie historii. Nie kasuj ani nie przypisuj historii innemu użytkownikowi aplikacji.

Dla dzieci rewizji wymuś unikalność ActivityId + RevisionId + stabilny klucz źródłowy, ewentualnie indeks w danej odpowiedzi. Jeśli dostawca nie zapewnia stabilnego ID, nie wymyślaj globalnej tożsamości fragmentu. Sposób zastępowania zestawu musi usuwać stare dane lub przełączać rewizję atomowo.

Manifest artefaktu ma unikalność ActivityId + ResourceKind + ContentHash. Usuwanie aktywności może kaskadowo usuwać wiersze zależne, lecz usunięcie plików jest oddzielną, jawną operacją.

### Podział kolumn activities

Jako zwykłe kolumny zapisz co najmniej Id, UserId, Provider, SourceActivityId, SourceUserId, Name, Description, SportTypeKey, ParentSportTypeId, EventTypeKey, StartedAtUtc, EndedAtUtc, LocalDate, TimeZoneId, DistanceMeters oraz trzy czasy trwania. Pola importu potrzebne do spójności i wersjonowania również mają jawne mapowanie.

Opcjonalne rozbudowane grupy miar, np. heartRate, running, power, training, fitness, energy, hydration, respiration, stress, stamina i performance, mapuj jako typowane wartości/complex types do kolumn jsonb. Dane wykorzystywane do filtrowania lub agregacji w SQL można wypromować do zwykłych kolumn przez migrację.

Nie kopiuj tego samego pomiaru jednocześnie do kilku niezależnie aktualizowanych kolumn i JSON. Właściwości modeli mogą być pogrupowane w C#, mimo że podstawowe miary mają płaskie kolumny SQL. To konfiguracja EF Core, nie zmiana ich znaczenia.

## 5. Model Activity — typy i zasady

- Identyfikatory dostawcy: string; zapobiega to utracie precyzji po stronie JavaScript.
- Miary: nullable double; zliczenia: nullable long; flagi: nullable bool.
- Chwile UTC: DateTime z Kind=Utc lub DateTimeOffset z offsetem zero, mapowane do timestamptz. PostgreSQL nie zachowuje w tym typie nazwy strefy; TimeZoneId musi pozostać osobnym tekstem.
- Lokalna data: DateOnly mapowany do date. Oryginalny lokalny tekst czasu i identyfikator strefy: text, bez udawania UTC.
- Podstawowe wartości: kolumny relacyjne; rozbudowane struktury tematyczne: typowane jsonb. W EF Core 10 preferuj mapowanie complex types z ToJson zgodnie z Npgsql; sprawdź generowanie SQL i śledzenie zmian w testach.
- Wymagane są Id, UserId, provider, sourceActivityId, schemaVersion i metadane importu. Brak lub błąd kluczowej daty blokuje publikację na zwykłej liście dat; zachowaj źródło i błąd importu zamiast wymyślać datę.
- Pozostałe wartości są opcjonalne. Nie zapisuj zera jako zamiennika brakującego pomiaru.
- Nie wprowadzaj twardego enum dla słowników Garmin; zachowuj nieznane klucze i identyfikatory.

### Identyfikacja i klasyfikacja

Własny Id i UserId są Guid; poniższe identyfikatory źródłowe pozostają string. Nazwy camelCase opisują logiczny kontrakt, a konfiguracja EF Core mapuje je na kolumny SQL.

| Proponowane pole | Znaczenie |
| --- | --- |
| schemaVersion | Wersja własnego modelu normalizacji; fizyczny schemat SQL zmieniają migracje EF Core |
| provider | Garmin jako źródło |
| sourceActivityId | Oryginalny identyfikator aktywności |
| sourceActivityUuid | Dodatkowy identyfikator, jeśli dostępny |
| sourceUserId | Źródłowy identyfikator właściciela Garmin, jeśli zwrócony |
| name, description | Nazwa i notatka użytkownika |
| sport.typeId, sport.typeKey, sport.parentTypeId | Rodzaj i hierarchia sportu |
| event.typeKey | Klasyfikacja zdarzenia, np. zawody |
| relationship.parentSourceActivityId, relationship.isMultisportParent | Powiązania wielosportowe |
| flags.isManual, flags.isFavorite, flags.isPersonalRecord | Charakterystyka wpisu |
| flags.isOriginal, flags.isTrimmed, flags.isElevationCorrected | Informacje o obróbce danych |

Ręcznie wpisane aktywności i etapy wielosportowe pozostają oznaczone. Przy agregacji nie sumuj jednocześnie rodzica i jego dzieci.

### Czas

| Proponowane pole | Znaczenie |
| --- | --- |
| time.startedAtUtc, time.endedAtUtc | Rzeczywiste chwile rozpoczęcia i zakończenia, jeśli dostawca je udostępnia |
| time.startLocalText, time.localDate | Oryginalny czas lokalny i lokalna data treningu |
| time.timeZoneId, time.utcOffsetSeconds | Strefa IANA i offset w chwili aktywności, jeśli da się je wiarygodnie ustalić |
| time.timerDurationSeconds | Czas timera, odrębny od czasu całkowitego |
| time.elapsedDurationSeconds | Czas od początku do końca wraz z przerwami |
| time.movingDurationSeconds | Czas ruchu |

Nie redukuj tych trzech czasów do jednego pola Duration. Predykcja wyniku zawodów korzysta z czasu całkowitego; statystyki muszą jasno określać wybraną podstawę czasu.

Część dat UTC dostawcy nie zawiera Z ani offsetu. Parsuj je jako UTC na podstawie kontraktu pola, a nie lokalnych ustawień komputera. Lokalnego tekstu bez strefy nie przeliczaj na UTC na podstawie strefy hosta. Nie wyliczaj końca z czasu ruchu.

### Dystans, prędkość i teren

| Proponowane pola | Jednostki i przeznaczenie |
| --- | --- |
| distanceMeters | Dystans |
| speed.averageMetersPerSecond, speed.averageMovingMetersPerSecond, speed.maxMetersPerSecond | Prędkości o jawnie różnych podstawach czasu |
| speed.gradeAdjustedAverageMetersPerSecond | Prędkość skorygowana o nachylenie, jeśli dostarczona |
| elevation.gainMeters, elevation.lossMeters | Suma podejść i zejść |
| elevation.minMeters, elevation.maxMeters, elevation.averageMeters | Wysokości |
| location.name, location.start, location.end | Nazwa miejsca i opcjonalne współrzędne początku i końca jako liczby; bez zależności od GeoPoint dostawcy |
| environment.minTemperatureCelsius, environment.maxTemperatureCelsius, environment.averageTemperatureCelsius | Temperatura z aktywności, nie automatycznie pogoda otoczenia |
| surface.unpavedPercent | Udział nieutwardzonej nawierzchni, jeśli zwrócony |

Tempo min/km wyliczaj w warstwie prezentacji z jawnie wybranej prędkości albo z czasu i dystansu. Zmiana podstawy czasu nie może być ukryta w jednym polu averagePace.

### Tętno, kadencja i dynamika biegu

| Proponowane pola | Jednostki i przeznaczenie |
| --- | --- |
| heartRate.averageBpm, heartRate.minBpm, heartRate.maxBpm | Tętno |
| heartRate.recoveryBpm | Pomiar tętna regeneracyjnego, nie czas potrzebny na regenerację |
| heartRate.zoneDurationsSeconds | Mała mapa czasu w strefach; bez dopisywania współczesnych granic historycznym treningom |
| running.averageCadenceStepsPerMinute, running.maxCadenceStepsPerMinute | Kadencja biegu |
| running.steps | Liczba kroków |
| running.averageStrideLengthMeters | Długość kroku/stride zgodna z definicją dostawcy |
| running.averageGroundContactMilliseconds | Czas kontaktu z podłożem |
| running.averageVerticalOscillationMeters | Oscylacja pionowa |
| running.stepSpeedLossMeters, running.stepSpeedLossPercent | Dostępne wskaźniki straty prędkości kroku |
| running.verticalRatioSourceValue, running.groundContactBalanceSourceValue | Wartości zachowane bez niepotwierdzonej interpretacji skali |

Nie mnoż kadencji automatycznie przez dwa. Nie uznawaj równowagi kontaktu za procent lewej nogi bez potwierdzenia definicji źródła. Nie zamieniaj surowego wskaźnika vertical ratio na procent bez weryfikacji skali.

### Moc, obciążenie i sprawność

| Proponowane pola | Znaczenie |
| --- | --- |
| power.averageWatts, power.minWatts, power.maxWatts, power.normalizedWatts | Moc |
| power.best20MinuteAverageWatts, power.thresholdWatts | Dostępne podsumowania mocy |
| power.zoneDurationsSeconds | Mała mapa czasu w strefach mocy |
| power.bestAverageWattsByWindowSeconds | Mapa najlepszej średniej mocy dla okien udostępnionych przez dostawcę |
| training.aerobicEffect, training.anaerobicEffect | Efekt treningu |
| training.effectLabel, training.aerobicEffectMessage, training.anaerobicEffectMessage | Klasyfikacje dostawcy |
| training.load, training.stressScore | Dostępne wskaźniki obciążenia |
| training.intensityFactorSourceValue, training.intensityFactorSourceKind | Wartość i reprezentacja źródłowa; normalizacja dopiero po rozstrzygnięciu rozbieżności specyfikacji |
| fitness.vo2MaxSourceValue | Wartość z aktywności, tylko jeśli rzeczywiście zwrócona |
| fitness.lactateThresholdHeartRateBpm, fitness.lactateThresholdSpeedMetersPerSecond | Próg mleczanowy, jeśli dostępny i jednoznaczny |
| training.impactLoadEquivalentMeters | Wskaźnik obciążenia mechanicznego, jeśli zwrócony |
| stamina.startPotential, stamina.endPotential, stamina.minimumAvailable | Dostępne wartości stamina, z zachowaniem definicji źródła |

To metryki dostawcy, nie wyniki obliczone przez RaceMind. Nie twórz Training Readiness, Training Status ani czasu regeneracji przez podstawienie podobnie nazwanego pola. Szereg dziennych VO2max i inne pomiary zdrowotne należy później modelować niezależnie od aktywności.

### Energia, oddech i samopoczucie

| Proponowane pola | Znaczenie |
| --- | --- |
| energy.caloriesKilocalories, energy.basalCaloriesKilocalories | Energia |
| hydration.estimatedLossMilliliters, hydration.consumedMilliliters | Dostępne szacunki utraty i spożycia płynów |
| respiration.averagePerMinute, respiration.minPerMinute, respiration.maxPerMinute | Częstość oddechów |
| stress.start, stress.end, stress.average, stress.max, stress.change | Wskaźniki stresu dostawcy |
| bodyBattery.change | Zmiana podczas aktywności, nie pełna historia regeneracji |
| feedback.perceivedEffort, feedback.directRpe, feedback.feeling, feedback.complianceScore | Oryginalne oceny samopoczucia i wykonania; skale trzeba zweryfikować |
| intensity.moderateMinutes, intensity.vigorousMinutes | Minuty intensywności z jawną jednostką |

Nie mieszaj ocen pochodzących z Garmin Connect z przyszłymi check-inami RaceMind. Te drugie będą osobnym źródłem danych.

### Splity, plan wykonany i urządzenie

- performance.bestSplitSecondsByDistanceMeters: mała mapa najlepszych fragmentów, tylko dla wartości rzeczywiście zwróconych. Nie oznacza automatycznie rekordu na całym dystansie ani atestowanej trasy.
- device.manufacturer, device.lapCount: podstawowe informacje urządzenia i liczba okrążeń.
- Szerokie dane czujników oraz pełne przypisane kroki treningu zachowuj w źródłach; wyciągaj je do własnego modelu wtedy, gdy pojawi się konkretny sposób użycia.
- splitSummaries nie są gwarantowaną listą kolejnych okrążeń: element może agregować kilka fragmentów tego samego rodzaju. Zachowuj rodzaj fragmentu, indeks, liczbę reprezentowanych części i metryki.
- Oddzielne okrążenia i próbki sekundowe można później dekodować z pobranego pliku, jeśli faktycznie są w nim dostępne. Nie dopisuj nieudokumentowanego endpointu lapów do Personal API.

## 6. Najważniejsze reguły mapowania

Poniższe nazwy źródłowe służą wyłącznie do identyfikacji pól w oficjalnym kontrakcie. Mapowania sprawdź na odpowiedziach konkretnego konta przed uznaniem importera za zweryfikowany.

| Cel RaceMind | Lista Garmin | Szczegóły Garmin |
| --- | --- | --- |
| timerDurationSeconds | duration | summaryDTO.duration |
| elapsedDurationSeconds | elapsedDuration | summaryDTO.elapsedDuration |
| movingDurationSeconds | movingDuration | summaryDTO.movingDuration |
| averageCadenceStepsPerMinute | averageRunningCadenceInStepsPerMinute | summaryDTO.averageRunCadence |
| averageWatts | avgPower | summaryDTO.averagePower |
| aerobicEffect | aerobicTrainingEffect | summaryDTO.trainingEffect |
| averageStrideLengthMeters | avgStrideLength / 100 | summaryDTO.strideLength / 100 |
| averageVerticalOscillationMeters | avgVerticalOscillation / 100 | summaryDTO.verticalOscillation / 100 |
| stepSpeedLossMeters | avgStepSpeedLoss / 100 | summaryDTO.stepSpeedLoss |
| lactateThresholdSpeedMetersPerSecond | getlactateThresholdSpeed — nie mapuj bez potwierdzenia jednostki | summaryDTO.lactateThresholdSpeed |

Niejednoznaczny intensity factor zachowaj z informacją o reprezentacji źródłowej; nie wybieraj automatycznie tej samej skali dla listy i szczegółów. Podobnie zachowaj źródło dla metryk dynamiki o nieokreślonej skali.

Preferencja szczegółów nie oznacza bezwarunkowego nadpisywania. Brak pola w nowej odpowiedzi, jawny null i nieudane pobranie mają różne znaczenie. Nieudany import szczegółów nie może wyzerować poprzednio pobranych pomiarów. Konflikty zachowuj w archiwum i oznaczaj w diagnostyce importu.

## 7. Pochodzenie, wersjonowanie i import

Mapa import powinna zawierać własne metadane:

- firstImportedAtUtc, lastImportedAtUtc: pierwsze pobranie i ostatnią próbę zakończoną poprawnym odczytem.
- sourceUpdatedAtUtc: czas modyfikacji źródła, jeśli zwrócony; nie myl go z lokalnym czasem importu.
- mappingVersion: wersję transformacji do modelu RaceMind.
- detailStatus, workoutsStatus, originalFileStatus: niezależny stan zasobów, np. notFetched, available, unavailable, failed.
- activeRevision: identyfikator spójnego zestawu danych znormalizowanych i powiązanych wierszy dzieci.
- fieldOrigins: pochodzenie pól, przynajmniej tam, gdzie reprezentacje mają różne znaczenie lub istnieje konflikt.
- qualityFlags: małą listę wykrytych problemów, bez pełnych źródeł i bez sekretów.

Metryki obliczane przez RaceMind i przyszłe predykcje przechowuj osobno od metryk Garmin, z własną wersją algorytmu i referencją do wejściowej rewizji aktywności. Nie nadpisuj nimi pomiarów źródłowych.

Przy wymianie splitów i kroków usuń nieaktualne wiersze lub przygotuj nową rewizję. Aktywny zestaw dzieci oraz aktywność zatwierdzaj w transakcji SQL. Przy większych importach dziel pracę na aktywności/rewizje; nie trzymaj jednej długiej transakcji przez cały import. Sprawdź również aktualną CredentialVersion w transakcji zatwierdzającej wynik.

## 8. Archiwum źródeł

Zachowuj pełną otrzymaną treść dla danej aktywności, również pola jeszcze nieznane mapperowi. W DTO transportowych dopuszczaj nieznane pola; nie odrzucaj ich podczas serializacji do archiwum.

Prywatna ścieżka obiektu może mieć postać:

```text
users/{userId}/activities/{activityKey}/{resourceKind}/{contentHash}.{extension}
```

Dozwolone resourceKind: listItem, details, workouts, original. Przykładowe rozszerzenia: json, json.gz i zip. Nie zmieniaj rozszerzenia pobranego ZIP na fit.

Tabela activity_artifacts przechowuje rodzaj zasobu, ścieżkę obiektu, hash SHA-256, rozmiar, typ treści, czas pobrania i referencję do wersji. Manifest jest związany FK z aktywnością. Nie zapisuj nagłówków autoryzacji ani trwałego publicznego URL.

- Zapis identycznej treści nie tworzy kolejnej kopii pliku.
- Zmieniona treść dostaje nowy hash; metadane aktywności wskazują bieżącą wersję. Historia źródeł rozwija się niezależnie od głównego modelu.
- Najpierw zapisz obiekt, następnie zatwierdź manifest w SQL; obsłuż ponowienia i osierocone pliki. PostgreSQL i magazyn plików nie mają wspólnej transakcji.
- Dostęp kontroluje backend na podstawie UserId Identity. Ścieżka pliku ani hash nie są autoryzacją. Jeśli magazyn obsługuje podpisane URL, wydawaj je krótkotrwale po sprawdzeniu uprawnień.
- Oryginalne treści mogą zawierać lokalizację oraz dane osób komentujących. Pozostają prywatne i nie są logowane ani domyślnie zwracane w publicznym DTO.
- Nie usuwaj informacji potrzebnych do przyszłych analiz, ale nie zapisuj stron wszystkich aktywności wielokrotnie przy każdym treningu: archiwizuj pojedynczy element listy i jego szczegóły.

## 9. Zapytania, indeksy i migracje

- Lista: WHERE user_id = bieżący UserId, sortowanie started_at_utc DESC, id DESC i paginacja kluczowa według obu wartości.
- Podstawowy indeks B-tree: (user_id, started_at_utc DESC, id DESC). Dodaj warianty ze sport_type_key, event_type_key lub source_user_id dopiero pod faktyczne zapytania.
- Unikalny indeks (user_id, provider, source_activity_id) zapewnia idempotencję. Obsłuż wyścig dwóch importerów, nie polegaj wyłącznie na odczycie przed INSERT.
- Statystyki i sumy podstawowych kolumn obliczaj w SQL. Nie pobieraj pełnych jsonb i plików do każdej listy lub sumowania dystansu.
- Nie twórz GIN na każdym jsonb. Dodaj indeks tylko pod uzgodnione filtrowanie; zwykła obecność danych w JSON nie uzasadnia indeksowania wszystkich metryk.
- Szerokie grupy jsonb nie zastępują FK, ograniczeń i kolumn identyfikujących właściciela.
- Tabele i zmiany modelu fizycznego odtwarzają migracje EF Core. Używaj jednej konwencji null i braku pola, potwierdzonej testami mapowania Npgsql.
- Dane telemetryczne o wysokiej częstotliwości pozostają w plikach/porcjach; nie dodawaj teraz TimescaleDB ani schematu na każdą próbkę.
- Przy usuwaniu aktywności obsłuż zależne wiersze SQL i oddzielnie pliki. Kaskada FK nie usuwa obiektów magazynu.

Przyszły sen, HRV i dzienna regeneracja otrzymają własne modele z FK do UserId i własną datą, źródłem i strefą. Nie powielaj tych pomiarów w każdym treningu.

## 10. Kolejność wdrożenia modelu

1. Zmapuj własne nazwy, grupy pól, relacje i reguły czasu na EF Core oraz przygotuj migrację PostgreSQL; nie zmieniaj znaczenia źródłowych miar.
2. Przygotuj importer listy i szczegółów oraz zachowywanie JSON źródłowego. Zanim pobierzesz historię, sprawdź kilka rzeczywistych biegów o różnej charakterystyce.
3. Implementuj wszystkie bezpiecznie mapowalne metryki biegowe jako opcjonalne. Niejednoznaczne wartości pozostaw jako źródłowe z pochodzeniem.
4. Dodaj archiwizację ZIP, bez obowiązku natychmiastowego parsowania FIT. Pobieranie i przyszłe dekodowanie to osobne funkcje.
5. Osobno rozwijaj model kroków treningowych, okrążeń, próbek oraz dziennych pomiarów zdrowotnych, korzystając z zachowanych źródeł.

To poszerza wcześniejszy zakres o zachowanie plików i danych źródłowych. Nie oznacza implementacji AI, planowania treningów ani wszystkich analiz od razu.

## 11. Sprawdzenia przed implementacją i testy

- Poprawne jednostki i trzy odrębne czasy; niezerowe przerwy w aktywności testowej.
- Daty UTC bez Z, lokalna data i zmiana czasu letniego; brak automatycznego użycia strefy hosta.
- Nieznane typy aktywności i brak opcjonalnych pomiarów, w tym brak czujnika mocy.
- Idempotentny import i aktualizacja opisu lub przyciętego treningu.
- Lista bez szczegółów nie kasuje wcześniej pobranych metryk.
- Zachowanie nieznanego pola w archiwum i ponowna normalizacja bez wywołania Garmin.
- Przeliczenia centymetrów i metrów oraz odrzucenie niejednoznacznej skali.
- Rozdzielenie podsumowania splitów od rzeczywistych okrążeń.
- Izolacja UserId Identity w SQL i magazynie plików; brak dostępu przez Id zasobu drugiego użytkownika.
- Wymiana lub usunięcie klucza nie pozwala dokończyć zapisu starym poświadczeniem.
- Błąd pobrania pliku nie usuwa poprawnego podsumowania; nie udawaj pełnego importu źródeł.
- Testy powtarzalności, wersji mappera, mapowania jsonb, migracji i współbieżności na prawdziwym PostgreSQL, wraz z liczbą zapisywanych wierszy i obiektów.

## 12. Źródła i granice ustaleń

- [Oficjalny Swagger Garmin Personal API](https://developer.garmin.com/gc-developer-program/personal/swagger-docs/).
- Specyfikacja jest osadzona w JavaScript tej strony. Przeanalizowano jej lokalnie wyodrębniony obiekt OpenAPI; nie zamieszczamy pełnej kopii schematu w tym dokumencie.
- [Oficjalny klient Garmin — implementacja operacji odczytu](https://github.com/garmin/connect-personal-api-python/blob/main/src/garmin_personal_api/client.py).
- [Oficjalny klient Garmin — dokumentacja](https://github.com/garmin/connect-personal-api-python/blob/main/README.md).
- [Garmin FIT — format, narzędzia i SDK](https://developer.garmin.com/fit/overview/).
- [Npgsql — EF Core](https://www.npgsql.org/efcore/).
- [Npgsql — JSON i jsonb](https://www.npgsql.org/efcore/mapping/json.html).
- [Npgsql — daty, UTC i timestamptz](https://www.npgsql.org/doc/types/datetime.html).
- [PostgreSQL — ograniczenia i klucze obce](https://www.postgresql.org/docs/current/ddl-constraints.html).

Specyfikacja mówi, co może wystąpić. Potwierdzenie dostępności, jednostek niejednoznacznych metryk i zachowania brakujących pól wymaga rzeczywistych odpowiedzi danego konta. Projekt modelu nie jest deklaracją, że każda zaproponowana miara będzie dostępna.
