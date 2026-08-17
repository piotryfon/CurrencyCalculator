# Kalkulator walut ECB

Aplikacja Razor Pages dla .NET 8, pobierająca referencyjne kursy Europejskiego Banku Centralnego z ostatnich 90 dni roboczych i przeliczająca je na PLN.

## Uruchomienie

1. Zainstaluj [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0).
2. W katalogu projektu uruchom `dotnet run`.
3. Otwórz adres wyświetlony w konsoli.

Źródło danych: `https://www.ecb.europa.eu/stats/eurofxref/eurofxref-hist-90d.xml`. Kursy są cache'owane w pamięci oraz w pliku `App_Data/ecb-exchange-rates.json` przez 6 godzin; ECB publikuje je dla dni roboczych. Jeżeli ECB będzie chwilowo niedostępny, aplikacja użyje ostatniego zapisanego zestawu danych.

## Eksport Excel

Przycisk **Pobierz Excel (90 dni)** tworzy plik `.xlsx` zawierający arkusze z kursami względem EUR oraz z kursami przeliczonymi na PLN. Do wygenerowania pliku aplikacja używa pakietu [ClosedXML](https://github.com/ClosedXML/ClosedXML), dostępnego na licencji MIT.
