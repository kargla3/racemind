# RaceMind — model aktywności i organizacja Firestore

## 1. Decyzja architektoniczna

Przechowuj pełny znormalizowany model aktywności w Firestore. Szczegółowe odpowiedzi JSON, workouty i oryginalny ZIP pobieraj bezpośrednio z Garmina na żądanie; nie archiwizuj ich trwale.

To zatwierdzony model docelowy pierwszej wersji importu, oparty na oficjalnej specyfikacji Personal API. Model poświadczeń opisany w credentials.md pozostaje niezależny.

Nazwy pól RaceMind w tym dokumencie są własnym kontraktem. Nie są kopiami nazw i struktur Garmin. Model domenowy nazwij Activity, ponieważ zapis dostawcy obejmuje zarówno zawody, jak i zwykłe treningi. Importujemy wszystkie aktywności; zachowujemy typ i podtyp dla późniejszej rozbudowy.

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
| Podsumowanie znormalizowane | Pola potrzebne do list, filtrowania, statystyk i analiz | Dokument Activity w Firestore |
| Dane powtarzalne | Podsumowania splitów, powiązane jednostki strukturalne, manifesty artefaktów | Podkolekcje aktywności |
| Pełne źródła | Odpowiedź listy dla jednej aktywności, szczegóły JSON, workouts JSON, oryginalny ZIP | Garmin Personal API, pobierane na żądanie |

Firestore ogranicza wielkość dokumentu do 1 MiB. Nie umieszczaj w Activity pełnego JSON, FIT, rosnących tablic GPS lub tysięcy próbek. Duże, nieodpytywane mapy i ciągi nie powinny generować indeksów.

## 4. Ścieżki Firestore

| Ścieżka | Zawartość |
| --- | --- |
| users/{uid}/integrations/garmin | Istniejące poświadczenia, bez zmian modelu |
| users/{uid}/activities/{activityKey} | Podsumowanie jednej aktywności |
| users/{uid}/activities/{activityKey}/splitSummaries/{splitKey} | Osobne podsumowania fragmentów otrzymane od dostawcy |
| users/{uid}/activities/{activityKey}/workouts/{workoutKey} | Powiązane treningi strukturalne, jeśli pobrane |
| — | Artefakty źródłowe nie są przechowywane trwale |

UID pochodzi wyłącznie ze zweryfikowanego tokenu Firebase. Nie trzeba powielać go jako pola każdego dokumentu. Repozytorium zawsze działa w zakresie właściciela.

Propozycja activityKey: pełny SHA-256 tekstu "garmin:" + sourceActivityId, zapisany szesnastkowo małymi literami. Jest deterministyczny, rozprasza identyfikatory i pozwala importować bez duplikatów. Oryginalny identyfikator zachowuj jako string, bez konwersji do double.

Nie używaj credentialVersion jako części tożsamości aktywności: wymiana klucza nie tworzy nowego treningu. Jeśli użytkownik podłączy inne konto Garmin, zachowaj źródłowego właściciela przy aktywnościach i jawnie rozstrzygnij, czy mieszać historię kont. Nie nadpisuj automatycznie wcześniejszej historii ani jej pochodzenia.

## 5. Dokument Activity — typy i zasady

- Identyfikatory dostawcy: string; zapobiega to utracie precyzji po stronie JavaScript.
- Miary: nullable double; zliczenia: nullable long; flagi: nullable bool.
- Chwile w UTC: timestamp w Firestore, niezależne od lokalnego czasu hosta.
- Teksty lokalnych dat i stref: string, zachowane bez udawania UTC.
- Struktury tematyczne poniżej: mapy w jednym dokumencie, nie oddzielne kolekcje.
- Wymagane są provider, sourceActivityId, schemaVersion i metadane importu. Brak lub błąd kluczowej daty blokuje publikację na zwykłej liście dat, ale nie musi powodować utraty danych z importu: zapisz błąd importu.
- Pozostałe wartości są opcjonalne. Nie zapisuj zera jako zamiennika brakującego pomiaru.
- Nie wprowadzaj twardego enum dla słowników Garmin; zachowuj nieznane klucze i identyfikatory.

### Identyfikacja i klasyfikacja

| Proponowane pole | Znaczenie |
| --- | --- |
| schemaVersion | Wersja własnej struktury Firestore |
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
| location.name, location.start, location.end | Nazwa miejsca i opcjonalne GeoPoint początku i końca |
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
- Szerokie dane czujników oraz pełne przypisane kroki treningu pobieraj z Garmina na żądanie; wyciągaj je do własnego modelu wtedy, gdy pojawi się konkretny sposób użycia.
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

Preferencja szczegółów nie oznacza bezwarunkowego nadpisywania. Brak pola w nowej odpowiedzi, jawny null i nieudane pobranie mają różne znaczenie. Nieudany import szczegółów nie może wyzerować poprzednio pobranych pomiarów. Konflikty oznaczaj w diagnostyce importu.

## 7. Pochodzenie, wersjonowanie i import

Mapa import powinna zawierać własne metadane:

- firstImportedAtUtc, lastImportedAtUtc: pierwsze pobranie i ostatnią próbę zakończoną poprawnym odczytem.
- sourceUpdatedAtUtc: czas modyfikacji źródła, jeśli zwrócony; nie myl go z lokalnym czasem importu.
- mappingVersion: wersję transformacji do modelu RaceMind.
- detailStatus, workoutsStatus, originalFileStatus: niezależny stan zasobów, np. notFetched, available, unavailable, failed.
- activeRevision: identyfikator spójnego zestawu danych znormalizowanych i powiązanych podkolekcji.
- fieldOrigins: pochodzenie pól, przynajmniej tam, gdzie reprezentacje mają różne znaczenie lub istnieje konflikt.
- qualityFlags: małą listę wykrytych problemów, bez pełnych źródeł i bez sekretów.

Metryki obliczane przez RaceMind i przyszłe predykcje przechowuj osobno od metryk Garmin, z własną wersją algorytmu i referencją do wejściowej rewizji aktywności. Nie nadpisuj nimi pomiarów źródłowych.

Przy wymianie zestawu splitów lub kroków unikaj pozostawienia starych elementów. Dla większych zapisów użyj generacji danych i przełącz activeRevision po udanym zapisie; nie zakładaj jednej nieograniczonej transakcji.

## 8. Archiwum źródeł

Pełną treść szczegółów, workoutów i ZIP pobieraj z Garmina na żądanie. W DTO transportowych dopuszczaj nieznane pola; nie odrzucaj ich podczas bieżącego odczytu.

Nie twórz trwałej ścieżki obiektu. Dane źródłowe pozostają w Garminie.

- Dostęp do szczegółów i plików kontroluje backend; każde pobranie wymaga właściciela i ważnych poświadczeń Garmin.
- Oryginalne treści mogą zawierać lokalizację oraz dane osób komentujących. Pozostają prywatne i nie są logowane ani domyślnie zwracane w publicznym DTO.
- Nie pobieraj szczegółów i ZIP-ów podczas listowania, jeśli nie są potrzebne do normalizacji lub odpowiedzi użytkownika.

## 9. Zapytania i indeksy

- Lista: zakres UID, sortowanie time.startedAtUtc malejąco i stabilny tie-breaker po identyfikatorze dokumentu.
- Filtry: zakres czasu, sport.typeKey, event.typeKey oraz sourceUserId, jeśli użytkownik podłączał różne konta Garmin.
- Indeksy złożone twórz pod faktyczne kombinacje filtrów i sortowania, nie dla każdej metryki na zapas.
- Mapy metryk, manifesty, opisy i informacje techniczne nieużywane w filtrach wyłącz z indeksowania tam, gdzie nie wymagają zapytań.
- Długie serie czasowe nie trafiają jako jeden dokument na próbkę; przyszły parser może zapisywać skompresowane porcje w magazynie obiektowym z indeksem przedziałów.
- Usunięcie dokumentu aktywności nie usuwa automatycznie jego podkolekcji i plików. Obsługę usuwania zaprojektuj jako jawne czyszczenie całego zestawu.

Przyszłe dane snu, HRV i dziennej regeneracji będą miały własne dokumenty według daty i źródła. Łączenie z treningami powinno uwzględniać lokalną strefę i pochodzenie, bez kopiowania tych samych pomiarów do każdej aktywności.

## 10. Kolejność wdrożenia modelu

1. Zatwierdź własne nazwy, grupy pól i reguły czasu.
2. Przygotuj importer listy i szczegółów oraz normalizację do modelu Activity. Zanim pobierzesz historię, sprawdź kilka rzeczywistych aktywności o różnej charakterystyce.
3. Implementuj wszystkie bezpiecznie mapowalne metryki biegowe jako opcjonalne. Niejednoznaczne wartości pozostaw jako źródłowe z pochodzeniem.
4. Dodaj pobieranie ZIP na żądanie, bez trwałej archiwizacji i bez obowiązku natychmiastowego parsowania FIT.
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
- Izolacja UID w Firestore i magazynie obiektowym.
- Wymiana lub usunięcie klucza nie pozwala dokończyć zapisu starym poświadczeniem.
- Błąd pobrania pliku nie usuwa poprawnego podsumowania; nie udawaj pełnego importu źródeł.
- Testy powtarzalności i wersjonowania mappera oraz liczby zapisywanych dokumentów i obiektów.

## 12. Źródła i granice ustaleń

- [Oficjalny Swagger Garmin Personal API](https://developer.garmin.com/gc-developer-program/personal/swagger-docs/).
- Specyfikacja jest osadzona w JavaScript tej strony. Przeanalizowano jej lokalnie wyodrębniony obiekt OpenAPI; nie zamieszczamy pełnej kopii schematu w tym dokumencie.
- [Oficjalny klient Garmin — implementacja operacji odczytu](https://github.com/garmin/connect-personal-api-python/blob/main/src/garmin_personal_api/client.py).
- [Oficjalny klient Garmin — dokumentacja](https://github.com/garmin/connect-personal-api-python/blob/main/README.md).
- [Garmin FIT — format, narzędzia i SDK](https://developer.garmin.com/fit/overview/).
- [Firestore — limity dokumentów](https://firebase.google.com/docs/firestore/quotas).
- [Firestore — projektowanie indeksów i dokumentów](https://firebase.google.com/docs/firestore/best-practices).

Specyfikacja mówi, co może wystąpić. Potwierdzenie dostępności, jednostek niejednoznacznych metryk i zachowania brakujących pól wymaga rzeczywistych odpowiedzi danego konta. Projekt modelu nie jest deklaracją, że każda zaproponowana miara będzie dostępna.
