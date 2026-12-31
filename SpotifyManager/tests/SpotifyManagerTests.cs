using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Markup;
using SpotifyManager;

namespace SpotifyManagerTests
{
    public static class TestRunner
    {
        private static int _passed;
        private static int _failed;

        [STAThread]
        public static int Main(string[] args)
        {
            Run("PKCE verifier, challenge & authorize URL", TestPkceAndAuthorizeUrl);
            Run("OAuth TcpListener callback handles /favicon.ico and extracts code", TestOAuthTcpCallback);
            Run("ConfigStore save/load, DPAPI secret, Language & JSON backup", TestConfigStoreAndBackup);
            Run("Localization completeness across TR, EN, RU", TestLocalizationCompleteness);
            Run("JSON parser: 2026 item field & legacy track field", TestJsonParsing2026AndLegacy);
            Run("FindDuplicates: ExactUri, NameAndArtist & local tracks", TestFindDuplicates);
            Run("HTTP integration: all 2026 Spotify endpoints, DELETE body, batching, 429 & 401", TestHttpIntegration);
            Run("WPF MainWindow XAML load, controller binding & live TR/EN/RU switching", TestWpfXamlAndController);

            Console.WriteLine();
            Console.WriteLine("=========================================");
            Console.WriteLine(string.Format("Sonuc: {0} basarili, {1} basarisiz", _passed, _failed));
            Console.WriteLine("=========================================");
            return _failed == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                _passed++;
                Console.WriteLine("[PASS] " + name);
            }
            catch (Exception ex)
            {
                _failed++;
                Console.WriteLine("[FAIL] " + name + " -> " + ex.Message);
                Console.WriteLine(ex.ToString());
            }
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new Exception("Assertion failed: " + message);
        }

        private static void TestPkceAndAuthorizeUrl()
        {
            var verifier = SpotifyAuthService.GenerateCodeVerifier();
            Assert(verifier.Length >= 43 && verifier.Length <= 128, "Verifier length out of RFC 7636 range");
            Assert(!verifier.Contains("+") && !verifier.Contains("/") && !verifier.Contains("="), "Verifier not URL-safe");

            var challenge = SpotifyAuthService.ComputeCodeChallenge(verifier);
            Assert(challenge.Length == 43, "SHA256 base64url challenge must be 43 chars");
            Assert(!challenge.Contains("="), "Challenge must not contain padding");

            var auth = new SpotifyAuthService(new HttpClient());
            var url = auth.BuildAuthorizeUrl("my_client_123", challenge, "state_xyz");
            Assert(url.Contains("client_id=my_client_123"), "Missing client_id");
            Assert(url.Contains("code_challenge_method=S256"), "Missing S256");
            Assert(url.Contains(Uri.EscapeDataString("http://127.0.0.1:8888/callback")), "Missing 127.0.0.1 redirect URI");
            Assert(url.Contains("user-library-modify"), "Missing user-library-modify scope");
            Assert(url.Contains("playlist-modify-private"), "Missing playlist-modify-private scope");
        }

        private static void TestOAuthTcpCallback()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;

            try
            {
                var waitTask = SpotifyAuthService.WaitForOAuthCallbackAsync(listener, "st_ok_99", CancellationToken.None);

                using (var http = new HttpClient())
                {
                    // Simulate browser requesting /favicon.ico first (must be ignored gracefully)
                    var favResp = http.GetAsync(string.Format("http://127.0.0.1:{0}/favicon.ico", port)).GetAwaiter().GetResult();
                    Assert((int)favResp.StatusCode == 404, "Expected 404 on /favicon.ico");

                    // Now simulate Spotify redirect to /callback
                    var cbResp = http.GetAsync(string.Format("http://127.0.0.1:{0}/callback?code=auth_code_777&state=st_ok_99", port)).GetAwaiter().GetResult();
                    Assert((int)cbResp.StatusCode == 200, "Expected 200 on /callback");
                    var html = cbResp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    Assert(html.Contains("Spotify Playlist Cleaner"), "Callback HTML missing brand");
                }

                var code = waitTask.GetAwaiter().GetResult();
                Assert(code == "auth_code_777", "Expected auth_code_777, got " + code);
            }
            finally
            {
                try { listener.Stop(); } catch { }
            }
        }

        private static void TestConfigStoreAndBackup()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "SpotyCleanTest_" + Guid.NewGuid().ToString("N"));
            try
            {
                var store = new ConfigStore(tempDir);
                var secret = "rt_super_secret_token_987654";
                var encrypted = store.ProtectSecret(secret);
                Assert(!string.IsNullOrEmpty(encrypted) && encrypted != secret, "Secret should be encrypted");
                Assert(store.UnprotectSecret(encrypted) == secret, "DPAPI roundtrip failed");

                var cfg = new AppConfig { ClientId = "cid_abc", EncryptedRefreshToken = encrypted, Language = "ru" };
                store.SaveConfig(cfg);

                var loaded = store.LoadConfig();
                Assert(loaded.ClientId == "cid_abc", "ClientId mismatch");
                Assert(loaded.Language == "ru", "Language persistence mismatch");
                Assert(store.UnprotectSecret(loaded.EncryptedRefreshToken) == secret, "Loaded refresh token mismatch");

                var tracks = new List<TrackItem>
                {
                    new TrackItem { Position = 1, Uri = "spotify:track:111", Name = "Sarki 1", Artists = new List<string> { "Sanatci A" }, ArtistsText = "Sanatci A", AlbumName = "Album X", DurationMs = 195000 }
                };
                var backupPath = store.SaveTracksBackup("test_yedek", tracks, null);
                Assert(File.Exists(backupPath), "Backup file not created");
                var content = File.ReadAllText(backupPath, Encoding.UTF8);
                Assert(content.Contains("spotify:track:111") && content.Contains("Sarki 1"), "Backup JSON missing track info");
            }
            finally
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private static void TestJsonParsing2026AndLegacy()
        {
            var ser = new JavaScriptSerializer();

            var json2026 = "{\"added_at\":\"2026-06-01T12:00:00Z\",\"is_local\":false,\"item\":{\"id\":\"t1\",\"uri\":\"spotify:track:t1\",\"name\":\"Yeni Sarki\",\"duration_ms\":210000,\"artists\":[{\"name\":\"Sanatci 1\"},{\"name\":\"Sanatci 2\"}],\"album\":{\"name\":\"Yeni Album\"}}}";
            var entry2026 = ser.Deserialize<Dictionary<string, object>>(json2026);
            var parsed2026 = SpotifyApiClient.ParseSavedOrPlaylistTrackEntry(entry2026, 1);
            Assert(parsed2026 != null && parsed2026.Uri == "spotify:track:t1", "Failed parsing 2026 'item' field");
            Assert(parsed2026.ArtistsText == "Sanatci 1, Sanatci 2", "Artists join mismatch");
            Assert(parsed2026.DurationText == "3:30", "Duration formatting mismatch: " + parsed2026.DurationText);

            var jsonLegacy = "{\"added_at\":\"2025-01-10T08:00:00Z\",\"track\":{\"id\":\"t2\",\"uri\":\"spotify:track:t2\",\"name\":\"Eski Sarki\",\"duration_ms\":65000,\"artists\":[{\"name\":\"Solo\"}],\"album\":{\"name\":\"Eski Album\"}}}";
            var entryLegacy = ser.Deserialize<Dictionary<string, object>>(jsonLegacy);
            var parsedLegacy = SpotifyApiClient.ParseSavedOrPlaylistTrackEntry(entryLegacy, 2);
            Assert(parsedLegacy != null && parsedLegacy.Uri == "spotify:track:t2", "Failed parsing 'track' field");
            Assert(parsedLegacy.DurationText == "1:05", "Duration format mismatch");

            var pl2026Json = "{\"id\":\"p1\",\"uri\":\"spotify:playlist:p1\",\"name\":\"Liste 2026\",\"public\":false,\"owner\":{\"id\":\"u1\",\"display_name\":\"Enes\"},\"items\":{\"total\":42}}";
            var pl2026 = SpotifyApiClient.ParsePlaylist(ser.Deserialize<Dictionary<string, object>>(pl2026Json));
            Assert(pl2026.TrackCount == 42 && pl2026.OwnerName == "Enes" && !pl2026.IsPublic, "2026 playlist parse failed");

            var plLegacyJson = "{\"id\":\"p2\",\"name\":\"Liste Eski\",\"public\":true,\"owner\":{\"id\":\"u2\"},\"tracks\":{\"total\":15}}";
            var plLegacy = SpotifyApiClient.ParsePlaylist(ser.Deserialize<Dictionary<string, object>>(plLegacyJson));
            Assert(plLegacy.TrackCount == 15 && plLegacy.Uri == "spotify:playlist:p2" && plLegacy.OwnerName == "u2", "Legacy playlist parse failed");
        }

        private static void TestFindDuplicates()
        {
            var items = new List<TrackItem>
            {
                new TrackItem { Position = 1, Uri = "spotify:track:A", Name = "Song A", ArtistsText = "Artist 1" },
                new TrackItem { Position = 2, Uri = "spotify:track:B", Name = "Song B", ArtistsText = "Artist 2" },
                new TrackItem { Position = 3, Uri = "spotify:track:A", Name = "Song A", ArtistsText = "Artist 1" },
                new TrackItem { Position = 4, Uri = "spotify:track:A_REMASTER", Name = "song a ", ArtistsText = "artist 1" },
                new TrackItem { Position = 5, Uri = "spotify:track:C", Name = "Song C", ArtistsText = "Artist 3" },
                new TrackItem { Position = 6, Uri = "spotify:local:artist:album:file:120", Name = "Local", ArtistsText = "Me", IsLocal = true }
            };

            var exact = SpotifyApiClient.FindDuplicates(items, DuplicateMatchMode.ExactUri);
            Assert(exact.Duplicates.Count == 1, "ExactUri should find 1 duplicate, found " + exact.Duplicates.Count);
            Assert(exact.Duplicates[0].OriginalPosition == 1 && exact.Duplicates[0].DuplicatePosition == 3, "Wrong positions");
            Assert(exact.KeptItems.Count == 5, "Kept count should be 5");
            Assert(exact.LocalTrackCount == 1, "LocalTrackCount should be 1");

            var byName = SpotifyApiClient.FindDuplicates(items, DuplicateMatchMode.NameAndArtist);
            Assert(byName.Duplicates.Count == 2, "NameAndArtist should find 2 duplicates, found " + byName.Duplicates.Count);
            Assert(byName.KeptItems.Select(t => t.Uri).SequenceEqual(new[] { "spotify:track:A", "spotify:track:B", "spotify:track:C", "spotify:local:artist:album:file:120" }),
                "Order preservation failed");
        }

        private static void TestHttpIntegration()
        {
            var server = new TcpListener(IPAddress.Loopback, 0);
            server.Start();
            int port = ((IPEndPoint)server.LocalEndpoint).Port;
            var baseUrl = string.Format("http://127.0.0.1:{0}", port);

            var recorded = new List<string>();
            int meCalls = 0;
            int libraryDeleteCalls = 0;
            int playlistAddCalls = 0;
            string capturedDeleteBody = "";
            bool sentRateLimit = false;
            bool running = true;

            var serverTask = Task.Run(async delegate
            {
                while (running)
                {
                    TcpClient client;
                    try
                    {
                        client = await server.AcceptTcpClientAsync();
                    }
                    catch
                    {
                        break;
                    }

                    using (client)
                    {
                        var stream = client.GetStream();
                        var rawReq = ReadFullHttpRequest(stream);
                        if (rawReq == null) continue;

                        string method = rawReq.Method;
                        string pathAndQuery = rawReq.PathAndQuery;
                        string reqBody = rawReq.Body;
                        recorded.Add(method + " " + pathAndQuery);

                        int status = 200;
                        string reason = "OK";
                        string extraHeaders = "";
                        string respBody = "{}";

                        if (pathAndQuery == "/api/token" && method == "POST")
                        {
                            respBody = "{\"access_token\":\"refreshed_tok\",\"refresh_token\":\"rt_2\",\"expires_in\":3600}";
                        }
                        else if (pathAndQuery == "/v1/me" && method == "GET")
                        {
                            meCalls++;
                            if (meCalls == 1)
                            {
                                status = 401;
                                reason = "Unauthorized";
                                respBody = "{\"error\":{\"status\":401,\"message\":\"expired\"}}";
                            }
                            else
                            {
                                respBody = "{\"id\":\"user1\",\"display_name\":\"Test User\",\"product\":\"premium\"}";
                            }
                        }
                        else if (pathAndQuery.StartsWith("/v1/me/tracks") && method == "GET")
                        {
                            if (!sentRateLimit)
                            {
                                sentRateLimit = true;
                                status = 429;
                                reason = "Too Many Requests";
                                extraHeaders = "Retry-After: 1\r\n";
                                respBody = "{\"error\":{\"status\":429,\"message\":\"rate limited\"}}";
                            }
                            else if (pathAndQuery.Contains("offset=0"))
                            {
                                respBody = "{\"total\":2,\"next\":\"" + baseUrl + "/v1/me/tracks?limit=50&offset=1\",\"items\":[{\"added_at\":\"2026-01-01T00:00:00Z\",\"track\":{\"id\":\"1\",\"uri\":\"spotify:track:1\",\"name\":\"T1\",\"duration_ms\":100000,\"artists\":[{\"name\":\"A1\"}],\"album\":{\"name\":\"Al1\"}}}]}";
                            }
                            else
                            {
                                respBody = "{\"total\":2,\"next\":null,\"items\":[{\"added_at\":\"2026-01-02T00:00:00Z\",\"track\":{\"id\":\"2\",\"uri\":\"spotify:track:2\",\"name\":\"T2\",\"duration_ms\":120000,\"artists\":[{\"name\":\"A2\"}],\"album\":{\"name\":\"Al2\"}}}]}";
                            }
                        }
                        else if (pathAndQuery.StartsWith("/v1/me/library") && method == "DELETE")
                        {
                            libraryDeleteCalls++;
                            status = 200;
                            respBody = "";
                        }
                        else if (pathAndQuery == "/v1/me/playlists" && method == "POST")
                        {
                            respBody = "{\"id\":\"pl_new\",\"uri\":\"spotify:playlist:pl_new\",\"name\":\"Yeni Liste\",\"public\":false,\"owner\":{\"id\":\"user1\",\"display_name\":\"Test User\"},\"items\":{\"total\":0}}";
                        }
                        else if (pathAndQuery.StartsWith("/v1/playlists/pl_new/items") && method == "GET")
                        {
                            respBody = "{\"total\":1,\"next\":null,\"items\":[{\"added_at\":\"2026-05-01T00:00:00Z\",\"item\":{\"id\":\"9\",\"uri\":\"spotify:track:9\",\"name\":\"Item 2026\",\"duration_ms\":180000,\"artists\":[{\"name\":\"Sanatci\"}],\"album\":{\"name\":\"Alb\"}}}]}";
                        }
                        else if (pathAndQuery == "/v1/playlists/pl_new/items" && method == "POST")
                        {
                            playlistAddCalls++;
                            respBody = "{\"snapshot_id\":\"snap2\"}";
                        }
                        else if (pathAndQuery == "/v1/playlists/pl_new/items" && method == "DELETE")
                        {
                            capturedDeleteBody = reqBody;
                            respBody = "{\"snapshot_id\":\"snap3\"}";
                        }
                        else if (pathAndQuery == "/v1/playlists/pl_new/items" && method == "PUT")
                        {
                            respBody = "{\"snapshot_id\":\"snap4\"}";
                        }
                        else if (pathAndQuery.StartsWith("/v1/search?") && method == "GET")
                        {
                            respBody = "{\"tracks\":{\"items\":[{\"id\":\"s1\",\"uri\":\"spotify:track:s1\",\"name\":\"Found Song\",\"duration_ms\":200000,\"artists\":[{\"name\":\"Found Artist\"}],\"album\":{\"name\":\"Found Album\"}}]}}";
                        }

                        var bodyBytes = Encoding.UTF8.GetBytes(respBody);
                        var header = string.Format(
                            "HTTP/1.1 {0} {1}\r\nContent-Type: application/json\r\nContent-Length: {2}\r\n{3}Connection: close\r\n\r\n",
                            status, reason, bodyBytes.Length, extraHeaders);
                        var headerBytes = Encoding.ASCII.GetBytes(header);
                        stream.Write(headerBytes, 0, headerBytes.Length);
                        if (bodyBytes.Length > 0) stream.Write(bodyBytes, 0, bodyBytes.Length);
                        stream.Flush();
                    }
                }
            });

            try
            {
                using (var http = new HttpClient())
                {
                    var auth = new SpotifyAuthService(http, baseUrl + "/authorize", baseUrl + "/api/token");
                    var client = new SpotifyApiClient(http, auth, baseUrl + "/v1");
                    client.SetCredentials("cid_test", new SpotifyTokens
                    {
                        AccessToken = "old_tok",
                        RefreshToken = "rt_1",
                        ExpiresAtUtc = DateTime.UtcNow.AddHours(1)
                    });

                    // 1. Auto 401 refresh on /me
                    var user = client.GetCurrentUserAsync(CancellationToken.None).GetAwaiter().GetResult();
                    Assert(user.DisplayName == "Test User", "User fetch after 401 refresh failed");
                    Assert(client.CurrentTokens.AccessToken == "refreshed_tok", "Token did not refresh");

                    // 2. Auto 429 retry + pagination on /me/tracks
                    var liked = client.GetLikedTracksAsync(null, CancellationToken.None).GetAwaiter().GetResult();
                    Assert(liked.Count == 2 && liked[0].Name == "T1" && liked[1].Name == "T2", "Liked pagination failed");

                    // 3. Batching 45 track URIs -> 2 DELETE /v1/me/library calls (40 + 5)
                    var uris45 = Enumerable.Range(1, 45).Select(i => "spotify:track:id" + i).ToList();
                    client.RemoveLikedTracksAsync(uris45, null, CancellationToken.None).GetAwaiter().GetResult();
                    Assert(libraryDeleteCalls == 2, "Expected 2 batched library DELETE calls, got " + libraryDeleteCalls);

                    // 4. Delete playlist via DELETE /v1/me/library?uris=spotify:playlist:...
                    client.RemovePlaylistsFromLibraryAsync(new[] { "spotify:playlist:pl_old" }, null, CancellationToken.None).GetAwaiter().GetResult();
                    Assert(libraryDeleteCalls == 3, "Expected playlist delete to call /v1/me/library");

                    // 5. Create playlist via POST /v1/me/playlists
                    var created = client.CreatePlaylistAsync("Yeni Liste", "Desc", false, CancellationToken.None).GetAwaiter().GetResult();
                    Assert(created.Id == "pl_new", "Create playlist failed");

                    // 6. Get playlist items (Feb 2026 "item" field)
                    var plItems = client.GetPlaylistItemsAsync("pl_new", null, CancellationToken.None).GetAwaiter().GetResult();
                    Assert(plItems.Count == 1 && plItems[0].Name == "Item 2026", "GetPlaylistItems failed");

                    // 7. Add 105 items -> 2 POST calls (100 + 5)
                    var uris105 = Enumerable.Range(1, 105).Select(i => "spotify:track:add" + i).ToList();
                    client.AddItemsToPlaylistAsync("pl_new", uris105, null, CancellationToken.None).GetAwaiter().GetResult();
                    Assert(playlistAddCalls == 2, "Expected 2 batched add calls, got " + playlistAddCalls);

                    // 8. Remove playlist items with DELETE + JSON body {"items":[{"uri":...}]}
                    client.RemoveItemsFromPlaylistAsync("pl_new", new[] { "spotify:track:9" }, "snap2", null, CancellationToken.None).GetAwaiter().GetResult();
                    Assert(capturedDeleteBody.Contains("\"items\"") && capturedDeleteBody.Contains("spotify:track:9"),
                        "DELETE /items body invalid: " + capturedDeleteBody);

                    // 9. Replace playlist items (105 items -> 1 PUT + 1 POST)
                    client.ReplacePlaylistItemsAsync("pl_new", uris105, null, CancellationToken.None).GetAwaiter().GetResult();
                    Assert(recorded.Any(r => r == "PUT /v1/playlists/pl_new/items"), "Expected PUT /items call");
                    Assert(playlistAddCalls == 3, "Expected extra POST call for remaining 5 items");

                    // 10. Search tracks with limit=10
                    var found = client.SearchTracksAsync("test song", 0, CancellationToken.None).GetAwaiter().GetResult();
                    Assert(found.Count == 1 && found[0].Name == "Found Song", "Search failed");
                    Assert(recorded.Any(r => r.Contains("/v1/search?") && r.Contains("limit=10")), "Search must use limit=10");
                }
            }
            finally
            {
                running = false;
                try { server.Stop(); } catch { }
            }
        }

        private class SimpleHttpReq
        {
            public string Method;
            public string PathAndQuery;
            public string Body;
        }

        private static SimpleHttpReq ReadFullHttpRequest(NetworkStream stream)
        {
            using (var ms = new MemoryStream())
            {
                var buf = new byte[4096];
                int headerEnd = -1;
                int contentLength = 0;

                while (true)
                {
                    int n = stream.Read(buf, 0, buf.Length);
                    if (n <= 0) break;
                    ms.Write(buf, 0, n);

                    var data = ms.ToArray();
                    if (headerEnd < 0)
                    {
                        var ascii = Encoding.ASCII.GetString(data);
                        int idx = ascii.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                        if (idx >= 0)
                        {
                            headerEnd = idx + 4;
                            var headerPart = ascii.Substring(0, idx);
                            var lines = headerPart.Split(new[] { "\r\n" }, StringSplitOptions.None);
                            for (int i = 1; i < lines.Length; i++)
                            {
                                if (lines[i].StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                                {
                                    int.TryParse(lines[i].Substring("Content-Length:".Length).Trim(), out contentLength);
                                }
                            }
                        }
                    }

                    if (headerEnd >= 0 && data.Length >= headerEnd + contentLength)
                    {
                        break;
                    }
                }

                var all = ms.ToArray();
                if (all.Length == 0 || headerEnd < 0) return null;

                var headerStr = Encoding.ASCII.GetString(all, 0, headerEnd - 4);
                var firstLine = headerStr.Split(new[] { "\r\n" }, StringSplitOptions.None)[0];
                var parts = firstLine.Split(' ');
                var body = contentLength > 0 && all.Length >= headerEnd + contentLength
                    ? Encoding.UTF8.GetString(all, headerEnd, contentLength)
                    : "";

                return new SimpleHttpReq
                {
                    Method = parts.Length > 0 ? parts[0] : "",
                    PathAndQuery = parts.Length > 1 ? parts[1] : "",
                    Body = body
                };
            }
        }

        private static void TestLocalizationCompleteness()
        {
            var tr = L.GetTable("tr");
            var en = L.GetTable("en");
            var ru = L.GetTable("ru");

            Assert(tr.Count > 100, "Expected rich TR dictionary");
            Assert(tr.Count == en.Count && tr.Count == ru.Count,
                string.Format("Language table sizes mismatch: tr={0}, en={1}, ru={2}", tr.Count, en.Count, ru.Count));

            foreach (var kv in tr)
            {
                Assert(!string.IsNullOrWhiteSpace(kv.Value), "Empty TR value for " + kv.Key);
                Assert(en.ContainsKey(kv.Key) && !string.IsNullOrWhiteSpace(en[kv.Key]), "Missing/empty EN key: " + kv.Key);
                Assert(ru.ContainsKey(kv.Key) && !string.IsNullOrWhiteSpace(ru[kv.Key]), "Missing/empty RU key: " + kv.Key);
            }

            // Verify model localized properties react to L.SetLanguage
            var pl = new PlaylistItem { Name = "Chill", TrackCount = 12, IsPublic = false };
            L.SetLanguage("en");
            Assert(pl.VisibilityText == "Private", "EN VisibilityText mismatch: " + pl.VisibilityText);
            Assert(pl.DisplayLabel == "Chill (12 tracks)", "EN DisplayLabel mismatch: " + pl.DisplayLabel);

            L.SetLanguage("ru");
            Assert(pl.VisibilityText == "Приватный", "RU VisibilityText mismatch: " + pl.VisibilityText);
            Assert(pl.DisplayLabel == "Chill (12 треков)", "RU DisplayLabel mismatch: " + pl.DisplayLabel);

            L.SetLanguage("tr");
            Assert(pl.VisibilityText == "Gizli", "TR VisibilityText mismatch: " + pl.VisibilityText);
            Assert(pl.DisplayLabel == "Chill (12 şarkı)", "TR DisplayLabel mismatch: " + pl.DisplayLabel);
        }

        private static void TestWpfXamlAndController()
        {
            var asm = Assembly.GetExecutingAssembly();
            Window win;
            using (var stream = asm.GetManifestResourceStream("MainWindow.xaml"))
            {
                Assert(stream != null, "Embedded MainWindow.xaml resource missing");
                win = (Window)XamlReader.Load(stream);
            }
            Assert(win != null, "Failed to parse MainWindow.xaml");

            var controller = new MainWindowController(win);
            Assert(controller != null, "Controller initialization failed");
            Assert(win.Title == "Spotify Playlist Cleaner", "Window title mismatch: " + win.Title);

            var navLiked = win.FindName("NavLiked") as System.Windows.Controls.Button;
            var gridLiked = win.FindName("GridLiked") as System.Windows.Controls.DataGrid;

            controller.SetLanguage("en", false);
            Assert(navLiked.Content.ToString().Contains("Liked Songs"), "EN nav button not updated");
            Assert(gridLiked.Columns[2].Header.ToString() == "Track Name", "EN grid header not updated");

            controller.SetLanguage("ru", false);
            Assert(navLiked.Content.ToString().Contains("Любимые треки"), "RU nav button not updated");
            Assert(gridLiked.Columns[2].Header.ToString() == "Название трека", "RU grid header not updated");

            controller.SetLanguage("tr", false);
            Assert(navLiked.Content.ToString().Contains("Beğenilen Şarkılar"), "TR nav button not updated");
            Assert(gridLiked.Columns[2].Header.ToString() == "Şarkı Adı", "TR grid header not updated");
        }
    }
}
