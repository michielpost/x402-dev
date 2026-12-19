using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using x402.Coinbase;
using x402.Coinbase.Models;
using x402.Facilitator;
using x402dev.Services.Models;

namespace x402dev.Services
{
    public class ContentService(IMemoryCache memoryCache,
        IHttpClientFactory httpClientFactory,
        IOptions<CoinbaseOptions> coinbaseOptions,
        ILogger<ContentService> logger,
        ILoggerFactory loggerFactory)
    {
        private static readonly TimeSpan MinRefreshInterval = TimeSpan.FromSeconds(30);

        private readonly string facilitatorsCacheKey = "facilitators";
        private readonly string facilitatorsETagCacheKey = "facilitators-etag";
        private readonly string githubBase = "https://raw.githubusercontent.com/michielpost/x402-dev/refs/heads/master/";
        private readonly SemaphoreSlim _testLock = new(1, 1);
        private readonly SemaphoreSlim _refreshLock = new(1, 1);
        private readonly object _facilitatorsWriteLock = new();
        private DateTimeOffset lastRefresh = DateTimeOffset.MinValue;

        public async Task Initialize()
        {
            var facilitatorJson = await GetContentAsync("facilitators.json");
            var facilitators = System.Text.Json.JsonSerializer.Deserialize<List<FacilitatorData>>(facilitatorJson);

            memoryCache.Set(facilitatorsCacheKey, facilitators);

            Task.Run(() => UpdateFromGithub());
        }

        private async Task<string> GetContentAsync(string fileName)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "Content", fileName);
            string text = await File.ReadAllTextAsync(path);

            return text;
        }

        public async Task UpdateFromGithub()
        {
            await Task.Delay(TimeSpan.FromMinutes(1)); //delay to allow startup to complete

            await RefreshFromGithub();
        }

        /// <summary>
        /// Fetches the facilitator list from GitHub and replaces the cached copy when the content changed.
        /// </summary>
        /// <param name="bypassCdnCache">
        /// Adds a cache busting query parameter so a manual refresh does not get the cached copy
        /// served by the raw.githubusercontent.com CDN (which caches for 5 minutes).
        /// </param>
        /// <returns>Whether the cached content was updated.</returns>
        public async Task<ContentRefreshOutcome> RefreshFromGithub(bool bypassCdnCache = false)
        {
            if (!await _refreshLock.WaitAsync(0))
            {
                logger.LogInformation("A facilitator content refresh is already running. Skipping concurrent execution.");
                return ContentRefreshOutcome.Skipped;
            }

            try
            {
                if (DateTimeOffset.UtcNow - lastRefresh < MinRefreshInterval)
                {
                    logger.LogInformation("Facilitator content was refreshed recently. Skipping.");
                    return ContentRefreshOutcome.Skipped;
                }

                lastRefresh = DateTimeOffset.UtcNow;

                var url = githubBase + "facilitators.json";
                if (bypassCdnCache)
                {
                    url += $"?t={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
                }

                //make HttpClient request to get the latest content from GitHub
                var httpClient = httpClientFactory.CreateClient();

                var request = new HttpRequestMessage(HttpMethod.Get, url);
                var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                response.EnsureSuccessStatusCode();

                // Get the content as string
                string facilitatorJson = await response.Content.ReadAsStringAsync();

                // Try to get the last modified date
                var etag = response.Headers.ETag?.Tag;

                var cachedETag = GetFromCache<string?>(facilitatorsETagCacheKey);

                if (cachedETag == null || (etag != cachedETag))
                {
                    logger.LogInformation("Facilitators content updated from GitHub.");

                    memoryCache.Set(facilitatorsETagCacheKey, etag);
                    var facilitators = System.Text.Json.JsonSerializer.Deserialize<List<FacilitatorData>>(facilitatorJson);
                    lock (_facilitatorsWriteLock)
                    {
                        memoryCache.Set(facilitatorsCacheKey, facilitators);
                    }

                    // Run the (slow) facilitator checks in the background so callers are not blocked.
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await TestFacilitators();
                        }
                        catch (Exception ex)
                        {
                            logger.LogError(ex, "Error testing facilitators after content update");
                        }
                    });

                    return ContentRefreshOutcome.Updated;
                }

                return ContentRefreshOutcome.NotChanged;
            }
            catch (Exception ex)
            {
                //log error
                logger.LogError(ex, "Error updating content from GitHub");
                return ContentRefreshOutcome.Failed;
            }
            finally
            {
                _refreshLock.Release();
            }
        }

        public async Task<List<FacilitatorData>> GetFacilitators()
        {
            var cached = GetFromCache<List<FacilitatorData>>(facilitatorsCacheKey);
            if (cached is not null)
            {
                return cached;
            }

            await Initialize();
            return GetFromCache<List<FacilitatorData>>(facilitatorsCacheKey) ?? new();
        }

        private T? GetFromCache<T>(string key)
        {
            return memoryCache.Get<T>(key);
        }

        public async Task TestFacilitators()
        {
            if (!await _testLock.WaitAsync(0)) // immediately check if another run is active
            {
                logger.LogInformation("TestFacilitators is already running. Skipping concurrent execution.");
                return;
            }

            try
            {

                var cachedFacilitators = await GetFacilitators();
                var facilitators = cachedFacilitators.Select(f => f with { }).ToList();

                // Every facilitator is checked, including the ones that require an API key:
                // keyless calls often still succeed, and a failure is reported as "needs API key" in the UI.
                var toCheck = facilitators
                    .Where(x => !x.NextCheck.HasValue
                    || x.NextCheck.Value <= DateTime.UtcNow).ToList();

                foreach (var facilitator in toCheck)
                {
                    try
                    {
                        facilitator.HasError = false;
                        facilitator.Checked = DateTimeOffset.UtcNow;
                        facilitator.NextCheck = DateTimeOffset.UtcNow.AddMinutes(new Random().Next(10, 21));

                        var httpClient = httpClientFactory.CreateClient();
                        httpClient.Timeout = TimeSpan.FromSeconds(5);
                        httpClient.BaseAddress = new Uri(facilitator.Url);

                        var facilitatorClient = new HttpFacilitatorClient(httpClient, loggerFactory.CreateLogger<HttpFacilitatorClient>());

                        if (facilitator.Name == "Coinbase")
                        {
                            //Use Coinbase Facilitator client with API keys
                            if (string.IsNullOrWhiteSpace(coinbaseOptions.Value.ApiKeyId) || string.IsNullOrWhiteSpace(coinbaseOptions.Value.ApiKeySecret))
                            {
                                logger.LogWarning("Coinbase needs an API key: set CoinbaseOptions:ApiKeyId and CoinbaseOptions:ApiKeySecret (CoinbaseOptions__ApiKeyId / CoinbaseOptions__ApiKeySecret) to test it with credentials.");
                            }

                            facilitatorClient = new CoinbaseFacilitatorClient(httpClient, coinbaseOptions, loggerFactory);
                        }

                        var supportedResponse = await facilitatorClient.SupportedAsync();

                        facilitator.Kinds = supportedResponse.Kinds;
                        facilitator.ErrorCount = 0;

                        //Check if the facilitator supports the discovery layer (Bazaar)
                        try
                        {
                            var discoveryResponse = await facilitatorClient.DiscoveryAsync(limit: 1);
                            facilitator.SupportsDiscovery = discoveryResponse != null;
                        }
                        catch
                        {
                            facilitator.SupportsDiscovery = false;
                        }
                    }
                    catch (Exception ex)
                    {
                        facilitator.HasError = true;
                        facilitator.ErrorCount++;

                        int maxWaitMinutes = int.Min(30, 1 * facilitator.ErrorCount);
                        facilitator.NextCheck = DateTimeOffset.UtcNow.AddMinutes(maxWaitMinutes);

                        facilitator.ErrorMessage = $"Error accessing facilitator {facilitator.Name} url {facilitator.Url}";

                        logger.LogError(ex, $"Error accessing facilitator {facilitator.Name} url {facilitator.Url}");
                    }
                }

                // A content refresh may have replaced the cached list while the checks ran: keep it.
                lock (_facilitatorsWriteLock)
                {
                    var current = GetFromCache<List<FacilitatorData>>(facilitatorsCacheKey);
                    memoryCache.Set(facilitatorsCacheKey, FacilitatorCheckResults.Apply(current, cachedFacilitators, facilitators));
                }

            }
            finally
            {
                _testLock.Release();
            }

        }
    }
}
