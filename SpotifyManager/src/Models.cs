using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace SpotifyManager
{
    public enum DuplicateMatchMode
    {
        ExactUri = 0,
        NameAndArtist = 1
    }

    public class SpotifyTokens
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
        public string Scope { get; set; }

        public SpotifyTokens()
        {
            AccessToken = "";
            RefreshToken = "";
            Scope = "";
            ExpiresAtUtc = DateTime.MinValue;
        }

        public bool IsValid()
        {
            return !string.IsNullOrEmpty(AccessToken) && DateTime.UtcNow < ExpiresAtUtc.AddSeconds(-30);
        }
    }

    public class AppConfig
    {
        public string ClientId { get; set; }
        public string EncryptedRefreshToken { get; set; }
        public string Language { get; set; }

        public AppConfig()
        {
            ClientId = "";
            EncryptedRefreshToken = "";
            Language = "tr";
        }
    }

    public class SpotifyUser
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
        public string Email { get; set; }
        public string Product { get; set; }

        public SpotifyUser()
        {
            Id = "";
            DisplayName = "";
            Email = "";
            Product = "";
        }
    }

    public class ProgressInfo
    {
        public string Message { get; set; }
        public int Current { get; set; }
        public int Total { get; set; }
        public bool IsIndeterminate { get; set; }

        public ProgressInfo(string message, int current, int total, bool isIndeterminate)
        {
            Message = message;
            Current = current;
            Total = total;
            IsIndeterminate = isIndeterminate;
        }
    }

    public class TrackItem : INotifyPropertyChanged
    {
        private bool _isSelected;

        public int Position { get; set; }
        public string Id { get; set; }
        public string Uri { get; set; }
        public string Name { get; set; }
        public string ArtistsText { get; set; }
        public List<string> Artists { get; set; }
        public string AlbumName { get; set; }
        public int DurationMs { get; set; }
        public string AddedAt { get; set; }
        public bool IsLocal { get; set; }

        public TrackItem()
        {
            Id = "";
            Uri = "";
            Name = "";
            ArtistsText = "";
            Artists = new List<string>();
            AlbumName = "";
            AddedAt = "";
        }

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged("IsSelected");
                }
            }
        }

        public string DurationText
        {
            get
            {
                if (DurationMs <= 0) return "--:--";
                var ts = TimeSpan.FromMilliseconds(DurationMs);
                if (ts.TotalHours >= 1)
                {
                    return string.Format("{0}:{1:D2}:{2:D2}", (int)ts.TotalHours, ts.Minutes, ts.Seconds);
                }
                return string.Format("{0}:{1:D2}", ts.Minutes, ts.Seconds);
            }
        }

        public string AddedAtShort
        {
            get
            {
                if (string.IsNullOrEmpty(AddedAt)) return "-";
                DateTime dt;
                if (DateTime.TryParse(AddedAt, out dt))
                {
                    return dt.ToLocalTime().ToString("yyyy-MM-dd");
                }
                return AddedAt.Length >= 10 ? AddedAt.Substring(0, 10) : AddedAt;
            }
        }

        public string NormalizedKey
        {
            get
            {
                var n = (Name ?? "").Trim().ToLowerInvariant();
                var a = (ArtistsText ?? "").Trim().ToLowerInvariant();
                return n + "||" + a;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            var handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }

    public class PlaylistItem : INotifyPropertyChanged
    {
        private bool _isSelected;

        public string Id { get; set; }
        public string Uri { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string OwnerId { get; set; }
        public string OwnerName { get; set; }
        public int TrackCount { get; set; }
        public bool IsPublic { get; set; }
        public bool IsCollaborative { get; set; }
        public string SnapshotId { get; set; }

        public PlaylistItem()
        {
            Id = "";
            Uri = "";
            Name = "";
            Description = "";
            OwnerId = "";
            OwnerName = "";
            SnapshotId = "";
        }

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged("IsSelected");
                }
            }
        }

        public string VisibilityText
        {
            get
            {
                if (IsCollaborative) return L.T("vis_collaborative");
                return IsPublic ? L.T("vis_public") : L.T("vis_private");
            }
        }

        public string DisplayLabel
        {
            get
            {
                return L.F("playlist_display_label", Name, TrackCount);
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            var handler = PropertyChanged;
            if (handler != null)
            {
                handler(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }

    public class DuplicateEntry
    {
        public int OriginalPosition { get; set; }
        public int DuplicatePosition { get; set; }
        public TrackItem Track { get; set; }
        public DuplicateMatchMode MatchMode { get; set; }
        public string Reason
        {
            get { return MatchMode == DuplicateMatchMode.ExactUri ? L.T("dup_reason_uri") : L.T("dup_reason_name"); }
        }

        public string Name { get { return Track != null ? Track.Name : ""; } }
        public string ArtistsText { get { return Track != null ? Track.ArtistsText : ""; } }
        public string AlbumName { get { return Track != null ? Track.AlbumName : ""; } }
        public string DurationText { get { return Track != null ? Track.DurationText : ""; } }
    }

    public class DuplicateScanResult
    {
        public List<TrackItem> AllItems { get; set; }
        public List<TrackItem> KeptItems { get; set; }
        public List<DuplicateEntry> Duplicates { get; set; }
        public int LocalTrackCount { get; set; }

        public DuplicateScanResult()
        {
            AllItems = new List<TrackItem>();
            KeptItems = new List<TrackItem>();
            Duplicates = new List<DuplicateEntry>();
        }
    }
}
