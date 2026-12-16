# Migracja z poprzedniego magazynu

RaceMind nie kopiuje tokenów Firebase ani hashy haseł do ASP.NET Core Identity. Konta należy odtworzyć przez rejestrację lub uzgodniony reset hasła.

Zmiany schematu PostgreSQL wykonuj kontrolowanym krokiem wdrożenia:

```powershell
dotnet tool restore
dotnet ef database update --project src/RaceMind.Infrastructure --startup-project src/RaceMind.Api
```

Nie używaj `EnsureCreated`, nie usuwaj woluminu PostgreSQL i nie uruchamiaj migracji równolegle z wieloma instancjami API.

Jeśli istnieją zaszyfrowane poświadczenia powiązane ze starym identyfikatorem, odszyfruj je starym kontekstem i ponownie zaszyfruj dla nowego `UserId`. Nie zmieniaj identyfikatora w rekordzie bez ponownego szyfrowania.
