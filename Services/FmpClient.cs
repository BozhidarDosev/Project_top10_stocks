// Project: Project | Student: Божидар Бисеров Досев | FN: f113085
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Project.Models;

namespace Project.Services
{
    public sealed class FmpClient
    {
        private readonly HttpClient _http;
        private readonly string _apiKey;

        public FmpClient(HttpClient httpClient, string apiKey)
        {
            _http = httpClient;
            _apiKey = apiKey;
        }

        public async Task<List<QuoteDto>> GetBatchQuotesAsync(IEnumerable<string> symbols, CancellationToken ct)
        {
            string list = string.Join(",", symbols);
            string url = "https://financialmodelingprep.com/stable/batch-quote?symbols=" + list + "&apikey=" + _apiKey;

            using (HttpResponseMessage resp = await _http.GetAsync(url, ct).ConfigureAwait(false))
            {
                resp.EnsureSuccessStatusCode();

                ct.ThrowIfCancellationRequested();
                string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

                List<QuoteDto> result = JsonConvert.DeserializeObject<List<QuoteDto>>(json);
                return result ?? new List<QuoteDto>();
            }
        }

        public async Task<List<MarketCapDto>> GetBatchMarketCapsAsync(IEnumerable<string> symbols, CancellationToken ct)
        {
            string list = string.Join(",", symbols);
            string url = "https://financialmodelingprep.com/stable/market-capitalization-batch?symbols=" + list + "&apikey=" + _apiKey;

            using (HttpResponseMessage resp = await _http.GetAsync(url, ct).ConfigureAwait(false))
            {
                resp.EnsureSuccessStatusCode();

                ct.ThrowIfCancellationRequested();
                string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);

                List<MarketCapDto> result = JsonConvert.DeserializeObject<List<MarketCapDto>>(json);
                return result ?? new List<MarketCapDto>();
            }
        }
    }
}
