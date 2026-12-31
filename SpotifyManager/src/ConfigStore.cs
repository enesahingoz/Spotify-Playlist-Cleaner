using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace SpotifyManager
{
    public class ConfigStore
    {
        private readonly string _baseDir;
        private readonly string _configPath;
        private readonly string _backupsDir;
        private readonly JavaScriptSerializer _serializer;

        public ConfigStore(string baseDirOverride)
        {
            if (string.IsNullOrEmpty(baseDirOverride))
            {
                var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                _baseDir = Path.Combine(appData, "SpotifyPlaylistCleaner");
                MigrateLegacyConfigIfNeeded(appData, _baseDir);
            }
            else
            {
                _baseDir = baseDirOverride;
            }

            _configPath = Path.Combine(_baseDir, "config.json");
            _backupsDir = Path.Combine(_baseDir, "backups");
            _serializer = new JavaScriptSerializer();
            _serializer.MaxJsonLength = int.MaxValue;
        }

        private static void MigrateLegacyConfigIfNeeded(string appData, string newBaseDir)
        {
            try
            {
                var newCfg = Path.Combine(newBaseDir, "config.json");
                var oldCfg = Path.Combine(appData, "SpotyClean", "config.json");
                if (!File.Exists(newCfg) && File.Exists(oldCfg))
                {
                    Directory.CreateDirectory(newBaseDir);
                    File.Copy(oldCfg, newCfg, false);
                }
            }
            catch
            {
            }
        }

        public ConfigStore() : this(null)
        {
        }

        public string BackupsDirectory
        {
            get
            {
                Directory.CreateDirectory(_backupsDir);
                return _backupsDir;
            }
        }

        public AppConfig LoadConfig()
        {
            try
            {
                if (!File.Exists(_configPath))
                {
                    return new AppConfig();
                }

                var json = File.ReadAllText(_configPath, Encoding.UTF8);
                var cfg = _serializer.Deserialize<AppConfig>(json);
                return cfg ?? new AppConfig();
            }
            catch
            {
                return new AppConfig();
            }
        }

        public void SaveConfig(AppConfig config)
        {
            Directory.CreateDirectory(_baseDir);
            var json = _serializer.Serialize(config);
            File.WriteAllText(_configPath, json, Encoding.UTF8);
        }

        public string ProtectSecret(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return "";
            var bytes = Encoding.UTF8.GetBytes(plainText);
            var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(protectedBytes);
        }

        public string UnprotectSecret(string protectedBase64)
        {
            if (string.IsNullOrEmpty(protectedBase64)) return "";
            try
            {
                var protectedBytes = Convert.FromBase64String(protectedBase64);
                var bytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                return "";
            }
        }

        public string SaveTracksBackup(string prefix, IEnumerable<TrackItem> tracks, string customFilePath)
        {
            var payload = new List<Dictionary<string, object>>();
            foreach (var t in tracks)
            {
                var item = new Dictionary<string, object>();
                item["position"] = t.Position;
                item["uri"] = t.Uri;
                item["name"] = t.Name;
                item["artists"] = t.Artists;
                item["album"] = t.AlbumName;
                item["duration_ms"] = t.DurationMs;
                item["added_at"] = t.AddedAt;
                item["is_local"] = t.IsLocal;
                payload.Add(item);
            }

            var wrapper = new Dictionary<string, object>();
            wrapper["exported_at"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            wrapper["source"] = prefix;
            wrapper["total"] = payload.Count;
            wrapper["tracks"] = payload;

            string targetPath = customFilePath;
            if (string.IsNullOrEmpty(targetPath))
            {
                Directory.CreateDirectory(_backupsDir);
                var safePrefix = SanitizeFileName(prefix);
                var fileName = string.Format("{0}_{1}.json", safePrefix, DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                targetPath = Path.Combine(_backupsDir, fileName);
            }
            else
            {
                var dir = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
            }

            var rawJson = _serializer.Serialize(wrapper);
            var prettyJson = FormatJson(rawJson);
            File.WriteAllText(targetPath, prettyJson, Encoding.UTF8);
            return targetPath;
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "yedek";
            var invalid = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                var c = name[i];
                bool bad = false;
                for (int j = 0; j < invalid.Length; j++)
                {
                    if (c == invalid[j]) { bad = true; break; }
                }
                sb.Append(bad || char.IsWhiteSpace(c) ? '_' : c);
            }
            var result = sb.ToString().Trim('_');
            return string.IsNullOrEmpty(result) ? "yedek" : result;
        }

        public static string FormatJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return "";
            var sb = new StringBuilder(json.Length * 2);
            bool inQuotes = false;
            int indent = 0;

            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (ch == '"' && (i == 0 || json[i - 1] != '\\'))
                {
                    inQuotes = !inQuotes;
                    sb.Append(ch);
                    continue;
                }

                if (!inQuotes)
                {
                    if (ch == '{' || ch == '[')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        indent++;
                        sb.Append(new string(' ', indent * 2));
                    }
                    else if (ch == '}' || ch == ']')
                    {
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        sb.Append(new string(' ', indent * 2));
                        sb.Append(ch);
                    }
                    else if (ch == ',')
                    {
                        sb.Append(ch);
                        sb.AppendLine();
                        sb.Append(new string(' ', indent * 2));
                    }
                    else if (ch == ':')
                    {
                        sb.Append(": ");
                    }
                    else if (!char.IsWhiteSpace(ch))
                    {
                        sb.Append(ch);
                    }
                }
                else
                {
                    sb.Append(ch);
                }
            }

            return sb.ToString();
        }
    }
}
