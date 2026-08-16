using System.Globalization;
using System.Text.RegularExpressions;
using CurrencyCalculator.Models;
using CurrencyCalculator.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CurrencyCalculator.Pages;

public class IndexModel : PageModel
{
    private readonly EcbExchangeRateService _exchangeRateService;

    public IndexModel(EcbExchangeRateService exchangeRateService) => _exchangeRateService = exchangeRateService;

    [BindProperty(SupportsGet = true)] public DateOnly? Date { get; set; }
    [BindProperty(SupportsGet = true)] public string From { get; set; } = "EUR";
    [BindProperty(SupportsGet = true)] public string Amount { get; set; } = "1";

    public IReadOnlyList<ExchangeRateDay> Days { get; private set; } = [];
    public ExchangeRateDay? SelectedDay { get; private set; }
    public decimal? ConvertedAmount { get; private set; }
    public decimal? AmountValue { get; private set; }
    public string? AmountError { get; private set; }
    public string? ErrorMessage { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        try
        {
            Days = await _exchangeRateService.GetRatesAsync(cancellationToken);
            SelectedDay = Days.FirstOrDefault(day => day.Date == (Date ?? Days[0].Date)) ?? Days[0];
            Date = SelectedDay.Date;

            From = From.ToUpperInvariant();
            if (!TryParseAmount(Amount, out var amount))
            {
                AmountError = "Podaj kwotę większą od zera, z maksymalnie dwoma miejscami po przecinku.";
                return;
            }

            AmountValue = amount;
            if (SelectedDay.Rates.TryGetValue(From, out var fromRate) && SelectedDay.Rates.TryGetValue("PLN", out var plnRate))
                ConvertedAmount = amount / fromRate * plnRate;
        }
        catch (ExchangeRateUnavailableException exception)
        {
            ErrorMessage = exception.Message;
        }
    }

    public static string DisplayDate(DateOnly date) => date.ToString("d MMMM yyyy", new CultureInfo("pl-PL"));

    private static bool TryParseAmount(string? input, out decimal amount)
    {
        amount = 0m;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var normalized = input.Trim().Replace(',', '.');
        if (!Regex.IsMatch(normalized, @"^\d+(\.\d{1,2})?$"))
            return false;

        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount) && amount > 0;
    }
}
