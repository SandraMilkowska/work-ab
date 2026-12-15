# REZ-101: Lista zmian w plikach

Ścieżki są podane względem katalogu głównego klonu warsztatowego.

## Dodaj `repos/rezerwo-app/api/src/Rezerwo.Api/Rooms/FinanceWeekWindow.cs`

Statyczna metoda `ForOffice(DateTimeOffset now, TimeZoneInfo zone)` zwraca `(DateTime StartUtc, DateTime EndUtc)`:

1. `day = FinanceWeek.LocalDay(now, zone)`; metoda zwraca `DateOnly`, a nie chwilę w UTC.
2. `(start, endExclusive) = FinanceWeek.Bounds(day, zone)`; obie wartości są w czasie lokalnym biura (`DateTimeKind.Unspecified`).
3. Jeśli `start` jest późniejszy niż `TimeZoneInfo.ConvertTime(now, zone).DateTime` (poniedziałek przed 06:00), użyj `FinanceWeek.Bounds(day.AddDays(-1), zone)`.
4. Przelicz każdą granicę na UTC osobno przez `TimeZoneInfo.ConvertTimeToUtc(..., zone)`. Nie dodawaj 7 dni do początku w UTC.

## Zmień `repos/rezerwo-app/api/src/Rezerwo.Api/Rooms/RoomsController.cs`

Wstrzyknij `TimeProvider` do `RoomsController`. Pobierz strefę czasową biura przez projekcję `RoomRow` (`JOIN offices`, kolumna `time_zone`). Dla każdego biura wyznacz granice przez `FinanceWeekWindow.ForOffice(now, zone)` i porównaj je, już w UTC, ze `starts_at_utc`: `starts_at_utc >= start AND starts_at_utc < end`, tylko rezerwacje `confirmed`. Zaktualizuj istniejący typ odpowiedzi `Room` zwracany przez `List`. Sale bez pasujących rezerwacji dostają 0.

## Zmień `repos/rezerwo-app/api/src/Rezerwo.Api/Rooms/RoomModels.cs`

Dodaj `weekly_booking_count` do `Room`. Nie zmieniaj typów używanych przez pozostałe trasy.

## Dodaj `repos/rezerwo-app/api/tests/Rezerwo.Api.Tests/FinanceWeekWindowTests.cs`

Sprawdź obie granice w UTC dla Warszawy i Lizbony: poniedziałek 05:59 i 06:00 czasu lokalnego, tę samą chwilę dającą różne tygodnie w obu biurach oraz tydzień ze zmianą czasu (Warszawa: `[2026-03-23T05:00Z, 2026-03-30T04:00Z)`).

## Dodaj `repos/rezerwo-app/api/tests/Rezerwo.Api.Tests/WeeklyRoomCountTests.cs`

Użyj stałego zegara dla Warszawy i Lizbony. Sprawdź obie granice tygodnia, anulowane rezerwacje, liczniki zerowe i oba filtry sal.

## Zmień `repos/rezerwo-e2e/tests/api-rooms.spec.ts`

Dodaj `weekly_booking_count` do oczekiwanego zestawu pól sali.
