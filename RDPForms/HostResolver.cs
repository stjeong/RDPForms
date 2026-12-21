using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace RDPForms
{
    // Resolves an RDP host given as an http(s) URL: the URL is requested and the first line of the
    // response body is the address to connect to. Results are cached per URL.
    // Not thread-safe; use from the UI thread.
    internal sealed class HostResolver : IDisposable
    {
        const int MaxShownResponseLength = 100;

        readonly HttpClient _http;
        readonly Dictionary<string, Task<string>> _requests = new Dictionary<string, Task<string>>(StringComparer.Ordinal);

        public HostResolver()
        {
            _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("RDPForms/" + MainForm.Version);
        }

        public void Dispose()
        {
            _http.Dispose();
        }

        public static bool IsUrl(string host)
        {
            return Uri.TryCreate(host?.Trim(), UriKind.Absolute, out Uri uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        // Returns the cached request for the URL, starting one if there is none
        // (or, with retryFailed, if the previous one failed; with refresh, always).
        public Task<string> ResolveAsync(string url, bool retryFailed, bool refresh = false)
        {
            url = url.Trim();
            if (!refresh && _requests.TryGetValue(url, out Task<string> existing) && !(retryFailed && existing.IsFaulted))
            {
                return existing;
            }

            Task<string> request = RequestAsync(url);
            _requests[url] = request;
            return request;
        }

        // Clears cached results so the next ResolveAsync requests the URLs again.
        public void Clear()
        {
            _requests.Clear();
        }

        // Current state of a URL without starting a request.
        public HostState GetState(string url, out string address, out string error)
        {
            address = null;
            error = null;
            if (!_requests.TryGetValue(url.Trim(), out Task<string> request))
            {
                return HostState.Pending;
            }

            if (request.Status == TaskStatus.RanToCompletion)
            {
                address = request.Result;
                return HostState.Resolved;
            }

            if (request.IsFaulted || request.IsCanceled)
            {
                error = request.IsCanceled ? "요청이 취소되었습니다." : request.Exception.GetBaseException().Message;
                return HostState.Failed;
            }

            return HostState.Pending;
        }

        async Task<string> RequestAsync(string url)
        {
            string body;
            try
            {
                using (HttpResponseMessage response = await _http.GetAsync(url).ConfigureAwait(false))
                {
                    response.EnsureSuccessStatusCode();
                    body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                }
            }
            catch (TaskCanceledException)
            {
                throw new TimeoutException($"응답이 {(int)_http.Timeout.TotalSeconds}초 안에 오지 않았습니다.");
            }

            string address = FirstLine(body);
            if (Uri.CheckHostName(address) == UriHostNameType.Unknown)
            {
                string shown = address.Length > MaxShownResponseLength ? address.Substring(0, MaxShownResponseLength) + "..." : address;
                throw new InvalidDataException($"응답이 IP 주소나 호스트 이름이 아닙니다: \"{shown}\"");
            }

            return address;
        }

        static string FirstLine(string text)
        {
            using (var reader = new StringReader(text ?? ""))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    line = line.Trim();
                    if (line.Length > 0)
                    {
                        return line;
                    }
                }
            }

            return "";
        }
    }

    internal enum HostState
    {
        Pending,
        Resolved,
        Failed,
    }
}
