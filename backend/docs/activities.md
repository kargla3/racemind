# Model aktywności

Aktywności są przechowywane w PostgreSQL w tabeli `activities`. Każdy rekord należy do `UserId` z `AspNetUsers.Id`; klient nie przekazuje właściciela.

Tabela zawiera indeksy po `(UserId, StartedAtUtc, ActivityKey)` oraz unikalność `(UserId, ActivityKey)`. `PayloadJson` jest kolumną `jsonb` i zachowuje pełny znormalizowany model aktywności, w tym nieobowiązkowe pomiary, trzy czasy aktywności, jednostki i metadane importu.

Import jest idempotentny względem `(UserId, ActivityKey)`. Listy używają stabilnego sortowania po `StartedAtUtc` i `ActivityKey` oraz kursora. Zapytania i statystyki są filtrowane po `UserId` w bazie danych.

Brak pomiaru pozostaje wartością `null`; nie jest zamieniany na zero. Dane źródłowe Garmin i oryginalne pliki, jeśli będą archiwizowane, muszą korzystać z prywatnego, trwałego magazynu plików niezależnego od bazy danych.
