# Model poświadczeń Garmin

Poświadczenia Garmin są przechowywane w PostgreSQL w tabeli `garmin_credentials`. Każdy użytkownik ma najwyżej jeden rekord, a `UserId` jest jednocześnie kluczem głównym i kluczem obcym do `AspNetUsers.Id`.

| Kolumna | Typ | Znaczenie |
| --- | --- | --- |
| `UserId` | `uuid` | Właściciel z uwierzytelnionych claims; klient nie może go wybrać |
| `EncryptedApiKey` | `text` | Klucz Garmin chroniony przez `ISecretProtector` |
| `CredentialVersion` | `varchar(36)` | Nowa wersja przy dodaniu lub wymianie |
| `UpdatedAt` | `timestamptz` | Czas zapisu w UTC |

Klucz jest szyfrowany odwracalnie z ochroną poufności i integralności oraz powiązaniem z `UserId`. Materiał szyfrujący i trwały key ring Data Protection są przechowywane poza repozytorium i bazą. Klucz, szyfrogram i token Garmin nie są zwracane w API ani logowane.

Zapis, odczyt i usunięcie są ograniczone do właściciela wynikającego z bieżącego tokenu Identity. Wymiana tworzy nową wersję i unieważnia cache tokenu Garmin dla poprzedniej wersji. Usunięcie lokalnego rekordu nie unieważnia klucza po stronie Garmin Connect.
