using System;
using System.Collections.Generic;

namespace SpotifyManager
{
    public static class L
    {
        public const string AppTitle = "Spotify Playlist Cleaner";
        private static string _currentLang = "tr";

        private static readonly Dictionary<string, Dictionary<string, string>> _tables = BuildTables();

        public static string CurrentLanguage
        {
            get { return _currentLang; }
        }

        public static string[] SupportedLanguages
        {
            get { return new[] { "tr", "en", "ru" }; }
        }

        public static void SetLanguage(string lang)
        {
            if (string.IsNullOrWhiteSpace(lang))
            {
                _currentLang = "tr";
                return;
            }
            var normalized = lang.Trim().ToLowerInvariant();
            if (_tables.ContainsKey(normalized))
            {
                _currentLang = normalized;
            }
            else
            {
                _currentLang = "tr";
            }
        }

        public static string T(string key)
        {
            Dictionary<string, string> table;
            string val;
            if (_tables.TryGetValue(_currentLang, out table) && table.TryGetValue(key, out val))
            {
                return val;
            }
            if (_tables.TryGetValue("en", out table) && table.TryGetValue(key, out val))
            {
                return val;
            }
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        public static Dictionary<string, string> GetTable(string lang)
        {
            Dictionary<string, string> table;
            return _tables.TryGetValue(lang, out table) ? table : new Dictionary<string, string>();
        }

        private static Dictionary<string, Dictionary<string, string>> BuildTables()
        {
            var tr = new Dictionary<string, string>(StringComparer.Ordinal);
            var en = new Dictionary<string, string>(StringComparer.Ordinal);
            var ru = new Dictionary<string, string>(StringComparer.Ordinal);

            Action<string, string, string, string> add = delegate(string k, string vTr, string vEn, string vRu)
            {
                tr[k] = vTr;
                en[k] = vEn;
                ru[k] = vRu;
            };

            // Brand & Sidebar
            add("brand_subtitle", "Kütüphane Yöneticisi", "Library Manager", "Менеджер библиотеки");
            add("sidebar_menu", "MENÜ", "MENU", "МЕНЮ");
            add("sidebar_language", "DİL / LANGUAGE", "LANGUAGE", "ЯЗЫК");
            add("nav_setup", "⚙   Kurulum & Bağlantı", "⚙   Setup & Connect", "⚙   Настройка и вход");
            add("nav_liked", "♥   Beğenilen Şarkılar", "♥   Liked Songs", "♥   Любимые треки");
            add("nav_playlists", "☰   Playlistlerim", "☰   My Playlists", "☰   Мои плейлисты");
            add("nav_editor", "✎   Playlist Düzenleyici", "✎   Playlist Editor", "✎   Редактор плейлиста");
            add("nav_duplicates", "⧉   Tekrarlanan Şarkılar", "⧉   Duplicate Cleaner", "⧉   Поиск дубликатов");
            add("btn_open_backups", "📁  Yedekler Klasörünü Aç", "📁  Open Backups Folder", "📁  Папка резервных копий");
            add("account_disconnected", "Bağlı değil", "Not connected", "Не подключено");
            add("account_connect_hint", "Önce Kurulum sekmesinden bağlan", "Connect from the Setup tab first", "Сначала войдите во вкладке Настройка");
            add("account_plan_prefix", "Plan: {0} • Bağlı", "Plan: {0} • Connected", "Тариф: {0} • Подключено");
            add("account_default_plan", "Spotify Hesabı • Bağlı", "Spotify Account • Connected", "Аккаунт Spotify • Подключено");
            add("btn_logout", "Çıkış Yap", "Log Out", "Выйти");
            add("status_ready", "Hazır.", "Ready.", "Готово.");
            add("btn_cancel", "İptal", "Cancel", "Отмена");

            // Setup View
            add("setup_title", "Kurulum & Spotify Bağlantısı", "Setup & Spotify Connection", "Настройка и подключение Spotify");
            add("setup_subtitle",
                "Spotify Developer Client ID'ni bir kez tanımlayıp güvenli PKCE girişi ile hesabına bağlanabilirsin.",
                "Set up your Spotify Developer Client ID once and sign in securely using OAuth 2.0 PKCE.",
                "Укажите свой Spotify Developer Client ID один раз и войдите безопасно через OAuth 2.0 PKCE.");
            add("setup_cid_title", "Spotify Uygulama Kimliği (Client ID)", "Spotify Application ID (Client ID)", "Идентификатор приложения (Client ID)");
            add("setup_cid_desc",
                "Client Secret gerekmez — uygulama güvenli PKCE OAuth 2.0 kullanır. Oturum bilgin Windows DPAPI ile şifrelenerek saklanır.",
                "No Client Secret required — the app uses secure PKCE OAuth 2.0. Your session is stored encrypted with Windows DPAPI.",
                "Client Secret не требуется — используется безопасный OAuth 2.0 PKCE. Сессия шифруется через Windows DPAPI.");
            add("setup_cid_placeholder", "Spotify Client ID değerini buraya yapıştır...", "Paste your Spotify Client ID here...", "Вставьте ваш Spotify Client ID сюда...");
            add("btn_save", "Kaydet", "Save", "Сохранить");
            add("btn_login", "Spotify ile Giriş Yap", "Sign in with Spotify", "Войти через Spotify");
            add("btn_test_connection", "Bağlantıyı Test Et", "Test Connection", "Проверить соединение");
            add("setup_guide_title", "Adım Adım Client ID Alma Rehberi", "Step-by-Step Client ID Guide", "Пошаговая инструкция по Client ID");
            add("btn_open_dashboard", "🌐  Developer Dashboard'u Aç", "🌐  Open Developer Dashboard", "🌐  Открыть Developer Dashboard");
            add("setup_premium_notice",
                "Önemli Bilgi: Spotify'ın güncel politikası gereği Developer Dashboard'da uygulama oluşturmak için Spotify hesabında aktif Premium aboneliği olması gerekir.",
                "Important: Under Spotify's current policy, an active Spotify Premium subscription is required on your account to create a Developer Dashboard app.",
                "Важно: по текущим правилам Spotify для создания приложения в Developer Dashboard требуется активная подписка Spotify Premium.");
            add("setup_step1",
                "1. Sağ üstteki butonla Spotify Developer Dashboard sayfasını aç ve Spotify hesabınla giriş yap.",
                "1. Click the button on the top-right to open Spotify Developer Dashboard and sign in.",
                "1. Нажмите кнопку справа вверху, чтобы открыть Spotify Developer Dashboard и войти в аккаунт.");
            add("setup_step2",
                "2. Sağ üstten 'Create app' butonuna tıkla. Uygulama adı (ör. Spotify Playlist Cleaner) ve kısa bir açıklama yaz.",
                "2. Click 'Create app'. Enter an app name (e.g. Spotify Playlist Cleaner) and a short description.",
                "2. Нажмите «Create app». Введите название (например, Spotify Playlist Cleaner) и краткое описание.");
            add("setup_step3",
                "3. 'Redirect URIs' alanına tam olarak aşağıdaki adresi ekle (localhost yerine 127.0.0.1 zorunludur):",
                "3. Add the exact address below to 'Redirect URIs' (127.0.0.1 is required instead of localhost):",
                "3. В поле «Redirect URIs» добавьте точно этот адрес (вместо localhost обязательно 127.0.0.1):");
            add("btn_copy", "📋  Kopyala", "📋  Copy", "📋  Копировать");
            add("setup_step4",
                "4. 'Which API/SDKs are you planning to use?' bölümünde 'Web API' seçeneğini işaretle ve Save'e bas.",
                "4. Under 'Which API/SDKs are you planning to use?', check 'Web API' and click Save.",
                "4. В разделе «Which API/SDKs are you planning to use?» отметьте «Web API» и нажмите Save.");
            add("setup_step5",
                "5. Oluşan uygulamanın 'Settings' sayfasındaki 'Client ID' değerini kopyalayıp yukarıdaki kutuya yapıştır, Kaydet ve 'Spotify ile Giriş Yap' butonuna tıkla.",
                "5. Copy the 'Client ID' from your app's 'Settings' page, paste it above, click Save, and click 'Sign in with Spotify'.",
                "5. Скопируйте «Client ID» со страницы «Settings» вашего приложения, вставьте выше, нажмите «Сохранить» и «Войти через Spotify».");
            add("setup_security_title", "Güvenlik & Yedekleme", "Safety & Backups", "Безопасность и резервные копии");
            add("setup_security_1",
                "• Toplu silme ve tekrar temizleme işlemlerinden önce şarkı listen otomatik olarak JSON formatında yedeklenir.",
                "• Before bulk deleting or cleaning duplicates, your track list is automatically backed up to JSON.",
                "• Перед массовым удалением или очисткой дубликатов список треков автоматически сохраняется в JSON.");
            add("setup_security_2",
                "• Güncel 2026 Spotify Web API uç noktaları (/v1/me/library, /v1/me/playlists, /v1/playlists/{id}/items) kullanılır.",
                "• Uses current 2026 Spotify Web API endpoints (/v1/me/library, /v1/me/playlists, /v1/playlists/{id}/items).",
                "• Используются актуальные эндпоинты Spotify Web API 2026 (/v1/me/library, /v1/me/playlists, /v1/playlists/{id}/items).");

            // Liked Songs View
            add("liked_title", "Beğenilen Şarkılar", "Liked Songs", "Любимые треки");
            add("liked_initial_summary", "Şarkıları görmek için 'Beğenilenleri Yükle' butonuna tıkla.", "Click 'Load Liked Songs' to view your saved tracks.", "Нажмите «Загрузить любимые», чтобы увидеть сохранённые треки.");
            add("liked_empty_summary", "Henüz şarkı yüklenmedi veya beğenilen şarkı yok.", "No songs loaded yet or your Liked Songs library is empty.", "Треки ещё не загружены или список любимых треков пуст.");
            add("liked_stats_summary", "Toplam: {0} şarkı  •  Görünen: {1}  •  Seçili: {2}", "Total: {0} tracks  •  Shown: {1}  •  Selected: {2}", "Всего: {0} треков  •  Показано: {1}  •  Выбрано: {2}");
            add("btn_load_liked", "↻  Beğenilenleri Yükle", "↻  Load Liked Songs", "↻  Загрузить любимые");
            add("liked_filter_placeholder", "Şarkı, sanatçı veya albüm adına göre filtrele...", "Filter by track, artist, or album...", "Фильтр по названию, исполнителю или альбому...");
            add("btn_select_visible", "Görünenleri Seç", "Select Visible", "Выбрать видимые");
            add("btn_clear_selection", "Seçimi Kaldır", "Clear Selection", "Снять выбор");
            add("btn_backup_json", "💾  JSON Yedek Al", "💾  Export JSON Backup", "💾  Резервная копия JSON");
            add("btn_transfer_playlist", "➕  Yeni Playliste Aktar", "➕  Transfer to New Playlist", "➕  Перенести в новый плейлист");
            add("btn_delete_selected", "🗑  Seçilenleri Sil", "🗑  Delete Selected", "🗑  Удалить выбранные");
            add("btn_delete_all_liked", "⚠  Tüm Beğenilenleri Sil", "⚠  Delete All Liked Songs", "⚠  Удалить все любимые");

            // Playlists View
            add("playlists_title", "Playlistlerim", "My Playlists", "Мои плейлисты");
            add("playlists_initial_summary", "Playlistlerini yönetmek için 'Yenile' butonuna tıkla.", "Click 'Refresh' to load and manage your playlists.", "Нажмите «Обновить», чтобы загрузить плейлисты.");
            add("playlists_empty_summary", "Henüz playlist yüklenmedi.", "No playlists loaded yet.", "Плейлисты ещё не загружены.");
            add("playlists_stats_summary", "Toplam: {0} playlist  •  Görünen: {1}  •  Seçili: {2}", "Total: {0} playlists  •  Shown: {1}  •  Selected: {2}", "Всего: {0} плейлистов  •  Показано: {1}  •  Выбрано: {2}");
            add("btn_new_playlist", "＋  Yeni Playlist", "＋  New Playlist", "＋  Новый плейлист");
            add("btn_refresh", "↻  Yenile", "↻  Refresh", "↻  Обновить");
            add("playlists_filter_placeholder", "Playlist adı veya sahibine göre filtrele...", "Filter by playlist name or owner...", "Фильтр по названию или владельцу...");
            add("btn_open_editor", "✎  Seçili Playlisti Düzenle", "✎  Edit Selected Playlist", "✎  Редактировать плейлист");
            add("btn_open_dup", "⧉  Çift Şarkıları Tara", "⧉  Scan for Duplicates", "⧉  Найти дубликаты");
            add("btn_delete_playlists", "🗑  Seçili Playlistleri Sil / Takipten Çık", "🗑  Delete / Unfollow Selected Playlists", "🗑  Удалить / отписаться от плейлистов");

            // Editor View
            add("editor_title", "Playlist Düzenleyici", "Playlist Editor", "Редактор плейлиста");
            add("editor_subtitle",
                "Bir playlist seçip içindeki şarkıları silebilir veya Spotify'da arama yaparak yeni şarkılar ekleyebilirsin.",
                "Pick a playlist to remove tracks or search Spotify to add new songs.",
                "Выберите плейлист, чтобы удалить треки или найти и добавить новые из Spotify.");
            add("btn_load_tracks", "↻  Şarkıları Yükle", "↻  Load Tracks", "↻  Загрузить треки");
            add("btn_backup_short", "💾  Yedek Al", "💾  Backup", "💾  Бэкап");
            add("editor_tracks_header", "Playlistteki Şarkılar", "Playlist Tracks", "Треки в плейлисте");
            add("editor_tracks_header_count", "{0} — {1} şarkı", "{0} — {1} tracks", "{0} — {1} треков");
            add("editor_filter_placeholder", "Playlist içinde filtrele...", "Filter tracks in playlist...", "Фильтр треков в плейлисте...");
            add("btn_select_all_short", "Tümünü Seç", "Select All", "Выбрать все");
            add("btn_clear_short", "Temizle", "Clear", "Сбросить");
            add("btn_remove_selected_short", "🗑  Seçilenleri Çıkar", "🗑  Remove Selected", "🗑  Удалить выбранные");
            add("editor_search_header", "Spotify'da Şarkı Ara & Ekle", "Search Spotify & Add Tracks", "Поиск и добавление из Spotify");
            add("editor_search_placeholder", "Spotify'da şarkı veya sanatçı ara...", "Search for a song or artist on Spotify...", "Поиск песни или исполнителя в Spotify...");
            add("btn_search", "🔍  Ara", "🔍  Search", "🔍  Поиск");
            add("btn_add_selected", "＋  Seçilenleri Ekle", "＋  Add Selected", "＋  Добавить выбранные");
            add("btn_search_more", "Daha Fazla (+10)", "Load More (+10)", "Загрузить ещё (+10)");

            // Duplicates View
            add("dup_title", "Tekrarlanan (Çift) Şarkı Temizleyici", "Duplicate Track Cleaner", "Очистка дубликатов треков");
            add("dup_subtitle",
                "Playlistteki tekrarlanan şarkıları bulur, orijinal sırayı ve ilk kopyayı koruyarak sadece fazladan kopyaları temizler.",
                "Finds duplicate tracks in a playlist and removes only extra copies while keeping the first occurrence and original order.",
                "Находит повторяющиеся треки в плейлисте и удаляет только лишние копии, сохраняя первый оригинал и порядок.");
            add("dup_mode_uri", "Aynı Spotify URI (Kesin)", "Same Spotify URI (Exact)", "Тот же Spotify URI (Точно)");
            add("dup_mode_name", "Aynı Şarkı Adı + Sanatçı", "Same Track Name + Artist", "То же название + исполнитель");
            add("btn_dup_scan", "🔍  Tekrarları Tara", "🔍  Scan Duplicates", "🔍  Найти дубликаты");
            add("btn_dup_clean", "✨  Tekrarları Temizle (İlk Kopyayı Koru)", "✨  Clean Duplicates (Keep First Copy)", "✨  Удалить дубликаты (оставить первый)");
            add("dup_initial_summary",
                "Taramak için yukarıdan bir playlist seçip 'Tekrarları Tara' butonuna bas.",
                "Select a playlist above and click 'Scan Duplicates' to start.",
                "Выберите плейлист выше и нажмите «Найти дубликаты».");
            add("dup_initial_note",
                "Temizleme öncesi playlist otomatik olarak JSON dosyasına yedeklenir.",
                "A full JSON backup is saved automatically before removing any duplicates.",
                "Перед очисткой автоматически сохраняется полная резервная копия JSON.");
            add("dup_none_found",
                "Harika! '{0}' içinde ({1} şarkı) hiç tekrar eden şarkı yok.",
                "Great! No duplicates found in '{0}' ({1} tracks).",
                "Отлично! В «{0}» ({1} треков) дубликатов не найдено.");
            add("dup_try_name_mode",
                "Farklı albüm/remaster kopyaları da kontrol etmek için 'Aynı Şarkı Adı + Sanatçı' modunu deneyebilirsin.",
                "Try 'Same Track Name + Artist' mode to also detect remasters or different album releases.",
                "Попробуйте режим «То же название + исполнитель», чтобы найти ремастеры и версии из других альбомов.");
            add("dup_found_summary",
                "'{0}' içinde {1} şarkıdan {2} tekrar eden kopya bulundu (temizlenince {3} benzersiz şarkı kalacak).",
                "Found {2} duplicate copies out of {1} tracks in '{0}' ({3} unique tracks will remain).",
                "В «{0}» найдено {2} дубликатов из {1} треков (останется {3} уникальных).");
            add("dup_local_warning",
                "Uyarı: Playlistte {0} adet yerel dosya (spotify:local) var; Spotify API yerel dosyaları yeniden yazamadığı için yerel dosyalı playlistler otomatik değiştirilmez.",
                "Warning: This playlist has {0} local file(s) (spotify:local). Automatic replacement is disabled to avoid losing local files.",
                "Внимание: в плейлисте есть {0} локальных файлов (spotify:local). Автоочистка отключена, чтобы не потерять локальные файлы.");
            add("dup_clean_ready_note",
                "Temizle dediğinde playlistin tam yedeği otomatik kaydedilir ve orijinal sıralama korunarak fazladan kopyalar silinir.",
                "Clicking Clean automatically saves a backup and removes extra copies while keeping original order.",
                "При очистке автоматически сохранится резервная копия, а лишние копии удалятся с сохранением порядка.");
            add("dup_cleaned_summary",
                "Temizlendi! '{0}' playlistinden {1} tekrar eden kopya kaldırıldı.",
                "Cleaned! Removed {1} duplicate copies from '{0}'.",
                "Очищено! Из плейлиста «{0}» удалено {1} дубликатов.");

            // Column Headers
            add("col_select", "Seç", "Sel", "Выб");
            add("col_index", "#", "#", "#");
            add("col_track_name", "Şarkı Adı", "Track Name", "Название трека");
            add("col_track_short", "Şarkı", "Track", "Трек");
            add("col_artist", "Sanatçı", "Artist", "Исполнитель");
            add("col_album", "Albüm", "Album", "Альбом");
            add("col_duration", "Süre", "Duration", "Длит.");
            add("col_added", "Eklenme", "Added", "Добавлен");
            add("col_playlist_name", "Playlist Adı", "Playlist Name", "Название плейлиста");
            add("col_owner", "Sahip", "Owner", "Владелец");
            add("col_tracks_count", "Şarkı", "Tracks", "Треки");
            add("col_visibility", "Durum", "Visibility", "Доступ");
            add("col_description", "Açıklama", "Description", "Описание");
            add("col_first_pos", "İlk Sıra", "First #", "Ориг. #");
            add("col_dup_pos", "Çift Sıra", "Dup #", "Дубль #");
            add("col_match", "Eşleşme", "Match", "Совпадение");

            // Model Display Labels
            add("vis_collaborative", "Ortak", "Collaborative", "Совместный");
            add("vis_public", "Herkese Açık", "Public", "Публичный");
            add("vis_private", "Gizli", "Private", "Приватный");
            add("playlist_display_label", "{0} ({1} şarkı)", "{0} ({1} tracks)", "{0} ({1} треков)");
            add("dup_reason_uri", "Aynı URI", "Same URI", "Тот же URI");
            add("dup_reason_name", "Aynı İsim + Sanatçı", "Same Name + Artist", "То же название + автор");

            // Dialogs Common
            add("dlg_ok", "Tamam", "OK", "ОК");
            add("dlg_cancel", "Vazgeç", "Cancel", "Отмена");
            add("dlg_create", "Oluştur", "Create", "Создать");
            add("dlg_open_backups", "Yedek Klasörünü Aç", "Open Backups Folder", "Открыть папку бэкапов");
            add("dlg_confirm_keyword", "EVET", "YES", "ДА");
            add("dlg_confirm_type_prompt",
                "Onaylamak için aşağıya büyük harfle '{0}' yaz:",
                "Type '{0}' in uppercase below to confirm:",
                "Введите «{0}» заглавными буквами для подтверждения:");
            add("dlg_playlist_name_label", "Playlist Adı", "Playlist Name", "Название плейлиста");
            add("dlg_playlist_desc_label", "Açıklama (İsteğe bağlı)", "Description (Optional)", "Описание (необязательно)");
            add("dlg_playlist_public_check",
                "Herkese açık playlist (işareti kaldırırsan gizli olur)",
                "Public playlist (uncheck to make it private)",
                "Публичный плейлист (снимите галочку, чтобы сделать приватным)");
            add("dlg_transfer_which", "Hangi şarkılar aktarılsın?", "Which tracks should be transferred?", "Какие треки перенести?");
            add("dlg_transfer_all", "Tüm beğenilen şarkılar ({0} şarkı)", "All liked songs ({0} tracks)", "Все любимые треки ({0})");
            add("dlg_transfer_selected", "Sadece seçili şarkılar ({0} şarkı)", "Only selected tracks ({0} tracks)", "Только выбранные треки ({0})");

            // Status, Messages & Confirmations
            add("msg_copied_redirect", "Redirect URI panoya kopyalandı: {0}", "Redirect URI copied to clipboard: {0}", "Redirect URI скопирован в буфер обмена: {0}");
            add("msg_cid_missing_title", "Eksik Client ID", "Missing Client ID", "Не указан Client ID");
            add("msg_cid_missing_body", "Lütfen Spotify Developer Dashboard'dan aldığın Client ID'yi yapıştır.", "Please paste the Client ID from your Spotify Developer Dashboard.", "Пожалуйста, вставьте Client ID из Spotify Developer Dashboard.");
            add("msg_cid_saved", "Client ID kaydedildi.", "Client ID saved.", "Client ID сохранён.");
            add("msg_connect_required_title", "Bağlantı Gerekli", "Connection Required", "Требуется подключение");
            add("msg_connect_required_body", "Bu işlemi yapabilmek için önce 'Kurulum & Bağlantı' sekmesinden Spotify hesabına giriş yapmalısın.", "Please sign in to Spotify from the 'Setup & Connect' tab first.", "Сначала войдите в Spotify во вкладке «Настройка и вход».");
            add("msg_logged_out", "Oturum kapatıldı.", "Signed out.", "Вы вышли из аккаунта.");
            add("msg_busy_wait", "Devam eden bir işlem var, lütfen bitmesini bekle veya iptal et.", "Another operation is running. Please wait or click Cancel.", "Выполняется другая операция. Подождите или нажмите «Отмена».");
            add("msg_cancelling", "İşlem iptal ediliyor...", "Cancelling operation...", "Отмена операции...");
            add("msg_cancelled", "İşlem iptal edildi.", "Operation cancelled.", "Операция отменена.");
            add("msg_op_error_title", "İşlem Hatası", "Operation Error", "Ошибка операции");
            add("msg_error_status", "Hata: {0}", "Error: {0}", "Ошибка: {0}");
            add("msg_unexpected_error", "Beklenmeyen bir hata oluştu:\n\n{0}", "An unexpected error occurred:\n\n{0}", "Произошла непредвиденная ошибка:\n\n{0}");

            add("status_waiting_login", "Tarayıcıda Spotify girişi bekleniyor...", "Waiting for Spotify sign-in in your browser...", "Ожидание входа в Spotify в браузере...");
            add("status_fetching_profile", "Hesap bilgileri alınıyor...", "Loading account profile...", "Загрузка профиля...");
            add("status_loading_playlists", "Playlistler yükleniyor...", "Loading playlists...", "Загрузка плейлистов...");
            add("status_welcome", "Hoş geldin, {0}! ({1} playlist yüklendi)", "Welcome, {0}! ({1} playlists loaded)", "Добро пожаловать, {0}! (загружено плейлистов: {1})");
            add("status_checking_session", "Spotify oturumu kontrol ediliyor...", "Checking Spotify session...", "Проверка сессии Spotify...");
            add("msg_test_conn_title", "Bağlantı Testi", "Connection Test", "Проверка соединения");
            add("msg_test_need_cid", "Önce Client ID kaydedip Spotify ile giriş yapmalısın.", "Save your Client ID and sign in with Spotify first.", "Сначала сохраните Client ID и войдите через Spotify.");
            add("msg_no_session_title", "Oturum Yok", "No Session", "Нет активной сессии");
            add("msg_no_session_body", "Kayıtlı oturum bulunamadı. 'Spotify ile Giriş Yap' butonunu kullan.", "No saved session found. Click 'Sign in with Spotify'.", "Сохранённая сессия не найдена. Нажмите «Войти через Spotify».");
            add("msg_conn_ok_title", "Bağlantı Başarılı", "Connection Successful", "Подключение успешно");
            add("msg_conn_ok_body",
                "Spotify hesabına başarıyla bağlanıldı.\n\nKullanıcı: {0}\nPlan: {1}\nPlaylist Sayısı: {2}",
                "Successfully connected to your Spotify account.\n\nUser: {0}\nPlan: {1}\nPlaylists: {2}",
                "Подключение к аккаунту Spotify прошло успешно.\n\nПользователь: {0}\nТариф: {1}\nПлейлистов: {2}");
            add("status_connected_brief", "Bağlı: {0} ({1} playlist)", "Connected: {0} ({1} playlists)", "Подключено: {0} (плейлистов: {1})");
            add("plan_unknown", "Bilinmiyor", "Unknown", "Неизвестно");

            // Liked Actions
            add("status_loading_liked", "Beğenilen şarkılar yükleniyor...", "Loading Liked Songs...", "Загрузка любимых треков...");
            add("status_liked_loaded", "Toplam {0} beğenilen şarkı yüklendi.", "Loaded {0} liked songs.", "Загружено любимых треков: {0}.");
            add("msg_no_sel_title", "Seçim Yok", "Nothing Selected", "Ничего не выбрано");
            add("msg_liked_sel_required", "Silmek için en az bir beğenilen şarkı seçmelisin.", "Select at least one liked song to delete.", "Выберите хотя бы один трек для удаления.");
            add("confirm_del_liked_sel_title", "Seçili Şarkıları Sil", "Delete Selected Songs", "Удалить выбранные треки");
            add("confirm_del_liked_sel_body",
                "Seçili {0} şarkı Beğenilen Şarkılar'dan kalıcı olarak kaldırılacak.\n\nDevam etmeden önce otomatik JSON yedeği alınacak.",
                "{0} selected track(s) will be removed from your Liked Songs.\n\nAn automatic JSON backup will be saved first.",
                "Выбранные треки ({0}) будут удалены из Любимых.\n\nПеред удалением автоматически создастся резервная копия JSON.");
            add("confirm_del_sel_btn", "Seçilenleri Sil", "Delete Selected", "Удалить выбранные");
            add("status_deleting_liked_sel", "Seçili beğenilen şarkılar siliniyor...", "Removing selected liked songs...", "Удаление выбранных любимых треков...");
            add("status_liked_deleted", "{0} beğenilen şarkı silindi.", "Removed {0} liked songs.", "Удалено любимых треков: {0}.");
            add("msg_del_done_title", "Silme Tamamlandı", "Deletion Complete", "Удаление завершено");
            add("msg_del_done_body",
                "{0} şarkı beğenilenlerden kaldırıldı.\n\nOtomatik yedek:\n{1}",
                "Removed {0} track(s) from Liked Songs.\n\nAutomatic backup:\n{1}",
                "Из Любимых удалено треков: {0}.\n\nАвтоматическая копия:\n{1}");
            add("msg_list_empty_title", "Liste Boş", "Empty List", "Список пуст");
            add("msg_no_liked_found", "Beğenilen şarkı bulunamadı.", "No liked songs found.", "Любимые треки не найдены.");
            add("msg_no_deletable_title", "Silinecek Şarkı Yok", "No Removable Tracks", "Нет треков для удаления");
            add("msg_no_deletable_body", "Spotify API üzerinden silinebilecek şarkı bulunamadı.", "No tracks eligible for removal via the Spotify API were found.", "Не найдено треков, доступных для удаления через Spotify API.");
            add("confirm_del_all_liked_title", "TÜM Beğenilen Şarkıları Sil", "Delete ALL Liked Songs", "Удалить ВСЕ любимые треки");
            add("confirm_del_all_liked_body",
                "DİKKAT! Toplam {0} beğenilen şarkının TAMAMI kaldırılacak!\n\nİşlemden önce tüm listen otomatik olarak JSON dosyasına yedeklenecek.",
                "WARNING! ALL {0} of your Liked Songs will be removed!\n\nA complete JSON backup will be saved automatically before proceeding.",
                "ВНИМАНИЕ! ВСЕ {0} любимых треков будут удалены!\n\nПеред началом автоматически сохранится полная резервная копия JSON.");
            add("confirm_del_all_btn", "Tümünü Sil", "Delete All", "Удалить все");
            add("status_deleting_all_liked", "Tüm beğenilen şarkılar siliniyor...", "Removing all liked songs...", "Удаление всех любимых треков...");
            add("status_all_liked_deleted", "Toplam {0} beğenilen şarkı temizlendi.", "Cleared all {0} liked songs.", "Очищено любимых треков: {0}.");
            add("msg_clean_done_title", "Temizleme Tamamlandı", "Cleanup Complete", "Очистка завершена");
            add("msg_clean_all_liked_body",
                "Toplam {0} beğenilen şarkı silindi.\n\nTam yedek kaydedildi:\n{1}",
                "Removed {0} liked songs.\n\nFull backup saved to:\n{1}",
                "Удалено любимых треков: {0}.\n\nПолная резервная копия:\n{1}");

            // Transfer Liked -> Playlist
            add("dlg_transfer_title", "Beğenilenleri Yeni Playliste Aktar", "Transfer Liked Songs to New Playlist", "Перенести любимые в новый плейлист");
            add("dlg_transfer_default_name", "Beğenilen Şarkılarım ({0})", "My Liked Songs ({0})", "Мои любимые треки ({0})");
            add("dlg_transfer_default_desc", "Spotify Playlist Cleaner ile oluşturuldu.", "Created with Spotify Playlist Cleaner.", "Создано в Spotify Playlist Cleaner.");
            add("msg_no_transfer_title", "Aktarılacak Şarkı Yok", "No Tracks to Transfer", "Нет треков для переноса");
            add("msg_no_transfer_body", "Aktarılacak uygun Spotify şarkısı bulunamadı.", "No transferable Spotify tracks were found.", "Не найдено подходящих треков Spotify для переноса.");
            add("status_creating_playlist", "Yeni playlist oluşturuluyor...", "Creating new playlist...", "Создание нового плейлиста...");
            add("status_transfer_done", "'{0}' oluşturuldu ve {1} şarkı aktarıldı.", "Created '{0}' and added {1} tracks.", "Плейлист «{0}» создан, добавлено треков: {1}.");
            add("msg_transfer_done_title", "Aktarım Tamamlandı", "Transfer Complete", "Перенос завершён");
            add("msg_transfer_done_body",
                "'{0}' adlı yeni playlist oluşturuldu ve {1} şarkı başarıyla eklendi!",
                "Created new playlist '{0}' and added {1} tracks!",
                "Создан новый плейлист «{0}», успешно добавлено треков: {1}!");

            // Playlists Actions
            add("status_playlists_loaded", "{0} playlist yüklendi.", "Loaded {0} playlists.", "Загружено плейлистов: {0}.");
            add("dlg_create_pl_title", "Yeni Playlist Oluştur", "Create New Playlist", "Создать новый плейлист");
            add("status_pl_created", "Yeni playlist oluşturuldu: {0}", "Created playlist: {0}", "Создан плейлист: {0}");
            add("msg_pl_created_title", "Playlist Oluşturuldu", "Playlist Created", "Плейлист создан");
            add("msg_pl_created_body", "'{0}' başarıyla oluşturuldu!", "'{0}' was created successfully!", "Плейлист «{0}» успешно создан!");
            add("msg_pl_sel_del_required", "Silmek veya takipten çıkmak için en az bir playlist seçmelisin.", "Select at least one playlist to delete or unfollow.", "Выберите хотя бы один плейлист для удаления или отписки.");
            add("msg_pl_and_more", "\n... ve {0} playlist daha", "\n... and {0} more playlist(s)", "\n... и ещё {0} плейлистов");
            add("confirm_del_pl_title", "Playlistleri Sil / Takipten Çık", "Delete / Unfollow Playlists", "Удалить / отписаться от плейлистов");
            add("confirm_del_pl_body",
                "Seçili {0} playlist kütüphanenden kaldırılacak:\n\n• {1}\n\nNot: Kendi oluşturduğun playlistler Spotify kütüphanenden silinir; başkalarına ait playlistler takipten çıkılır.",
                "{0} selected playlist(s) will be removed from your library:\n\n• {1}\n\nNote: Playlists you own are deleted from your library; others are unfollowed.",
                "Выбранные плейлисты ({0}) будут удалены из вашей библиотеки:\n\n• {1}\n\nПримечание: ваши плейлисты удаляются из библиотеки, а от чужих выполняется отписка.");
            add("confirm_remove_btn", "Kaldır", "Remove", "Удалить");
            add("status_removing_playlists", "Playlistler kaldırılıyor...", "Removing playlists...", "Удаление плейлистов...");
            add("status_playlists_removed", "{0} playlist kütüphaneden kaldırıldı.", "Removed {0} playlist(s) from library.", "Удалено плейлистов из библиотеки: {0}.");
            add("msg_done_title", "Tamamlandı", "Done", "Готово");
            add("msg_playlists_removed_body", "{0} playlist kütüphanenden kaldırıldı.", "Removed {0} playlist(s) from your library.", "Из вашей библиотеки удалено плейлистов: {0}.");
            add("msg_pick_pl_title", "Playlist Seç", "Select a Playlist", "Выберите плейлист");
            add("msg_pick_pl_edit", "Düzenlemek için listeden bir playlist seç.", "Select a playlist from the list to edit.", "Выберите плейлист из списка для редактирования.");
            add("msg_pick_pl_dup", "Tekrar taraması için listeden bir playlist seç.", "Select a playlist from the list to scan for duplicates.", "Выберите плейлист из списка для поиска дубликатов.");

            // Editor Actions
            add("msg_pick_pl_top", "Önce üstteki listeden bir playlist seç.", "Select a playlist from the dropdown above first.", "Сначала выберите плейлист в списке выше.");
            add("status_loading_pl_tracks", "'{0}' şarkıları yükleniyor...", "Loading tracks from '{0}'...", "Загрузка треков из «{0}»...");
            add("status_pl_tracks_loaded", "'{0}' içinden {1} şarkı yüklendi.", "Loaded {1} tracks from '{0}'.", "Загружено треков из «{0}»: {1}.");
            add("msg_backup_title", "Yedekleme", "Backup", "Резервная копия");
            add("msg_editor_load_first", "Önce bir playlistin şarkılarını yüklemelisin.", "Load a playlist's tracks first.", "Сначала загрузите треки плейлиста.");
            add("msg_pl_not_loaded_title", "Playlist Yüklü Değil", "Playlist Not Loaded", "Плейлист не загружен");
            add("msg_no_edit_perm_title", "Düzenleme İzni Yok", "No Edit Permission", "Нет прав на редактирование");
            add("msg_no_edit_perm_body", "Bu playlist başka bir kullanıcıya ait (ve ortak değil), bu yüzden içeriğini değiştiremezsin.", "This playlist belongs to another user (and is not collaborative), so you cannot modify it.", "Этот плейлист принадлежит другому пользователю (и не является совместным), его нельзя изменить.");
            add("msg_editor_sel_remove", "Çıkarmak için soldaki listeden en az bir şarkı seç.", "Select at least one track on the left to remove.", "Выберите хотя бы один трек слева для удаления.");
            add("confirm_remove_tracks_title", "Playlistten Şarkı Çıkar", "Remove Tracks from Playlist", "Удалить треки из плейлиста");
            add("confirm_remove_tracks_body", "'{0}' playlistinden seçili {1} şarkı çıkarılacak. Onaylıyor musun?", "Remove {1} selected track(s) from '{0}'?", "Удалить выбранные треки ({1}) из «{0}»?");
            add("confirm_remove_short", "Çıkar", "Remove", "Удалить");
            add("status_removing_pl_tracks", "Şarkılar playlistten çıkarılıyor...", "Removing tracks from playlist...", "Удаление треков из плейлиста...");
            add("status_pl_tracks_removed", "{0} şarkı playlistten çıkarıldı.", "Removed {0} track(s) from playlist.", "Из плейлиста удалено треков: {0}.");
            add("status_enter_search", "Aramak için bir şarkı veya sanatçı adı yaz.", "Enter a song or artist name to search.", "Введите название песни или исполнителя для поиска.");
            add("status_searching", "Spotify'da '{0}' aranıyor...", "Searching Spotify for '{0}'...", "Поиск «{0}» в Spotify...");
            add("status_search_count", "'{0}' için {1} sonuç listeleniyor.", "Showing {1} result(s) for '{0}'.", "Показано результатов для «{0}»: {1}.");
            add("msg_pick_pl_add", "Önce şarkı eklenecek playlisti üstten seç.", "Select a target playlist from the dropdown above first.", "Сначала выберите целевой плейлист сверху.");
            add("msg_no_add_perm_body", "Başka bir kullanıcıya ait (ortak olmayan) playliste şarkı ekleyemezsin.", "You cannot add tracks to another user's non-collaborative playlist.", "Нельзя добавлять треки в чужой несовместный плейлист.");
            add("msg_pick_search_tracks_title", "Şarkı Seç", "Select Tracks", "Выберите треки");
            add("msg_pick_search_tracks_body", "Eklemek için arama sonuçlarından en az bir şarkı işaretle.", "Check at least one track in the search results to add.", "Отметьте хотя бы один трек в результатах поиска.");
            add("status_adding_tracks", "Şarkılar playliste ekleniyor...", "Adding tracks to playlist...", "Добавление треков в плейлист...");
            add("status_tracks_added", "'{0}' playlistine {1} şarkı eklendi.", "Added {1} track(s) to '{0}'.", "В плейлист «{0}» добавлено треков: {1}.");

            // Duplicates Actions
            add("msg_pick_pl_scan", "Önce taranacak playlisti seç.", "Select a playlist to scan first.", "Сначала выберите плейлист для сканирования.");
            add("status_scanning_dup", "'{0}' tekrar eden şarkılar için taranıyor...", "Scanning '{0}' for duplicates...", "Поиск дубликатов в «{0}»...");
            add("status_scan_done", "Tarama bitti: {0} tekrar bulundu.", "Scan finished: {0} duplicate(s) found.", "Сканирование завершено: найдено дубликатов — {0}.");
            add("msg_local_files_title", "Yerel Dosya Uyarısı", "Local Files Warning", "Предупреждение о локальных файлах");
            add("msg_local_files_body", "Bu playlist yerel bilgisayar dosyaları içeriyor. Yerel dosyaları kaybetmemek için otomatik değiştirme devre dışı bırakıldı.", "This playlist contains local files. Automatic replacement is disabled to avoid losing them.", "Плейлист содержит локальные файлы. Автозамена отключена, чтобы их не потерять.");
            add("confirm_clean_dup_title", "Tekrarlanan Şarkıları Temizle", "Clean Duplicate Tracks", "Очистить дубликаты треков");
            add("confirm_clean_dup_body",
                "'{0}' playlistinden {1} adet fazladan kopya temizlenecek ve {2} benzersiz şarkı orijinal sırasıyla korunacak.\n\nÖncesinde playlist otomatik yedeklenecek.",
                "Remove {1} duplicate copy/copies from '{0}' and keep {2} unique tracks in original order?\n\nAn automatic backup will be saved first.",
                "Удалить {1} дубликатов из «{0}» и оставить {2} уникальных треков в исходном порядке?\n\nПеред этим автоматически сохранится резервная копия.");
            add("confirm_clean_btn", "Temizle", "Clean", "Очистить");
            add("status_cleaning_dup", "Tekrarlanan şarkılar temizleniyor...", "Cleaning duplicate tracks...", "Очистка дубликатов...");
            add("status_dup_cleaned", "{0} tekrar eden şarkı temizlendi.", "Removed {0} duplicate track(s).", "Удалено дубликатов: {0}.");
            add("msg_dup_cleaned_body",
                "'{0}' playlistinden {1} fazladan kopya başarıyla kaldırıldı!\n\nOtomatik yedek:\n{2}",
                "Removed {1} duplicate copy/copies from '{0}'!\n\nAutomatic backup:\n{2}",
                "Из плейлиста «{0}» удалено дубликатов: {1}!\n\nАвтоматическая копия:\n{2}");

            // Backup Dialog
            add("msg_backup_empty", "Yedeklenecek şarkı yüklü değil.", "No tracks loaded to back up.", "Нет загруженных треков для резервной копии.");
            add("dlg_save_backup_title", "JSON Yedeğini Kaydet", "Save JSON Backup", "Сохранить резервную копию JSON");
            add("dlg_json_filter", "JSON Dosyası (*.json)|*.json", "JSON File (*.json)|*.json", "Файл JSON (*.json)|*.json");
            add("status_backup_saved", "Yedek kaydedildi: {0}", "Backup saved: {0}", "Резервная копия сохранена: {0}");
            add("msg_backup_saved_title", "Yedek Kaydedildi", "Backup Saved", "Резервная копия сохранена");
            add("msg_backup_saved_body", "{0} şarkı başarıyla yedeklendi:\n{1}", "Backed up {0} tracks to:\n{1}", "Сохранено треков ({0}) в файл:\n{1}");

            // Auth & API Service messages
            add("auth_err_cid", "Önce geçerli bir Spotify Client ID girmelisin.", "Please enter a valid Spotify Client ID first.", "Сначала введите корректный Spotify Client ID.");
            add("auth_err_port", "127.0.0.1:8888 portu dinlenemedi. Başka bir uygulama bu portu kullanıyor olabilir: {0}", "Could not listen on 127.0.0.1:8888. Another app may be using this port: {0}", "Не удалось открыть порт 127.0.0.1:8888. Возможно, он занят другим приложением: {0}");
            add("auth_err_state", "OAuth state doğrulaması başarısız oldu.", "OAuth state verification failed.", "Ошибка проверки OAuth state.");
            add("auth_err_denied", "Spotify yetkilendirmesi iptal edildi veya reddedildi: {0}", "Spotify authorization was cancelled or denied: {0}", "Авторизация Spotify отменена или отклонена: {0}");
            add("auth_err_nocode", "Spotify yetkilendirme kodu alınamadı.", "Could not receive Spotify authorization code.", "Не удалось получить код авторизации Spotify.");
            add("auth_err_token", "Token alınamadı (HTTP {0}): {1}", "Failed to get token (HTTP {0}): {1}", "Не удалось получить токен (HTTP {0}): {1}");
            add("auth_err_refresh", "Oturum yenilenemedi (HTTP {0}): {1}", "Failed to refresh session (HTTP {0}): {1}", "Не удалось обновить сессию (HTTP {0}): {1}");
            add("auth_err_parse", "Spotify token yanıtı çözümlenemedi.", "Failed to parse Spotify token response.", "Не удалось разобрать ответ токена Spotify.");
            add("auth_cb_ok_title", "Giriş Başarılı!", "Sign-in Successful!", "Вход выполнен!");
            add("auth_cb_fail_title", "Giriş Başarısız", "Sign-in Failed", "Ошибка входа");
            add("auth_cb_ok_body",
                "Spotify Playlist Cleaner uygulamasına başarıyla bağlandın. Bu sekmeyi kapatıp uygulamaya dönebilirsin.",
                "You are now connected to Spotify Playlist Cleaner. You can close this tab and return to the app.",
                "Вы успешно подключились к Spotify Playlist Cleaner. Можно закрыть эту вкладку и вернуться в приложение.");
            add("auth_cb_unknown_err", "Bilinmeyen hata", "Unknown error", "Неизвестная ошибка");

            add("api_err_no_session", "Spotify oturumu açık değil. Lütfen önce giriş yap.", "Not signed in to Spotify. Please sign in first.", "Вы не вошли в Spotify. Пожалуйста, выполните вход.");
            add("api_err_http", "Spotify API Hatası (HTTP {0}): {1}", "Spotify API Error (HTTP {0}): {1}", "Ошибка Spotify API (HTTP {0}): {1}");
            add("api_err_empty", "Boş hata yanıtı.", "Empty error response.", "Пустой ответ об ошибке.");
            add("api_prog_liked", "Beğenilen şarkılar yükleniyor ({0}/{1})...", "Loading Liked Songs ({0}/{1})...", "Загрузка любимых треков ({0}/{1})...");
            add("api_prog_rem_liked", "Beğenilen şarkılar siliniyor", "Removing Liked Songs", "Удаление любимых треков");
            add("api_prog_rem_pl", "Playlistler kütüphaneden kaldırılıyor", "Removing playlists from library", "Удаление плейлистов из библиотеки");
            add("api_prog_playlists", "Playlistler yükleniyor ({0}/{1})...", "Loading playlists ({0}/{1})...", "Загрузка плейлистов ({0}/{1})...");
            add("api_prog_pl_items", "Playlist şarkıları yükleniyor ({0}/{1})...", "Loading playlist tracks ({0}/{1})...", "Загрузка треков плейлиста ({0}/{1})...");
            add("api_prog_add_items", "Şarkılar playliste ekleniyor ({0}/{1})...", "Adding tracks to playlist ({0}/{1})...", "Добавление треков в плейлист ({0}/{1})...");
            add("api_prog_rem_items", "Şarkılar playlistten çıkarılıyor ({0}/{1})...", "Removing tracks from playlist ({0}/{1})...", "Удаление треков из плейлиста ({0}/{1})...");
            add("api_prog_update_pl", "Playlist güncelleniyor ({0}/{1})...", "Updating playlist ({0}/{1})...", "Обновление плейлиста ({0}/{1})...");

            var all = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            all["tr"] = tr;
            all["en"] = en;
            all["ru"] = ru;
            return all;
        }
    }
}
