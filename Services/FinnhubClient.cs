
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Project.Models;

//Student: Божидар Бисеров Досев | FN: f113085
namespace Project.Services
{
    public sealed class FinnhubClient
    {
        private readonly HttpClient _http;
        private readonly string _token;

        public FinnhubClient(HttpClient httpClient, string token)
        {
            _http = httpClient;
            _token = token ?? "";
        }

        public async Task<FinnhubQuoteDto> GetQuoteAsync(string symbol, CancellationToken ct)
        {
            string url = "https://finnhub.io/api/v1/quote?symbol=" + Uri.EscapeDataString(symbol) + "&token=" + _token;
            using (HttpResponseMessage resp = await _http.GetAsync(url, ct).ConfigureAwait(false))
            {
                if (!resp.IsSuccessStatusCode)
                {
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    throw new Exception("HTTP " + (int)resp.StatusCode + " " + resp.ReasonPhrase + " | " + body);
                }

                string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                return JsonConvert.DeserializeObject<FinnhubQuoteDto>(json);
            }
        }

        public async Task<FinnhubProfileDto> GetProfile2Async(string symbol, CancellationToken ct)
        {
            string url = "https://finnhub.io/api/v1/stock/profile2?symbol=" + Uri.EscapeDataString(symbol) + "&token=" + _token;
            using (HttpResponseMessage resp = await _http.GetAsync(url, ct).ConfigureAwait(false))
            {
                if (!resp.IsSuccessStatusCode)
                {
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    throw new Exception("HTTP " + (int)resp.StatusCode + " " + resp.ReasonPhrase + " | " + body);
                }

                string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                return JsonConvert.DeserializeObject<FinnhubProfileDto>(json);
            }
        }
    }
}
