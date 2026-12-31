using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace SpotifyManager
{
    public class SpotifyApiClient
    {
        public const string DefaultApiBase = "https://api.spotify.com/v1";
        public const int LibraryBatchLimit = 40;
        public const int PlaylistItemsBatchLimit = 100;
        public const int SearchMaxLimit = 10;

        private readonly HttpClient _httpClient;
        private readonly SpotifyAuthService _authService;
        private readonly string _apiBase;
        private readonly JavaScriptSerializer _serializer;
        private string _clientId;
        private SpotifyTokens _tokens;

        public event Action<SpotifyTokens> TokensUpdated;

        public SpotifyApiClient(HttpClient httpClient, SpotifyAuthService authService, string apiBase)
        {
            _httpClient = httpClient ?? new HttpClient();
            _authService = authService ?? new SpotifyAuthService(_httpClient);
            _apiBase = string.IsNullOrEmpty(apiBase) ? DefaultApiBase : apiBase.TrimEnd('/');
            _serializer = new JavaScriptSerializer();
            _serializer.MaxJsonLength = int.MaxValue;
        }

        public SpotifyApiClient(HttpClient httpClient, SpotifyAuthService authService)
            : this(httpClient, authService, DefaultApiBase)
        {
        }

        public void SetCredentials(string clientId, SpotifyTokens tokens)
        {
            _clientId = clientId ?? "";
            _tokens = tokens;
        }

        public SpotifyTokens CurrentTokens
        {
            get { return _tokens; }
        }

        public bool HasSession
        {
            get { return _tokens != null && !string.IsNullOrEmpty(_tokens.AccessToken); }
        }

        public async Task<SpotifyUser> GetCurrentUserAsync(CancellationToken ct)
        {
            var dict = await SendJsonAsync(HttpMethod.Get, _apiBase + "/me", null, ct).ConfigureAwait(false);
            var user = new SpotifyUser();
            if (dict != null)
            {
                user.Id = GetString(dict, "id");
                user.DisplayName = GetString(dict, "display_name");
                if (string.IsNullOrEmpty(user.DisplayName))
                {
                    user.DisplayName = user.Id;
                }
                user.Email = GetString(dict, "email");
                user.Product = GetString(dict, "product");
            }
            return user;
        }

        public async Task<List<TrackItem>> GetLikedTracksAsync(IProgress<ProgressInfo> progress, CancellationToken ct)
        {
            var results = new List<TrackItem>();
            string nextUrl = _apiBase + "/me/tracks?limit=50&offset=0";
            int position = 1;

            while (!string.IsNullOrEmpty(nextUrl))
            {
                ct.ThrowIfCancellationRequested();
                var dict = await SendJsonAsync(HttpMethod.Get, nextUrl, null, ct).ConfigureAwait(false);
                if (dict == null) break;

                int total = GetInt(dict, "total");
                var items = GetList(dict, "items");
                if (items != null)
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        var entry = items[i] as Dictionary<string, object>;
                        var parsed = ParseSavedOrPlaylistTrackEntry(entry, position);
                        if (parsed != null)
                        {
                            results.Add(parsed);
                            position++;
                        }
                    }
                }

                if (progress != null)
                {
                    progress.Report(new ProgressInfo(
                        L.F("api_prog_liked", results.Count, total > 0 ? total : results.Count),
                        results.Count,
                        total > 0 ? total : results.Count,
                        total <= 0));
                }

                nextUrl = GetString(dict, "next");
            }

            return results;
        }

        public async Task RemoveLikedTracksAsync(IList<string> trackUris, IProgress<ProgressInfo> progress, CancellationToken ct)
        {
            var validUris = FilterValidUris(trackUris, "spotify:track:");
            if (validUris.Count == 0) return;

            await RemoveLibraryUrisAsync(validUris, L.T("api_prog_rem_liked"), progress, ct).ConfigureAwait(false);
        }

        public async Task RemovePlaylistsFromLibraryAsync(IList<string> playlistUris, IProgress<ProgressInfo> progress, CancellationToken ct)
        {
            var validUris = FilterValidUris(playlistUris, "spotify:playlist:");
            if (validUris.Count == 0) return;

            await RemoveLibraryUrisAsync(validUris, L.T("api_prog_rem_pl"), progress, ct).ConfigureAwait(false);
        }

        private async Task RemoveLibraryUrisAsync(
            List<string> uris,
            string label,
            IProgress<ProgressInfo> progress,
            CancellationToken ct)
        {
            int total = uris.Count;
            int done = 0;

            for (int i = 0; i < total; i += LibraryBatchLimit)
            {
                ct.ThrowIfCancellationRequested();
                int count = Math.Min(LibraryBatchLimit, total - i);
                var batch = uris.GetRange(i, count);
                var joined = string.Join(",", batch.ToArray());
                var url = _apiBase + "/me/library?uris=" + Uri.EscapeDataString(joined);

                await SendNoContentOrJsonAsync(HttpMethod.Delete, url, null, ct).ConfigureAwait(false);

                done += count;
                if (progress != null)
                {
                    progress.Report(new ProgressInfo(
                        string.Format("{0} ({1}/{2})...", label, done, total),
                        done,
                        total,
                        false));
                }
            }
        }

        public async Task<List<PlaylistItem>> GetUserPlaylistsAsync(IProgress<ProgressInfo> progress, CancellationToken ct)
        {
            var results = new List<PlaylistItem>();
            string nextUrl = _apiBase + "/me/playlists?limit=50&offset=0";

            while (!string.IsNullOrEmpty(nextUrl))
            {
                ct.ThrowIfCancellationRequested();
                var dict = await SendJsonAsync(HttpMethod.Get, nextUrl, null, ct).ConfigureAwait(false);
                if (dict == null) break;

                int total = GetInt(dict, "total");
                var items = GetList(dict, "items");
                if (items != null)
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        var entry = items[i] as Dictionary<string, object>;
                        var pl = ParsePlaylist(entry);
                        if (pl != null)
                        {
                            results.Add(pl);
                        }
                    }
                }

                if (progress != null)
                {
                    progress.Report(new ProgressInfo(
                        L.F("api_prog_playlists", results.Count, total > 0 ? total : results.Count),
                        results.Count,
                        total > 0 ? total : results.Count,
                        total <= 0));
                }

                nextUrl = GetString(dict, "next");
            }

            return results;
        }

        public async Task<PlaylistItem> CreatePlaylistAsync(string name, string description, bool isPublic, CancellationToken ct)
        {
            var payload = new Dictionary<string, object>();
            payload["name"] = name;
            payload["description"] = description ?? "";
            payload["public"] = isPublic;

            var dict = await SendJsonAsync(HttpMethod.Post, _apiBase + "/me/playlists", payload, ct).ConfigureAwait(false);
            return ParsePlaylist(dict);
        }

        public async Task<List<TrackItem>> GetPlaylistItemsAsync(string playlistId, IProgress<ProgressInfo> progress, CancellationToken ct)
        {
            var results = new List<TrackItem>();
            string nextUrl = string.Format("{0}/playlists/{1}/items?limit=100&offset=0", _apiBase, Uri.EscapeDataString(playlistId));
            int position = 1;

            while (!string.IsNullOrEmpty(nextUrl))
            {
                ct.ThrowIfCancellationRequested();
                var dict = await SendJsonAsync(HttpMethod.Get, nextUrl, null, ct).ConfigureAwait(false);
                if (dict == null) break;

                int total = GetInt(dict, "total");
                var items = GetList(dict, "items");
                if (items != null)
                {
                    for (int i = 0; i < items.Count; i++)
                    {
                        var entry = items[i] as Dictionary<string, object>;
                        var parsed = ParseSavedOrPlaylistTrackEntry(entry, position);
                        if (parsed != null)
                        {
                            results.Add(parsed);
                            position++;
                        }
                    }
                }

                if (progress != null)
                {
                    progress.Report(new ProgressInfo(
                        L.F("api_prog_pl_items", results.Count, total > 0 ? total : results.Count),
                        results.Count,
                        total > 0 ? total : results.Count,
                        total <= 0));
                }

                nextUrl = GetString(dict, "next");
            }

            return results;
        }

        public async Task AddItemsToPlaylistAsync(string playlistId, IList<string> uris, IProgress<ProgressInfo> progress, CancellationToken ct)
        {
            var validUris = new List<string>();
            for (int i = 0; i < uris.Count; i++)
            {
                var u = uris[i];
                if (!string.IsNullOrEmpty(u) && !u.StartsWith("spotify:local:", StringComparison.OrdinalIgnoreCase))
                {
                    validUris.Add(u);
                }
            }

            if (validUris.Count == 0) return;

            int total = validUris.Count;
            int added = 0;
            var url = string.Format("{0}/playlists/{1}/items", _apiBase, Uri.EscapeDataString(playlistId));

            for (int i = 0; i < total; i += PlaylistItemsBatchLimit)
            {
                ct.ThrowIfCancellationRequested();
                int count = Math.Min(PlaylistItemsBatchLimit, total - i);
                var batch = validUris.GetRange(i, count);

                var payload = new Dictionary<string, object>();
                payload["uris"] = batch;

                await SendNoContentOrJsonAsync(HttpMethod.Post, url, payload, ct).ConfigureAwait(false);
                added += count;
                if (progress != null)
                {
                    progress.Report(new ProgressInfo(
                        L.F("api_prog_add_items", added, total),
                        added,
                        total,
                        false));
                }
            }
        }

        public async Task RemoveItemsFromPlaylistAsync(
            string playlistId,
            IList<string> uris,
            string snapshotId,
            IProgress<ProgressInfo> progress,
            CancellationToken ct)
        {
            var uniqueUris = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < uris.Count; i++)
            {
                var u = uris[i];
                if (!string.IsNullOrEmpty(u) && !u.StartsWith("spotify:local:", StringComparison.OrdinalIgnoreCase) && seen.Add(u))
                {
                    uniqueUris.Add(u);
                }
            }

            if (uniqueUris.Count == 0) return;

            int total = uniqueUris.Count;
            int removed = 0;
            var url = string.Format("{0}/playlists/{1}/items", _apiBase, Uri.EscapeDataString(playlistId));

            for (int i = 0; i < total; i += PlaylistItemsBatchLimit)
            {
                ct.ThrowIfCancellationRequested();
                int count = Math.Min(PlaylistItemsBatchLimit, total - i);
                var batch = uniqueUris.GetRange(i, count);

                var itemObjs = new List<Dictionary<string, object>>();
                for (int j = 0; j < batch.Count; j++)
                {
                    var obj = new Dictionary<string, object>();
                    obj["uri"] = batch[j];
                    itemObjs.Add(obj);
                }

                var payload = new Dictionary<string, object>();
                payload["items"] = itemObjs;
                if (!string.IsNullOrEmpty(snapshotId))
                {
                    payload["snapshot_id"] = snapshotId;
                }

                var respDict = await SendJsonAsync(HttpMethod.Delete, url, payload, ct).ConfigureAwait(false);
                if (respDict != null)
                {
                    var newSnap = GetString(respDict, "snapshot_id");
                    if (!string.IsNullOrEmpty(newSnap))
                    {
                        snapshotId = newSnap;
                    }
                }

                removed += count;
                if (progress != null)
                {
                    progress.Report(new ProgressInfo(
                        L.F("api_prog_rem_items", removed, total),
                        removed,
                        total,
                        false));
                }
            }
        }

        public async Task ReplacePlaylistItemsAsync(string playlistId, IList<string> orderedUris, IProgress<ProgressInfo> progress, CancellationToken ct)
        {
            var validUris = new List<string>();
            for (int i = 0; i < orderedUris.Count; i++)
            {
                var u = orderedUris[i];
                if (!string.IsNullOrEmpty(u) && !u.StartsWith("spotify:local:", StringComparison.OrdinalIgnoreCase))
                {
                    validUris.Add(u);
                }
            }

            var url = string.Format("{0}/playlists/{1}/items", _apiBase, Uri.EscapeDataString(playlistId));
            int firstCount = Math.Min(PlaylistItemsBatchLimit, validUris.Count);
            var firstBatch = firstCount > 0 ? validUris.GetRange(0, firstCount) : new List<string>();

            var putPayload = new Dictionary<string, object>();
            putPayload["uris"] = firstBatch;

            await SendNoContentOrJsonAsync(HttpMethod.Put, url, putPayload, ct).ConfigureAwait(false);

            if (progress != null)
            {
                progress.Report(new ProgressInfo(
                    L.F("api_prog_update_pl", firstCount, validUris.Count),
                    firstCount,
                    Math.Max(1, validUris.Count),
                    false));
            }

            if (validUris.Count > PlaylistItemsBatchLimit)
            {
                var rest = validUris.GetRange(PlaylistItemsBatchLimit, validUris.Count - PlaylistItemsBatchLimit);
                int done = firstCount;
                for (int i = 0; i < rest.Count; i += PlaylistItemsBatchLimit)
                {
                    ct.ThrowIfCancellationRequested();
                    int count = Math.Min(PlaylistItemsBatchLimit, rest.Count - i);
                    var batch = rest.GetRange(i, count);
                    var postPayload = new Dictionary<string, object>();
                    postPayload["uris"] = batch;

                    await SendNoContentOrJsonAsync(HttpMethod.Post, url, postPayload, ct).ConfigureAwait(false);
                    done += count;
                    if (progress != null)
                    {
                        progress.Report(new ProgressInfo(
                            L.F("api_prog_update_pl", done, validUris.Count),
                            done,
                            validUris.Count,
                            false));
                    }
                }
            }
        }

        public async Task<List<TrackItem>> SearchTracksAsync(string query, int offset, CancellationToken ct)
        {
            var results = new List<TrackItem>();
            if (string.IsNullOrWhiteSpace(query)) return results;

            var url = string.Format(
                "{0}/search?q={1}&type=track&limit={2}&offset={3}",
                _apiBase,
                Uri.EscapeDataString(query.Trim()),
                SearchMaxLimit,
                Math.Max(0, offset));

            var dict = await SendJsonAsync(HttpMethod.Get, url, null, ct).ConfigureAwait(false);
            if (dict == null) return results;

            var tracksWrapper = GetDict(dict, "tracks");
            var items = GetList(tracksWrapper, "items");
            if (items != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var trackObj = items[i] as Dictionary<string, object>;
                    var parsed = ParseTrackObject(trackObj, offset + i + 1, "", false);
                    if (parsed != null)
                    {
                        results.Add(parsed);
                    }
                }
            }

            return results;
        }

        public static DuplicateScanResult FindDuplicates(IList<TrackItem> items, DuplicateMatchMode mode)
        {
            var result = new DuplicateScanResult();
            if (items == null) return result;

            var firstSeenPos = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < items.Count; i++)
            {
                var track = items[i];
                if (track == null) continue;
                result.AllItems.Add(track);

                if (track.IsLocal || (!string.IsNullOrEmpty(track.Uri) && track.Uri.StartsWith("spotify:local:", StringComparison.OrdinalIgnoreCase)))
                {
                    result.LocalTrackCount++;
                    result.KeptItems.Add(track);
                    continue;
                }

                string key;
                if (mode == DuplicateMatchMode.NameAndArtist)
                {
                    key = !string.IsNullOrEmpty(track.Name) ? track.NormalizedKey : track.Uri;
                }
                else
                {
                    key = track.Uri;
                }

                if (string.IsNullOrEmpty(key))
                {
                    result.KeptItems.Add(track);
                    continue;
                }

                int originalPos;
                if (firstSeenPos.TryGetValue(key, out originalPos))
                {
                    var dup = new DuplicateEntry();
                    dup.OriginalPosition = originalPos;
                    dup.DuplicatePosition = track.Position > 0 ? track.Position : (i + 1);
                    dup.Track = track;
                    dup.MatchMode = mode;
                    result.Duplicates.Add(dup);
                }
                else
                {
                    firstSeenPos[key] = track.Position > 0 ? track.Position : (i + 1);
                    result.KeptItems.Add(track);
                }
            }

            return result;
        }

        public static TrackItem ParseSavedOrPlaylistTrackEntry(Dictionary<string, object> entry, int position)
        {
            if (entry == null) return null;

            // Feb 2026 Spotify Web API renamed playlist entry.track -> entry.item; support both safely
            var mediaObj = GetDict(entry, "item") ?? GetDict(entry, "track");
            if (mediaObj == null) return null;

            bool isLocal = GetBool(entry, "is_local");
            string addedAt = GetString(entry, "added_at");
            return ParseTrackObject(mediaObj, position, addedAt, isLocal);
        }

        public static TrackItem ParseTrackObject(Dictionary<string, object> trackObj, int position, string addedAt, bool isLocalFlag)
        {
            if (trackObj == null) return null;

            var item = new TrackItem();
            item.Position = position;
            item.Id = GetString(trackObj, "id");
            item.Uri = GetString(trackObj, "uri");
            item.Name = GetString(trackObj, "name");
            item.DurationMs = GetInt(trackObj, "duration_ms");
            item.AddedAt = addedAt ?? "";
            item.IsLocal = isLocalFlag || GetBool(trackObj, "is_local") ||
                           item.Uri.StartsWith("spotify:local:", StringComparison.OrdinalIgnoreCase);

            var artistsList = GetList(trackObj, "artists");
            if (artistsList != null)
            {
                for (int i = 0; i < artistsList.Count; i++)
                {
                    var aDict = artistsList[i] as Dictionary<string, object>;
                    var aName = GetString(aDict, "name");
                    if (!string.IsNullOrEmpty(aName))
                    {
                        item.Artists.Add(aName);
                    }
                }
            }
            else
            {
                var showDict = GetDict(trackObj, "show");
                var showName = GetString(showDict, "name");
                if (!string.IsNullOrEmpty(showName))
                {
                    item.Artists.Add(showName);
                }
            }

            item.ArtistsText = string.Join(", ", item.Artists.ToArray());

            var albumDict = GetDict(trackObj, "album");
            if (albumDict != null)
            {
                item.AlbumName = GetString(albumDict, "name");
            }

            return item;
        }

        public static PlaylistItem ParsePlaylist(Dictionary<string, object> dict)
        {
            if (dict == null) return null;

            var pl = new PlaylistItem();
            pl.Id = GetString(dict, "id");
            pl.Uri = GetString(dict, "uri");
            if (string.IsNullOrEmpty(pl.Uri) && !string.IsNullOrEmpty(pl.Id))
            {
                pl.Uri = "spotify:playlist:" + pl.Id;
            }
            pl.Name = GetString(dict, "name");
            pl.Description = GetString(dict, "description");
            pl.IsPublic = GetBool(dict, "public");
            pl.IsCollaborative = GetBool(dict, "collaborative");
            pl.SnapshotId = GetString(dict, "snapshot_id");

            var ownerDict = GetDict(dict, "owner");
            if (ownerDict != null)
            {
                pl.OwnerId = GetString(ownerDict, "id");
                pl.OwnerName = GetString(ownerDict, "display_name");
                if (string.IsNullOrEmpty(pl.OwnerName))
                {
                    pl.OwnerName = pl.OwnerId;
                }
            }

            // Feb 2026 Spotify Web API renamed playlist.tracks -> playlist.items; support both safely
            var itemsInfo = GetDict(dict, "items") ?? GetDict(dict, "tracks");
            if (itemsInfo != null)
            {
                pl.TrackCount = GetInt(itemsInfo, "total");
            }

            return pl;
        }

        private async Task<Dictionary<string, object>> SendJsonAsync(
            HttpMethod method,
            string url,
            object jsonPayload,
            CancellationToken ct)
        {
            var body = await SendCoreAsync(method, url, jsonPayload, ct).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }
            return _serializer.Deserialize<Dictionary<string, object>>(body);
        }

        private async Task SendNoContentOrJsonAsync(
            HttpMethod method,
            string url,
            object jsonPayload,
            CancellationToken ct)
        {
            await SendCoreAsync(method, url, jsonPayload, ct).ConfigureAwait(false);
        }

        private async Task<string> SendCoreAsync(
            HttpMethod method,
            string url,
            object jsonPayload,
            CancellationToken ct)
        {
            if (_tokens == null || string.IsNullOrEmpty(_tokens.AccessToken))
            {
                throw new InvalidOperationException(L.T("api_err_no_session"));
            }

            if (!_tokens.IsValid() && !string.IsNullOrEmpty(_tokens.RefreshToken) && !string.IsNullOrEmpty(_clientId))
            {
                await RefreshSessionAsync(ct).ConfigureAwait(false);
            }

            bool refreshedOnce = false;
            int rateLimitRetries = 0;

            while (true)
            {
                ct.ThrowIfCancellationRequested();

                using (var req = new HttpRequestMessage(method, url))
                {
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _tokens.AccessToken);
                    req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                    if (jsonPayload != null)
                    {
                        var json = _serializer.Serialize(jsonPayload);
                        req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    }

                    using (var resp = await _httpClient.SendAsync(req, ct).ConfigureAwait(false))
                    {
                        if ((int)resp.StatusCode == 429 && rateLimitRetries < 5)
                        {
                            int waitSec = 2;
                            IEnumerable<string> retryVals;
                            if (resp.Headers.TryGetValues("Retry-After", out retryVals))
                            {
                                foreach (var v in retryVals)
                                {
                                    int parsed;
                                    if (int.TryParse(v, out parsed))
                                    {
                                        waitSec = Math.Max(1, parsed) + 1;
                                    }
                                    break;
                                }
                            }
                            rateLimitRetries++;
                            await Task.Delay(TimeSpan.FromSeconds(waitSec), ct).ConfigureAwait(false);
                            continue;
                        }

                        if (resp.StatusCode == HttpStatusCode.Unauthorized &&
                            !refreshedOnce &&
                            !string.IsNullOrEmpty(_tokens.RefreshToken) &&
                            !string.IsNullOrEmpty(_clientId))
                        {
                            await RefreshSessionAsync(ct).ConfigureAwait(false);
                            refreshedOnce = true;
                            continue;
                        }

                        var respBody = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        if (!resp.IsSuccessStatusCode)
                        {
                            var friendly = ExtractSpotifyErrorMessage(respBody);
                            throw new InvalidOperationException(L.F("api_err_http", (int)resp.StatusCode, friendly));
                        }

                        return respBody;
                    }
                }
            }
        }

        private async Task RefreshSessionAsync(CancellationToken ct)
        {
            var refreshed = await _authService.RefreshTokenAsync(_clientId, _tokens.RefreshToken, ct).ConfigureAwait(false);
            _tokens = refreshed;
            var handler = TokensUpdated;
            if (handler != null)
            {
                handler(refreshed);
            }
        }

        private string ExtractSpotifyErrorMessage(string body)
        {
            if (string.IsNullOrWhiteSpace(body)) return L.T("api_err_empty");
            try
            {
                var dict = _serializer.Deserialize<Dictionary<string, object>>(body);
                var errObj = GetDict(dict, "error");
                if (errObj != null)
                {
                    var msg = GetString(errObj, "message");
                    if (!string.IsNullOrEmpty(msg)) return msg;
                }
                var desc = GetString(dict, "error_description");
                if (!string.IsNullOrEmpty(desc)) return desc;
            }
            catch
            {
            }
            return body.Length > 240 ? body.Substring(0, 240) + "..." : body;
        }

        private static List<string> FilterValidUris(IList<string> uris, string requiredPrefix)
        {
            var list = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            if (uris == null) return list;

            for (int i = 0; i < uris.Count; i++)
            {
                var u = uris[i];
                if (!string.IsNullOrEmpty(u) &&
                    u.StartsWith(requiredPrefix, StringComparison.OrdinalIgnoreCase) &&
                    seen.Add(u))
                {
                    list.Add(u);
                }
            }
            return list;
        }

        private static Dictionary<string, object> GetDict(Dictionary<string, object> dict, string key)
        {
            if (dict == null) return null;
            object val;
            if (dict.TryGetValue(key, out val))
            {
                return val as Dictionary<string, object>;
            }
            return null;
        }

        private static IList GetList(Dictionary<string, object> dict, string key)
        {
            if (dict == null) return null;
            object val;
            if (dict.TryGetValue(key, out val))
            {
                return val as IList;
            }
            return null;
        }

        private static string GetString(Dictionary<string, object> dict, string key)
        {
            if (dict == null) return "";
            object val;
            if (dict.TryGetValue(key, out val) && val != null)
            {
                return val.ToString();
            }
            return "";
        }

        private static int GetInt(Dictionary<string, object> dict, string key)
        {
            if (dict == null) return 0;
            object val;
            if (dict.TryGetValue(key, out val) && val != null)
            {
                int parsed;
                if (int.TryParse(val.ToString(), out parsed))
                {
                    return parsed;
                }
            }
            return 0;
        }

        private static bool GetBool(Dictionary<string, object> dict, string key)
        {
            if (dict == null) return false;
            object val;
            if (dict.TryGetValue(key, out val) && val != null)
            {
                bool parsed;
                if (bool.TryParse(val.ToString(), out parsed))
                {
                    return parsed;
                }
            }
            return false;
        }
    }
}
