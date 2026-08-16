using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using CurrencyCalculator.Models;
using Microsoft.Extensions.Caching.Memory;

namespace CurrencyCalculator.Services;

public sealed class EcbExchangeRateService
{
    private const string CacheKey = "ecb-exchange-rates-90d";
    private const string FeedPath = "stats/eurofxref/eurofxref-hist-90d.xml";
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly ILogger<EcbExchangeRateService> _logger;
    private readonly string _diskCachePath;
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromHours(6);

    public EcbExchangeRateService(
        HttpClient httpClient,
        IMemoryCache cache,
        ILogger<EcbExchangeRateService> logger,
        IWebHostEnvironment environment)
    {
        _httpClient = httpClient;
        _cache = cache;
        _logger = logger;
        _diskCachePath = Path.Combine(environment.ContentRootPath, "App_Data", "ecb-exchange-rates.json");
    }

    public async Task<IReadOnlyList<ExchangeRateDay>> GetRatesAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(CacheKey, out IReadOnlyList<ExchangeRateDay>? cached) && cached is not null)
            return cached;

        var diskCache = await LoadDiskCacheAsync(cancellationToken);
        if (diskCache is not null && DateTimeOffset.UtcNow - diskCache.FetchedAt < CacheLifetime)
        {
            _cache.Set(CacheKey, diskCache.Days, CacheLifetime);
            return diskCache.Days;
        }

        try
        {
            using var response = await _httpClient.GetAsync(FeedPath, cancellationToken);
            response.EnsureSuccessStatusCode();
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var document = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);

            var days = document.Descendants()
                .Where(element => element.Name.LocalName == "Cube" && element.Attribute("time") is not null)
                .Select(dayElement =>
                {
                    var date = DateOnly.Parse(dayElement.Attribute("time")!.Value, CultureInfo.InvariantCulture);
                    var rates = dayElement.Elements()
                        .Where(element => element.Attribute("currency") is not null && element.Attribute("rate") is not null)
                        .ToDictionary(
                            element => element.Attribute("currency")!.Value,
                            element => decimal.Parse(element.Attribute("rate")!.Value, CultureInfo.InvariantCulture));

                    rates["EUR"] = 1m;
                    return new ExchangeRateDay(date, rates);
                })
                .OrderByDescending(day => day.Date)
                .ToList();

            if (days.Count == 0)
                throw new InvalidOperationException("Plik ECB nie zawiera kursów walut.");

            _cache.Set(CacheKey, days, CacheLifetime);
            await SaveDiskCacheAsync(days, cancellationToken);
            return days;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or InvalidOperationException or FormatException)
        {
            _logger.LogError(exception, "Nie udało się pobrać kursów ECB.");

            if (diskCache is not null)
            {
                _logger.LogWarning("Użyto nieaktualnego lokalnego cache kursów ECB z {FetchedAt}.", diskCache.FetchedAt);
                _cache.Set(CacheKey, diskCache.Days, TimeSpan.FromMinutes(10));
                return diskCache.Days;
            }

            throw new ExchangeRateUnavailableException("Nie udało się pobrać aktualnych kursów z Europejskiego Banku Centralnego.", exception);
        }
    }

    private async Task<DiskCache?> LoadDiskCacheAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(_diskCachePath))
                return null;

            await using var stream = File.OpenRead(_diskCachePath);
            return await JsonSerializer.DeserializeAsync<DiskCache>(stream, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or JsonException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Nie udało się odczytać lokalnego cache kursów ECB.");
            return null;
        }
    }

    private async Task SaveDiskCacheAsync(IReadOnlyList<ExchangeRateDay> days, CancellationToken cancellationToken)
    {
        try
        {
            var directory = Path.GetDirectoryName(_diskCachePath)!;
            Directory.CreateDirectory(directory);
            var temporaryPath = _diskCachePath + ".tmp";

            await using (var stream = File.Create(temporaryPath))
            {
                await JsonSerializer.SerializeAsync(stream, new DiskCache(DateTimeOffset.UtcNow, days), cancellationToken: cancellationToken);
            }

            File.Move(temporaryPath, _diskCachePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Nie udało się zapisać lokalnego cache kursów ECB.");
        }
    }

    private sealed record DiskCache(DateTimeOffset FetchedAt, IReadOnlyList<ExchangeRateDay> Days);
}

public sealed class ExchangeRateUnavailableException : Exception
{
    public ExchangeRateUnavailableException(string message, Exception innerException) : base(message, innerException) { }
}
