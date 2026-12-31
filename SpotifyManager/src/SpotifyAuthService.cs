using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace SpotifyManager
{
    public class SpotifyAuthService
    {
        public const int DefaultCallbackPort = 8888;
        public const string RedirectUri = "http://127.0.0.1:8888/callback";
        public const string DefaultAuthEndpoint = "https://accounts.spotify.com/authorize";
        public const string DefaultTokenEndpoint = "https://accounts.spotify.com/api/token";
        public const string RequiredScopes =
            "user-read-private user-library-read user-library-modify " +
            "playlist-read-private playlist-read-collaborative " +
            "playlist-modify-public playlist-modify-private";

        private readonly HttpClient _httpClient;
        private readonly string _authEndpoint;
        private readonly string _tokenEndpoint;
        private readonly JavaScriptSerializer _serializer;

        public SpotifyAuthService(HttpClient httpClient, string authEndpoint, string tokenEndpoint)
        {
            _httpClient = httpClient ?? new HttpClient();
            _authEndpoint = string.IsNullOrEmpty(authEndpoint) ? DefaultAuthEndpoint : authEndpoint;
            _tokenEndpoint = string.IsNullOrEmpty(tokenEndpoint) ? DefaultTokenEndpoint : tokenEndpoint;
            _serializer = new JavaScriptSerializer();
        }

        public SpotifyAuthService(HttpClient httpClient) : this(httpClient, DefaultAuthEndpoint, DefaultTokenEndpoint)
        {
        }

        public static string GenerateCodeVerifier()
        {
            var bytes = new byte[64];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            return Base64UrlEncode(bytes);
        }

        public static string ComputeCodeChallenge(string codeVerifier)
        {
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.ASCII.GetBytes(codeVerifier));
                return Base64UrlEncode(hash);
            }
        }

        public static string GenerateState()
        {
            var bytes = new byte[16];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            return Base64UrlEncode(bytes);
        }

        public static string Base64UrlEncode(byte[] input)
        {
            return Convert.ToBase64String(input)
                .Replace("+", "-")
                .Replace("/", "_")
                .Replace("=", "");
        }

        public string BuildAuthorizeUrl(string clientId, string codeChallenge, string state)
        {
            var query = new StringBuilder();
            query.Append("client_id=").Append(Uri.EscapeDataString(clientId));
            query.Append("&response_type=code");
            query.Append("&redirect_uri=").Append(Uri.EscapeDataString(RedirectUri));
            query.Append("&scope=").Append(Uri.EscapeDataString(RequiredScopes));
            query.Append("&state=").Append(Uri.EscapeDataString(state));
            query.Append("&code_challenge_method=S256");
            query.Append("&code_challenge=").Append(Uri.EscapeDataString(codeChallenge));
            return _authEndpoint + "?" + query.ToString();
        }

        public async Task<SpotifyTokens> AuthorizeInteractiveAsync(string clientId, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                throw new InvalidOperationException(L.T("auth_err_cid"));
            }

            var verifier = GenerateCodeVerifier();
            var challenge = ComputeCodeChallenge(verifier);
            var expectedState = GenerateState();
            var authorizeUrl = BuildAuthorizeUrl(clientId.Trim(), challenge, expectedState);

            var listener = new TcpListener(IPAddress.Loopback, DefaultCallbackPort);
            try
            {
                listener.Start();
            }
            catch (SocketException ex)
            {
                throw new InvalidOperationException(L.F("auth_err_port", ex.Message), ex);
            }

            string authCode;
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = authorizeUrl,
                    UseShellExecute = true
                });

                authCode = await WaitForOAuthCallbackAsync(listener, expectedState, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                try { listener.Stop(); } catch { }
            }

            return await ExchangeCodeForTokenAsync(clientId.Trim(), authCode, verifier, cancellationToken).ConfigureAwait(false);
        }

        public static async Task<string> WaitForOAuthCallbackAsync(
            TcpListener listener,
            string expectedState,
            CancellationToken cancellationToken)
        {
            string authCode = null;
            string authError = null;

            using (cancellationToken.Register(delegate
            {
                try { listener.Stop(); } catch { }
            }))
            {
                while (authCode == null && authError == null)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    TcpClient client;
                    try
                    {
                        client = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                    }
                    catch (ObjectDisposedException)
                    {
                        throw new OperationCanceledException(cancellationToken);
                    }
                    catch (SocketException)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            throw new OperationCanceledException(cancellationToken);
                        }
                        throw;
                    }

                    using (client)
                    {
                        client.ReceiveTimeout = 5000;
                        client.SendTimeout = 5000;

                        var stream = client.GetStream();
                        var requestLine = await ReadRequestLineAsync(stream, cancellationToken).ConfigureAwait(false);
                        if (string.IsNullOrEmpty(requestLine))
                        {
                            continue;
                        }

                        // Example: "GET /callback?code=abc&state=xyz HTTP/1.1"
                        var parts = requestLine.Split(' ');
                        if (parts.Length < 2)
                        {
                            await WriteHttpResponseAsync(stream, 400, "Bad Request", "text/plain; charset=utf-8", "Bad Request").ConfigureAwait(false);
                            continue;
                        }

                        var rawTarget = parts[1];
                        string path = rawTarget;
                        string query = "";
                        int qIdx = rawTarget.IndexOf('?');
                        if (qIdx >= 0)
                        {
                            path = rawTarget.Substring(0, qIdx);
                            query = rawTarget.Substring(qIdx + 1);
                        }

                        if (!string.Equals(path, "/callback", StringComparison.OrdinalIgnoreCase))
                        {
                            await WriteHttpResponseAsync(stream, 404, "Not Found", "text/plain; charset=utf-8", "Not Found").ConfigureAwait(false);
                            continue;
                        }

                        var queryParams = ParseQueryString(query);
                        string state;
                        queryParams.TryGetValue("state", out state);
                        string error;
                        queryParams.TryGetValue("error", out error);
                        string code;
                        queryParams.TryGetValue("code", out code);

                        bool success = false;
                        if (!string.Equals(state, expectedState, StringComparison.Ordinal))
                        {
                            authError = L.T("auth_err_state");
                        }
                        else if (!string.IsNullOrEmpty(error))
                        {
                            authError = L.F("auth_err_denied", error);
                        }
                        else if (string.IsNullOrEmpty(code))
                        {
                            authError = L.T("auth_err_nocode");
                        }
                        else
                        {
                            authCode = code;
                            success = true;
                        }

                        var html = BuildCallbackHtml(success, authError);
                        await WriteHttpResponseAsync(stream, 200, "OK", "text/html; charset=utf-8", html).ConfigureAwait(false);
                    }
                }
            }

            if (!string.IsNullOrEmpty(authError))
            {
                throw new InvalidOperationException(authError);
            }

            return authCode;
        }

        private static async Task<string> ReadRequestLineAsync(NetworkStream stream, CancellationToken ct)
        {
            var buffer = new byte[4096];
            var sb = new StringBuilder();
            int total = 0;

            while (total < 16384)
            {
                int read = await stream.ReadAsync(buffer, 0, buffer.Length, ct).ConfigureAwait(false);
                if (read <= 0) break;
                total += read;
                sb.Append(Encoding.ASCII.GetString(buffer, 0, read));
                var text = sb.ToString();
                if (text.Contains("\r\n\r\n") || text.Contains("\n\n"))
                {
                    break;
                }
            }

            var full = sb.ToString();
            int lineEnd = full.IndexOf('\n');
            if (lineEnd < 0) return full.Trim();
            return full.Substring(0, lineEnd).Trim('\r', '\n');
        }

        private static async Task WriteHttpResponseAsync(
            NetworkStream stream,
            int statusCode,
            string reason,
            string contentType,
            string body)
        {
            var bodyBytes = Encoding.UTF8.GetBytes(body ?? "");
            var headerText = string.Format(
                "HTTP/1.1 {0} {1}\r\nContent-Type: {2}\r\nContent-Length: {3}\r\nConnection: close\r\n\r\n",
                statusCode,
                reason,
                contentType,
                bodyBytes.Length);
            var headerBytes = Encoding.ASCII.GetBytes(headerText);

            await stream.WriteAsync(headerBytes, 0, headerBytes.Length).ConfigureAwait(false);
            if (bodyBytes.Length > 0)
            {
                await stream.WriteAsync(bodyBytes, 0, bodyBytes.Length).ConfigureAwait(false);
            }
            await stream.FlushAsync().ConfigureAwait(false);
        }

        public async Task<SpotifyTokens> ExchangeCodeForTokenAsync(
            string clientId,
            string code,
            string codeVerifier,
            CancellationToken cancellationToken)
        {
            var form = new Dictionary<string, string>();
            form["client_id"] = clientId;
            form["grant_type"] = "authorization_code";
            form["code"] = code;
            form["redirect_uri"] = RedirectUri;
            form["code_verifier"] = codeVerifier;

            using (var content = new FormUrlEncodedContent(form))
            {
                var response = await _httpClient.PostAsync(_tokenEndpoint, content, cancellationToken).ConfigureAwait(false);
                var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(L.F("auth_err_token", (int)response.StatusCode, body));
                }

                return ParseTokenResponse(body, null);
            }
        }

        public async Task<SpotifyTokens> RefreshTokenAsync(
            string clientId,
            string refreshToken,
            CancellationToken cancellationToken)
        {
            var form = new Dictionary<string, string>();
            form["client_id"] = clientId;
            form["grant_type"] = "refresh_token";
            form["refresh_token"] = refreshToken;

            using (var content = new FormUrlEncodedContent(form))
            {
                var response = await _httpClient.PostAsync(_tokenEndpoint, content, cancellationToken).ConfigureAwait(false);
                var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(L.F("auth_err_refresh", (int)response.StatusCode, body));
                }

                return ParseTokenResponse(body, refreshToken);
            }
        }

        private SpotifyTokens ParseTokenResponse(string json, string fallbackRefreshToken)
        {
            var dict = _serializer.Deserialize<Dictionary<string, object>>(json);
            if (dict == null)
            {
                throw new InvalidOperationException(L.T("auth_err_parse"));
            }

            var tokens = new SpotifyTokens();
            tokens.AccessToken = GetString(dict, "access_token");
            var newRefresh = GetString(dict, "refresh_token");
            tokens.RefreshToken = string.IsNullOrEmpty(newRefresh) ? (fallbackRefreshToken ?? "") : newRefresh;
            tokens.Scope = GetString(dict, "scope");

            int expiresIn = 3600;
            object expObj;
            if (dict.TryGetValue("expires_in", out expObj) && expObj != null)
            {
                int parsed;
                if (int.TryParse(expObj.ToString(), out parsed))
                {
                    expiresIn = parsed;
                }
            }
            tokens.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(expiresIn);
            return tokens;
        }

        private static string GetString(Dictionary<string, object> dict, string key)
        {
            object val;
            if (dict.TryGetValue(key, out val) && val != null)
            {
                return val.ToString();
            }
            return "";
        }

        public static Dictionary<string, string> ParseQueryString(string query)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(query)) return result;

            var trimmed = query.StartsWith("?") ? query.Substring(1) : query;
            var pairs = trimmed.Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < pairs.Length; i++)
            {
                var idx = pairs[i].IndexOf('=');
                if (idx < 0)
                {
                    result[Uri.UnescapeDataString(pairs[i])] = "";
                }
                else
                {
                    var key = Uri.UnescapeDataString(pairs[i].Substring(0, idx));
                    var val = Uri.UnescapeDataString(pairs[i].Substring(idx + 1).Replace("+", " "));
                    result[key] = val;
                }
            }
            return result;
        }

        private static string BuildCallbackHtml(bool success, string error)
        {
            var title = success ? L.T("auth_cb_ok_title") : L.T("auth_cb_fail_title");
            var color = success ? "#1DB954" : "#E53935";
            var subtitle = success
                ? L.T("auth_cb_ok_body")
                : WebUtility.HtmlEncode(error ?? L.T("auth_cb_unknown_err"));

            return "<!DOCTYPE html><html lang=\"" + L.CurrentLanguage + "\"><head><meta charset=\"utf-8\"/><title>" + L.AppTitle + "</title>" +
                   "<style>body{background:#121212;color:#fff;font-family:'Segoe UI',sans-serif;display:flex;" +
                   "align-items:center;justify-content:center;height:100vh;margin:0;}" +
                   ".card{background:#181818;border:1px solid #2a2a2a;border-radius:16px;padding:36px 44px;" +
                   "max-width:460px;text-align:center;box-shadow:0 12px 40px rgba(0,0,0,0.5);}" +
                   ".dot{width:54px;height:54px;border-radius:50%;background:" + color + ";margin:0 auto 18px;" +
                   "display:flex;align-items:center;justify-content:center;font-size:28px;font-weight:bold;color:#000;}" +
                   "h1{margin:0 0 12px;font-size:24px;}p{color:#b3b3b3;line-height:1.5;margin:0;}</style></head>" +
                   "<body><div class=\"card\"><div class=\"dot\">" + (success ? "✓" : "!") + "</div>" +
                   "<h1>" + WebUtility.HtmlEncode(title) + "</h1><p>" + subtitle + "</p></div></body></html>";
        }
    }
}
