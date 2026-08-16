namespace CurrencyCalculator.Models;

public sealed record ExchangeRateDay(DateOnly Date, IReadOnlyDictionary<string, decimal> Rates);
