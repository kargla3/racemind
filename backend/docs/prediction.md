# Predykcja czasu biegu

## Zasady

RaceMind udostępnia dwa odczytowe endpointy predykcji. Model nie używa AI i nie koryguje czasu na podstawie HR, przewyższeń, snu ani zmęczenia. Nie ma ręcznych benchmarków ani preferencji predykcji.

Podstawą jest wzór Riegla:

~~~text
predictedSeconds = sourceSeconds * (targetDistanceMeters / sourceDistanceMeters)^1.06
~~~

Używany jest czas elapsed, obejmujący przerwy. Moving time ani timer nie zastępują go automatycznie. Obliczenia wykonuje się na niezaokrąglonych wartościach.

Domyślne cele to 5000, 10000, 21097.5 i 42195 metrów. Można podać maksymalnie osiem unikalnych celów od 1000 do 42195 metrów.

## Pojedyncza aktywność

GET /api/predictions/activities/{activityId} pobiera wyłącznie wskazaną aktywność należącą do zalogowanego użytkownika. Nie pobiera historii i nie uruchamia algorytmu overview.

Aktywność musi być biegowa oraz zawierać poprawny dystans co najmniej 1000 m i dodatni elapsed. Błąd danych zwracany jest jako 422, brak aktywności jako 404. Odpowiedź ma interpretation = effortEquivalent: wynik jest ekwiwalentem wysiłku tego treningu, a nie potwierdzonym wynikiem zawodów.

## Overview

GET /api/predictions/overview?windowDays=90:

1. Ustala asOfUtc jako koniec najnowszej zakończonej aktywności biegowej. Aktywność nie musi być najmocniejsza.
2. Obejmuje aktywności zakończone w (asOfUtc - windowDays, asOfUtc].
3. Odrzuca aktywności niebiegowe, przyszłe, trwające, z niepoprawnym dystansem lub elapsed.
4. Usuwa duplikaty oraz nie liczy równocześnie rodzica multisportowego i jego części biegowej.
5. Dla każdego celu liczy wynik Riegla dla wszystkich kandydatów.
6. Zachowuje kandydatów nie wolniejszych niż 105% najlepszego wyniku i wybiera maksymalnie trzy, sortując po czasie, dacie zakończenia i identyfikatorze.
7. Oblicza średnią ważoną:

~~~text
ageDays = days(asOfUtc - endedAtUtc)
recencyWeight = 2^(-ageDays / 45)
distanceWeight = exp(-abs(log(targetDistance / sourceDistance)))
weight = recencyWeight * distanceWeight
result = sum(predictedSeconds * weight) / sum(weight)
~~~

Wagi zwracane w sources są znormalizowane do sumy 1. Przy jednym źródle odpowiedź zawiera ostrzeżenie singleSource. Brak kandydatów daje HTTP 200, status insufficientData i puste predykcje.

Opcjonalne asOfActivityId pozwala odtworzyć overview po wskazanym treningu. Wyznacza moment oceny, ale nie wymaga żadnego oznaczenia aktywności.

## Odpowiedź i ograniczenia

Odpowiedź zawiera status, interpretation, modelVersion, configurationVersion, asOfUtc, calculatedAtUtc, windowDays, windowFromUtc, liczbę analizowanych i zakwalifikowanych biegów oraz rejectionSummary.

Każdy wynik zawiera czas i tempo oraz sources z identyfikatorem aktywności, jej prognozą i znormalizowaną wagą. Dystanse niestandardowe otrzymują distanceExtrapolation, a maraton marathonEnduranceNotValidated.

Model jest jawną heurystyką pierwszej wersji. Nie podaje procentowej pewności ani przedziału ufności i nie oznacza spokojnego treningu jako maksymalnego wyniku zawodów.

## Historia predykcji

`GET /api/predictions/history?historyDays=180&windowDays=90` zwraca chronologiczne punkty historii dla dystansów 5 km, 10 km, półmaratonu i maratonu. Dla każdego tygodnia wybierany jest najnowszy zakończony bieg, a predykcja jest liczona na moment zakończenia tego biegu, bez używania późniejszych aktywności. `historyDays` określa zakres punktów, a `windowDays` niezależne okno treningowe używane do każdej oceny.

Historia jest obliczana jednym zbiorczym odczytem aktywności i nie zapisuje snapshotów w nowej tabeli. Tygodnie bez zakończonego biegu nie tworzą sztucznych punktów. Punkt z niewystarczającą historią ma status `insufficientData` i wartości czasu oraz tempa ustawione na `null`.

## Architektura

Kontroler pozostaje cienki. Application zawiera strategię Riegla, kwalifikację, wybór i agregację. Infrastructure odczytuje aktywności w zakresie zalogowanego użytkownika przez EF Core. Endpointy nie synchronizują Garmina, nie zmieniają aktywności i nie wymagają tabel preferencji predykcji.

