Platform Language Spotify API Languages License

English | Türkçe

A modern, dark-themed Windows desktop application built with C# / WPF to bulk-clean Spotify Liked Songs, create/manage Playlists, search and edit playlist tracks, and remove duplicate songs — with instant Turkish, English, and Russian UI switching and zero external runtime requirements.
Features

    Multi-Language UI (TR / EN / RU): Instant live language switcher in the sidebar (Türkçe, English, Русский) that updates all tabs, menus, dialogs, column headers, and OAuth callback pages. Your choice is saved automatically.
    Built-in Setup Guide & Secure Auth: Step-by-step Spotify Client ID setup wizard right inside the app, one-click Redirect URI copy (http://127.0.0.1:8888/callback), OAuth 2.0 PKCE sign-in (no Client Secret required), zero-admin loopback TcpListener, and encrypted token storage via Windows DPAPI.
    Liked Songs Manager: Live search/filter, selective deletion, confirmed bulk delete (YES / EVET / ДА), JSON backup export, and one-click transfer of selected or all liked songs to a new playlist.
    Playlists Manager: Browse all playlists, create new public/private playlists (POST /v1/me/playlists), and bulk delete or unfollow playlists (DELETE /v1/me/library).
    Playlist Track Editor: View and filter tracks in any playlist, remove selected tracks (DELETE /v1/playlists/{id}/items), search Spotify (GET /v1/search, paginated), and add songs directly (POST /v1/playlists/{id}/items).
    Duplicate Track Cleaner: Detects duplicate songs by either Same Spotify URI (Exact) or Same Track Name + Artist (catches remasters/re-releases), preserves original track order and first occurrence, and creates an automatic JSON backup before modifying the playlist.
    2026 Spotify Web API Compliant: Uses Spotify's current endpoints (/v1/me/library, /v1/me/playlists, /v1/playlists/{id}/items), respects batch limits (40 for library, 100 for playlists, 10 per search page), handles 429 Retry-After rate limiting, and auto-refreshes 401 tokens.

Quick Start
Option 1: Download Release (Recommended)

    Download SpotifyPlaylistCleaner.exe from the Releases page.
    Double-click SpotifyPlaylistCleaner.exe (no Python, Node.js, or extra SDK installation required).
    Follow the built-in Setup & Connect tab inside the app.

Option 2: Build from Source

No Visual Studio or external SDK is required — build.ps1 compiles directly using the built-in Windows .NET Framework compiler (csc.exe):

# Compile SpotifyPlaylistCleaner.exe
.\build.ps1

# Compile and run all automated tests
.\build.ps1 -Test

Spotify Client ID Setup

    Note: Under Spotify's current developer policy, an active Spotify Premium subscription is required on your account to create an app in the Spotify Developer Dashboard.

    Open the Spotify Developer Dashboard and click Create app.
    Add the exact Redirect URI below (127.0.0.1 is required; localhost is rejected by Spotify):

    http://127.0.0.1:8888/callback

    Check Web API and click Save.
    Copy your Client ID from Settings, paste it into the app's Setup & Connect tab, click Save, and click Sign in with Spotify.

Privacy & Data Storage

    Configuration & Encrypted Refresh Token: %APPDATA%\SpotifyPlaylistCleaner\config.json (protected with Windows DPAPI CurrentUser scope)
    Automatic JSON Backups: %APPDATA%\SpotifyPlaylistCleaner\backups\
    All API calls go directly from your PC to Spotify (accounts.spotify.com and api.spotify.com). No third-party servers or telemetry.

Project Structure

├── build.ps1                      # Zero-dependency PowerShell build & test runner
├── LICENSE                        # MIT License
├── README.md
├── src/
│   ├── Localization.cs            # TR / EN / RU translation tables
│   ├── Models.cs                  # Track, Playlist, Duplicate & Config models
│   ├── ConfigStore.cs             # DPAPI config persistence & JSON backup exporter
│   ├── SpotifyAuthService.cs      # OAuth 2.0 PKCE & loopback TcpListener callback
│   ├── SpotifyApiClient.cs        # 2026 Spotify Web API client (batching, 429/401 handling)
│   ├── MainWindow.xaml            # Spotify dark-themed WPF UI
│   ├── MainWindowController.cs    # View logic, async workflows & live language switching
│   ├── Dialogs.cs                 # Dark-themed modal dialogs
│   └── Program.cs                 # Application entry point & TLS 1.2/1.3 setup
└── tests/
    └── SpotifyManagerTests.cs     # Automated unit, mock HTTP integration & WPF XAML tests

Türkçe

Spotify Playlist Cleaner, Spotify hesabındaki Beğenilen Şarkılar'ı toplu temizlemek, Playlist oluşturmak/silmek, playlist içindeki şarkıları arayıp düzenlemek ve tekrarlanan (çift) şarkıları temizlemek için C# / WPF ile geliştirilmiş koyu temalı bir Windows masaüstü uygulamasıdır.
Öne Çıkan Özellikler

    3 Dilli Arayüz (TR / EN / RU): Sol menüden tek tıkla Türkçe, İngilizce veya Rusça arasında anında geçiş yapabilirsin.
    Uygulama İçi Kurulum Rehberi & Güvenli Giriş: Client Secret gerektirmeyen OAuth 2.0 PKCE girişi, yönetici izni istemeyen yerel TcpListener geri çağrısı ve Windows DPAPI şifreli oturum saklama.
    Beğenilen Şarkılar: Canlı filtreleme, seçerek silme, EVET onaylı tümünü silme, otomatik JSON yedekleme ve beğenilenleri tek tıkla yeni bir playliste aktarma.
    Playlistlerim: Yeni playlist oluşturma ve toplu playlist silme / takipten çıkma.
    Playlist Düzenleyici: Seçili playlistten şarkı çıkarma, Spotify'da şarkı arama ve playliste ekleme.
    Tekrarlanan Şarkı Temizleyici: Hem Aynı Spotify URI hem Aynı Şarkı Adı + Sanatçı modunda çift şarkıları bulur, orijinal sırayı ve ilk kopyayı koruyarak fazladan kopyaları temizler.

Kurulum ve Çalıştırma

    Hazır Sürüm: Releases bölümünden SpotifyPlaylistCleaner.exe dosyasını indirip çift tıklaman yeterli (ekstra kurulum gerekmez).
    Kaynak Koddan Derleme:

    # Uygulamayı derle
    .\build.ps1

    # Uygulamayı derle ve tüm otomatik testleri çalıştır
    .\build.ps1 -Test

Yedekler ve Gizlilik

    Ayarlar ve şifreli oturum: %APPDATA%\SpotifyPlaylistCleaner\config.json
    Otomatik JSON yedekleri: %APPDATA%\SpotifyPlaylistCleaner\backups\
    Tüm istekler doğrudan kendi bilgisayarından Spotify API'ye gider; üçüncü parti sunucu kullanılmaz.
