using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace SpotifyManager
{
    public class MainWindowController
    {
        private readonly Window _window;
        private readonly ConfigStore _configStore;
        private readonly HttpClient _httpClient;
        private readonly SpotifyAuthService _authService;
        private readonly SpotifyApiClient _apiClient;

        private AppConfig _config;
        private SpotifyUser _currentUser;
        private CancellationTokenSource _activeCts;
        private bool _isBusy;
        private bool _suppressLangEvent;

        // Data collections
        private List<TrackItem> _allLikedTracks;
        private ObservableCollection<TrackItem> _visibleLikedTracks;

        private List<PlaylistItem> _allPlaylists;
        private ObservableCollection<PlaylistItem> _visiblePlaylists;
        private ObservableCollection<PlaylistItem> _comboPlaylists;

        private PlaylistItem _activeEditorPlaylist;
        private List<TrackItem> _allEditorTracks;
        private ObservableCollection<TrackItem> _visibleEditorTracks;

        private ObservableCollection<TrackItem> _searchResults;
        private string _lastSearchQuery;
        private int _searchOffset;

        private PlaylistItem _activeDupPlaylist;
        private DuplicateScanResult _lastDupScan;
        private ObservableCollection<DuplicateEntry> _dupEntries;

        // Sidebar & chrome controls
        private TextBlock _txtBrandSubtitle, _lblSidebarMenu, _lblSidebarLang;
        private ComboBox _cmbLanguage;
        private Button _navSetup, _navLiked, _navPlaylists, _navEditor, _navDuplicates;
        private UIElement _viewSetup, _viewLiked, _viewPlaylists, _viewEditor, _viewDuplicates;
        private Ellipse _statusDot;
        private TextBlock _txtAccountName, _txtAccountPlan, _txtStatus;
        private Button _btnLogout, _btnOpenBackups, _btnCancelOp;
        private ProgressBar _progressBar;

        // Setup controls
        private TextBlock _txtSetupTitle, _txtSetupSubtitle, _txtSetupCidTitle, _txtSetupCidDesc;
        private TextBlock _txtSetupGuideTitle, _txtSetupPremiumNotice;
        private TextBlock _txtSetupStep1, _txtSetupStep2, _txtSetupStep3, _txtSetupStep4, _txtSetupStep5;
        private TextBlock _txtSetupSecTitle, _txtSetupSec1, _txtSetupSec2;
        private TextBox _txtClientId, _txtRedirectUri;
        private Button _btnSaveClientId, _btnLogin, _btnRefreshSession, _btnOpenDashboard, _btnCopyRedirect;

        // Liked controls
        private TextBlock _txtLikedTitle, _txtLikedSummary;
        private TextBox _txtLikedFilter;
        private Button _btnLoadLiked, _btnLikedSelectAll, _btnLikedClearSel;
        private Button _btnLikedBackup, _btnLikedToPlaylist, _btnLikedDeleteSelected, _btnLikedDeleteAll;
        private DataGrid _gridLiked;

        // Playlists controls
        private TextBlock _txtPlaylistsTitle, _txtPlaylistsSummary;
        private TextBox _txtPlaylistsFilter;
        private Button _btnCreatePlaylist, _btnLoadPlaylists, _btnPlaylistsSelectAll, _btnPlaylistsClearSel;
        private Button _btnPlaylistOpenEditor, _btnPlaylistOpenDup, _btnPlaylistsDeleteSelected;
        private DataGrid _gridPlaylists;

        // Editor controls
        private TextBlock _txtEditorTitle, _txtEditorSubtitle, _txtEditorTracksHeader, _txtEditorSearchHeader;
        private ComboBox _cmbEditorPlaylist;
        private Button _btnEditorLoadTracks, _btnEditorBackup;
        private TextBox _txtEditorFilter, _txtSearchQuery;
        private Button _btnEditorSelectAll, _btnEditorClearSel, _btnEditorRemoveSelected;
        private Button _btnSearchTracks, _btnSearchAddSelected, _btnSearchMore;
        private DataGrid _gridEditorTracks, _gridSearchResults;

        // Duplicates controls
        private TextBlock _txtDupTitle, _txtDupSubtitle, _txtDupSummary, _txtDupNote;
        private ComboBox _cmbDupPlaylist, _cmbDupMode;
        private Button _btnDupScan, _btnDupClean;
        private DataGrid _gridDuplicates;

        public MainWindowController(Window window)
        {
            _window = window;
            _configStore = new ConfigStore();
            _httpClient = new HttpClient();
            _authService = new SpotifyAuthService(_httpClient);
            _apiClient = new SpotifyApiClient(_httpClient, _authService);
            _apiClient.TokensUpdated += OnTokensUpdated;

            _allLikedTracks = new List<TrackItem>();
            _visibleLikedTracks = new ObservableCollection<TrackItem>();
            _allPlaylists = new List<PlaylistItem>();
            _visiblePlaylists = new ObservableCollection<PlaylistItem>();
            _comboPlaylists = new ObservableCollection<PlaylistItem>();
            _allEditorTracks = new List<TrackItem>();
            _visibleEditorTracks = new ObservableCollection<TrackItem>();
            _searchResults = new ObservableCollection<TrackItem>();
            _dupEntries = new ObservableCollection<DuplicateEntry>();
            _lastSearchQuery = "";

            BindControls();
            WireEvents();
            LoadSavedConfig();
            ApplyLocalization();

            _window.Loaded += OnWindowLoaded;
            _window.Closed += OnWindowClosed;
        }

        private T Find<T>(string name) where T : class
        {
            var obj = _window.FindName(name) as T;
            if (obj == null)
            {
                throw new InvalidOperationException("XAML element not found: " + name);
            }
            return obj;
        }

        private void BindControls()
        {
            _txtBrandSubtitle = Find<TextBlock>("TxtBrandSubtitle");
            _lblSidebarMenu = Find<TextBlock>("LblSidebarMenu");
            _lblSidebarLang = Find<TextBlock>("LblSidebarLang");
            _cmbLanguage = Find<ComboBox>("CmbLanguage");

            _navSetup = Find<Button>("NavSetup");
            _navLiked = Find<Button>("NavLiked");
            _navPlaylists = Find<Button>("NavPlaylists");
            _navEditor = Find<Button>("NavEditor");
            _navDuplicates = Find<Button>("NavDuplicates");

            _viewSetup = Find<UIElement>("ViewSetup");
            _viewLiked = Find<UIElement>("ViewLiked");
            _viewPlaylists = Find<UIElement>("ViewPlaylists");
            _viewEditor = Find<UIElement>("ViewEditor");
            _viewDuplicates = Find<UIElement>("ViewDuplicates");

            _statusDot = Find<Ellipse>("StatusDot");
            _txtAccountName = Find<TextBlock>("TxtAccountName");
            _txtAccountPlan = Find<TextBlock>("TxtAccountPlan");
            _txtStatus = Find<TextBlock>("TxtStatus");
            _btnLogout = Find<Button>("BtnLogout");
            _btnOpenBackups = Find<Button>("BtnOpenBackups");
            _btnCancelOp = Find<Button>("BtnCancelOp");
            _progressBar = Find<ProgressBar>("MainProgressBar");

            _txtSetupTitle = Find<TextBlock>("TxtSetupTitle");
            _txtSetupSubtitle = Find<TextBlock>("TxtSetupSubtitle");
            _txtSetupCidTitle = Find<TextBlock>("TxtSetupCidTitle");
            _txtSetupCidDesc = Find<TextBlock>("TxtSetupCidDesc");
            _txtSetupGuideTitle = Find<TextBlock>("TxtSetupGuideTitle");
            _txtSetupPremiumNotice = Find<TextBlock>("TxtSetupPremiumNotice");
            _txtSetupStep1 = Find<TextBlock>("TxtSetupStep1");
            _txtSetupStep2 = Find<TextBlock>("TxtSetupStep2");
            _txtSetupStep3 = Find<TextBlock>("TxtSetupStep3");
            _txtSetupStep4 = Find<TextBlock>("TxtSetupStep4");
            _txtSetupStep5 = Find<TextBlock>("TxtSetupStep5");
            _txtSetupSecTitle = Find<TextBlock>("TxtSetupSecTitle");
            _txtSetupSec1 = Find<TextBlock>("TxtSetupSec1");
            _txtSetupSec2 = Find<TextBlock>("TxtSetupSec2");
            _txtClientId = Find<TextBox>("TxtClientId");
            _txtRedirectUri = Find<TextBox>("TxtRedirectUri");
            _btnSaveClientId = Find<Button>("BtnSaveClientId");
            _btnLogin = Find<Button>("BtnLogin");
            _btnRefreshSession = Find<Button>("BtnRefreshSession");
            _btnOpenDashboard = Find<Button>("BtnOpenDashboard");
            _btnCopyRedirect = Find<Button>("BtnCopyRedirect");

            _txtLikedTitle = Find<TextBlock>("TxtLikedTitle");
            _txtLikedSummary = Find<TextBlock>("TxtLikedSummary");
            _txtLikedFilter = Find<TextBox>("TxtLikedFilter");
            _btnLoadLiked = Find<Button>("BtnLoadLiked");
            _btnLikedSelectAll = Find<Button>("BtnLikedSelectAll");
            _btnLikedClearSel = Find<Button>("BtnLikedClearSel");
            _btnLikedBackup = Find<Button>("BtnLikedBackup");
            _btnLikedToPlaylist = Find<Button>("BtnLikedToPlaylist");
            _btnLikedDeleteSelected = Find<Button>("BtnLikedDeleteSelected");
            _btnLikedDeleteAll = Find<Button>("BtnLikedDeleteAll");
            _gridLiked = Find<DataGrid>("GridLiked");
            _gridLiked.ItemsSource = _visibleLikedTracks;

            _txtPlaylistsTitle = Find<TextBlock>("TxtPlaylistsTitle");
            _txtPlaylistsSummary = Find<TextBlock>("TxtPlaylistsSummary");
            _txtPlaylistsFilter = Find<TextBox>("TxtPlaylistsFilter");
            _btnCreatePlaylist = Find<Button>("BtnCreatePlaylist");
            _btnLoadPlaylists = Find<Button>("BtnLoadPlaylists");
            _btnPlaylistsSelectAll = Find<Button>("BtnPlaylistsSelectAll");
            _btnPlaylistsClearSel = Find<Button>("BtnPlaylistsClearSel");
            _btnPlaylistOpenEditor = Find<Button>("BtnPlaylistOpenEditor");
            _btnPlaylistOpenDup = Find<Button>("BtnPlaylistOpenDup");
            _btnPlaylistsDeleteSelected = Find<Button>("BtnPlaylistsDeleteSelected");
            _gridPlaylists = Find<DataGrid>("GridPlaylists");
            _gridPlaylists.ItemsSource = _visiblePlaylists;

            _txtEditorTitle = Find<TextBlock>("TxtEditorTitle");
            _txtEditorSubtitle = Find<TextBlock>("TxtEditorSubtitle");
            _txtEditorTracksHeader = Find<TextBlock>("TxtEditorTracksHeader");
            _txtEditorSearchHeader = Find<TextBlock>("TxtEditorSearchHeader");
            _cmbEditorPlaylist = Find<ComboBox>("CmbEditorPlaylist");
            _cmbEditorPlaylist.ItemsSource = _comboPlaylists;
            _btnEditorLoadTracks = Find<Button>("BtnEditorLoadTracks");
            _btnEditorBackup = Find<Button>("BtnEditorBackup");
            _txtEditorFilter = Find<TextBox>("TxtEditorFilter");
            _txtSearchQuery = Find<TextBox>("TxtSearchQuery");
            _btnEditorSelectAll = Find<Button>("BtnEditorSelectAll");
            _btnEditorClearSel = Find<Button>("BtnEditorClearSel");
            _btnEditorRemoveSelected = Find<Button>("BtnEditorRemoveSelected");
            _btnSearchTracks = Find<Button>("BtnSearchTracks");
            _btnSearchAddSelected = Find<Button>("BtnSearchAddSelected");
            _btnSearchMore = Find<Button>("BtnSearchMore");
            _gridEditorTracks = Find<DataGrid>("GridEditorTracks");
            _gridEditorTracks.ItemsSource = _visibleEditorTracks;
            _gridSearchResults = Find<DataGrid>("GridSearchResults");
            _gridSearchResults.ItemsSource = _searchResults;

            _txtDupTitle = Find<TextBlock>("TxtDupTitle");
            _txtDupSubtitle = Find<TextBlock>("TxtDupSubtitle");
            _txtDupSummary = Find<TextBlock>("TxtDupSummary");
            _txtDupNote = Find<TextBlock>("TxtDupNote");
            _cmbDupPlaylist = Find<ComboBox>("CmbDupPlaylist");
            _cmbDupPlaylist.ItemsSource = _comboPlaylists;
            _cmbDupMode = Find<ComboBox>("CmbDupMode");
            _btnDupScan = Find<Button>("BtnDupScan");
            _btnDupClean = Find<Button>("BtnDupClean");
            _gridDuplicates = Find<DataGrid>("GridDuplicates");
            _gridDuplicates.ItemsSource = _dupEntries;
        }

        private void WireEvents()
        {
            _cmbLanguage.SelectionChanged += OnLanguageSelectionChanged;

            _navSetup.Click += delegate { SwitchView("Setup"); };
            _navLiked.Click += delegate { SwitchView("Liked"); };
            _navPlaylists.Click += delegate { SwitchView("Playlists"); };
            _navEditor.Click += delegate { SwitchView("Editor"); };
            _navDuplicates.Click += delegate { SwitchView("Duplicates"); };

            _btnOpenBackups.Click += delegate
            {
                try { Process.Start("explorer.exe", _configStore.BackupsDirectory); } catch { }
            };
            _btnLogout.Click += delegate { Logout(); };
            _btnCancelOp.Click += delegate
            {
                if (_activeCts != null)
                {
                    _activeCts.Cancel();
                    SetStatus(L.T("msg_cancelling"));
                }
            };

            // Setup tab
            _btnOpenDashboard.Click += delegate
            {
                try
                {
                    Process.Start(new ProcessStartInfo { FileName = "https://developer.spotify.com/dashboard", UseShellExecute = true });
                }
                catch { }
            };
            _btnCopyRedirect.Click += delegate
            {
                Clipboard.SetText(SpotifyAuthService.RedirectUri);
                SetStatus(L.F("msg_copied_redirect", SpotifyAuthService.RedirectUri));
            };
            _btnSaveClientId.Click += delegate { SaveClientIdFromUi(true); };
            _btnLogin.Click += async delegate { await LoginInteractiveAsync(); };
            _btnRefreshSession.Click += async delegate { await RestoreOrTestSessionAsync(true); };

            // Liked songs tab
            _btnLoadLiked.Click += async delegate { await LoadLikedTracksAsync(); };
            _txtLikedFilter.TextChanged += delegate { ApplyLikedFilter(); };
            _btnLikedSelectAll.Click += delegate { SetSelection(_visibleLikedTracks, true); UpdateLikedSummary(); };
            _btnLikedClearSel.Click += delegate { SetSelection(_allLikedTracks, false); UpdateLikedSummary(); };
            _btnLikedBackup.Click += delegate { BackupTracksInteractive("liked_songs", _allLikedTracks); };
            _btnLikedToPlaylist.Click += async delegate { await TransferLikedToPlaylistAsync(); };
            _btnLikedDeleteSelected.Click += async delegate { await DeleteSelectedLikedTracksAsync(); };
            _btnLikedDeleteAll.Click += async delegate { await DeleteAllLikedTracksAsync(); };

            // Playlists tab
            _btnLoadPlaylists.Click += async delegate { await LoadPlaylistsAsync(); };
            _txtPlaylistsFilter.TextChanged += delegate { ApplyPlaylistsFilter(); };
            _btnPlaylistsSelectAll.Click += delegate { SetPlaylistSelection(_visiblePlaylists, true); UpdatePlaylistsSummary(); };
            _btnPlaylistsClearSel.Click += delegate { SetPlaylistSelection(_allPlaylists, false); UpdatePlaylistsSummary(); };
            _btnCreatePlaylist.Click += async delegate { await CreatePlaylistInteractiveAsync(); };
            _btnPlaylistOpenEditor.Click += async delegate { await OpenSelectedPlaylistInEditorAsync(); };
            _btnPlaylistOpenDup.Click += async delegate { await OpenSelectedPlaylistInDuplicatesAsync(); };
            _btnPlaylistsDeleteSelected.Click += async delegate { await DeleteSelectedPlaylistsAsync(); };

            // Editor tab
            _btnEditorLoadTracks.Click += async delegate { await LoadEditorTracksAsync(); };
            _btnEditorBackup.Click += delegate
            {
                if (_activeEditorPlaylist == null || _allEditorTracks.Count == 0)
                {
                    DarkDialogs.ShowMessage(_window, L.T("msg_backup_title"), L.T("msg_editor_load_first"), false, null);
                    return;
                }
                BackupTracksInteractive("playlist_" + _activeEditorPlaylist.Name, _allEditorTracks);
            };
            _txtEditorFilter.TextChanged += delegate { ApplyEditorFilter(); };
            _btnEditorSelectAll.Click += delegate { SetSelection(_visibleEditorTracks, true); };
            _btnEditorClearSel.Click += delegate { SetSelection(_allEditorTracks, false); };
            _btnEditorRemoveSelected.Click += async delegate { await RemoveSelectedEditorTracksAsync(); };

            _btnSearchTracks.Click += async delegate { await SearchTracksAsync(false); };
            _txtSearchQuery.KeyDown += async delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    await SearchTracksAsync(false);
                }
            };
            _btnSearchMore.Click += async delegate { await SearchTracksAsync(true); };
            _btnSearchAddSelected.Click += async delegate { await AddSelectedSearchTracksAsync(); };

            // Duplicates tab
            _btnDupScan.Click += async delegate { await ScanDuplicatesAsync(); };
            _btnDupClean.Click += async delegate { await CleanDuplicatesAsync(); };
        }

        private void LoadSavedConfig()
        {
            _config = _configStore.LoadConfig();
            _txtClientId.Text = _config.ClientId ?? "";
            _txtRedirectUri.Text = SpotifyAuthService.RedirectUri;

            var lang = string.IsNullOrWhiteSpace(_config.Language) ? "tr" : _config.Language.Trim().ToLowerInvariant();
            L.SetLanguage(lang);
            SyncLanguageCombo(L.CurrentLanguage);
        }

        private void SyncLanguageCombo(string lang)
        {
            _suppressLangEvent = true;
            try
            {
                for (int i = 0; i < _cmbLanguage.Items.Count; i++)
                {
                    var item = _cmbLanguage.Items[i] as ComboBoxItem;
                    if (item != null && string.Equals(item.Tag as string, lang, StringComparison.OrdinalIgnoreCase))
                    {
                        _cmbLanguage.SelectedIndex = i;
                        return;
                    }
                }
                _cmbLanguage.SelectedIndex = 0;
            }
            finally
            {
                _suppressLangEvent = false;
            }
        }

        private void OnLanguageSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressLangEvent) return;
            var item = _cmbLanguage.SelectedItem as ComboBoxItem;
            var lang = item != null ? (item.Tag as string) : "tr";
            SetLanguage(lang, true);
        }

        public void SetLanguage(string lang, bool persist)
        {
            L.SetLanguage(lang);
            SyncLanguageCombo(L.CurrentLanguage);

            if (persist && _config != null)
            {
                _config.Language = L.CurrentLanguage;
                _configStore.SaveConfig(_config);
            }

            ApplyLocalization();
        }

        public void ApplyLocalization()
        {
            _window.Title = L.AppTitle;

            // Sidebar
            _txtBrandSubtitle.Text = L.T("brand_subtitle");
            _lblSidebarMenu.Text = L.T("sidebar_menu");
            _lblSidebarLang.Text = L.T("sidebar_language");
            _navSetup.Content = L.T("nav_setup");
            _navLiked.Content = L.T("nav_liked");
            _navPlaylists.Content = L.T("nav_playlists");
            _navEditor.Content = L.T("nav_editor");
            _navDuplicates.Content = L.T("nav_duplicates");
            _btnOpenBackups.Content = L.T("btn_open_backups");
            _btnLogout.Content = L.T("btn_logout");
            _btnCancelOp.Content = L.T("btn_cancel");
            if (!_isBusy)
            {
                _txtStatus.Text = L.T("status_ready");
            }
            UpdateAccountCard();

            // Setup view
            _txtSetupTitle.Text = L.T("setup_title");
            _txtSetupSubtitle.Text = L.T("setup_subtitle");
            _txtSetupCidTitle.Text = L.T("setup_cid_title");
            _txtSetupCidDesc.Text = L.T("setup_cid_desc");
            _txtClientId.Tag = L.T("setup_cid_placeholder");
            _btnSaveClientId.Content = L.T("btn_save");
            _btnLogin.Content = L.T("btn_login");
            _btnRefreshSession.Content = L.T("btn_test_connection");
            _txtSetupGuideTitle.Text = L.T("setup_guide_title");
            _btnOpenDashboard.Content = L.T("btn_open_dashboard");
            _txtSetupPremiumNotice.Text = L.T("setup_premium_notice");
            _txtSetupStep1.Text = L.T("setup_step1");
            _txtSetupStep2.Text = L.T("setup_step2");
            _txtSetupStep3.Text = L.T("setup_step3");
            _btnCopyRedirect.Content = L.T("btn_copy");
            _txtSetupStep4.Text = L.T("setup_step4");
            _txtSetupStep5.Text = L.T("setup_step5");
            _txtSetupSecTitle.Text = L.T("setup_security_title");
            _txtSetupSec1.Text = L.T("setup_security_1");
            _txtSetupSec2.Text = L.T("setup_security_2");

            // Liked view
            _txtLikedTitle.Text = L.T("liked_title");
            _btnLoadLiked.Content = L.T("btn_load_liked");
            _txtLikedFilter.Tag = L.T("liked_filter_placeholder");
            _btnLikedSelectAll.Content = L.T("btn_select_visible");
            _btnLikedClearSel.Content = L.T("btn_clear_selection");
            _btnLikedBackup.Content = L.T("btn_backup_json");
            _btnLikedToPlaylist.Content = L.T("btn_transfer_playlist");
            _btnLikedDeleteSelected.Content = L.T("btn_delete_selected");
            _btnLikedDeleteAll.Content = L.T("btn_delete_all_liked");
            _gridLiked.Columns[0].Header = L.T("col_select");
            _gridLiked.Columns[1].Header = L.T("col_index");
            _gridLiked.Columns[2].Header = L.T("col_track_name");
            _gridLiked.Columns[3].Header = L.T("col_artist");
            _gridLiked.Columns[4].Header = L.T("col_album");
            _gridLiked.Columns[5].Header = L.T("col_duration");
            _gridLiked.Columns[6].Header = L.T("col_added");
            UpdateLikedSummary();

            // Playlists view
            _txtPlaylistsTitle.Text = L.T("playlists_title");
            _btnCreatePlaylist.Content = L.T("btn_new_playlist");
            _btnLoadPlaylists.Content = L.T("btn_refresh");
            _txtPlaylistsFilter.Tag = L.T("playlists_filter_placeholder");
            _btnPlaylistsSelectAll.Content = L.T("btn_select_visible");
            _btnPlaylistsClearSel.Content = L.T("btn_clear_selection");
            _btnPlaylistOpenEditor.Content = L.T("btn_open_editor");
            _btnPlaylistOpenDup.Content = L.T("btn_open_dup");
            _btnPlaylistsDeleteSelected.Content = L.T("btn_delete_playlists");
            _gridPlaylists.Columns[0].Header = L.T("col_select");
            _gridPlaylists.Columns[1].Header = L.T("col_playlist_name");
            _gridPlaylists.Columns[2].Header = L.T("col_owner");
            _gridPlaylists.Columns[3].Header = L.T("col_tracks_count");
            _gridPlaylists.Columns[4].Header = L.T("col_visibility");
            _gridPlaylists.Columns[5].Header = L.T("col_description");
            _gridPlaylists.Items.Refresh();
            UpdatePlaylistsSummary();

            // Editor view
            _txtEditorTitle.Text = L.T("editor_title");
            _txtEditorSubtitle.Text = L.T("editor_subtitle");
            _btnEditorLoadTracks.Content = L.T("btn_load_tracks");
            _btnEditorBackup.Content = L.T("btn_backup_short");
            _txtEditorTracksHeader.Text = _activeEditorPlaylist != null
                ? L.F("editor_tracks_header_count", _activeEditorPlaylist.Name, _allEditorTracks.Count)
                : L.T("editor_tracks_header");
            _txtEditorFilter.Tag = L.T("editor_filter_placeholder");
            _btnEditorSelectAll.Content = L.T("btn_select_all_short");
            _btnEditorClearSel.Content = L.T("btn_clear_short");
            _btnEditorRemoveSelected.Content = L.T("btn_remove_selected_short");
            _txtEditorSearchHeader.Text = L.T("editor_search_header");
            _txtSearchQuery.Tag = L.T("editor_search_placeholder");
            _btnSearchTracks.Content = L.T("btn_search");
            _btnSearchAddSelected.Content = L.T("btn_add_selected");
            _btnSearchMore.Content = L.T("btn_search_more");
            _gridEditorTracks.Columns[0].Header = L.T("col_select");
            _gridEditorTracks.Columns[1].Header = L.T("col_index");
            _gridEditorTracks.Columns[2].Header = L.T("col_track_short");
            _gridEditorTracks.Columns[3].Header = L.T("col_artist");
            _gridEditorTracks.Columns[4].Header = L.T("col_duration");
            _gridSearchResults.Columns[0].Header = L.T("col_select");
            _gridSearchResults.Columns[1].Header = L.T("col_track_short");
            _gridSearchResults.Columns[2].Header = L.T("col_artist");
            _gridSearchResults.Columns[3].Header = L.T("col_duration");

            // Duplicates view
            _txtDupTitle.Text = L.T("dup_title");
            _txtDupSubtitle.Text = L.T("dup_subtitle");
            int savedDupMode = _cmbDupMode.SelectedIndex;
            if (_cmbDupMode.Items.Count >= 2)
            {
                ((ComboBoxItem)_cmbDupMode.Items[0]).Content = L.T("dup_mode_uri");
                ((ComboBoxItem)_cmbDupMode.Items[1]).Content = L.T("dup_mode_name");
                _cmbDupMode.SelectedIndex = -1;
                _cmbDupMode.SelectedIndex = savedDupMode >= 0 ? savedDupMode : 0;
            }
            _btnDupScan.Content = L.T("btn_dup_scan");
            _btnDupClean.Content = L.T("btn_dup_clean");
            _gridDuplicates.Columns[0].Header = L.T("col_first_pos");
            _gridDuplicates.Columns[1].Header = L.T("col_dup_pos");
            _gridDuplicates.Columns[2].Header = L.T("col_track_name");
            _gridDuplicates.Columns[3].Header = L.T("col_artist");
            _gridDuplicates.Columns[4].Header = L.T("col_album");
            _gridDuplicates.Columns[5].Header = L.T("col_match");
            _gridDuplicates.Items.Refresh();
            UpdateDuplicateSummaryBanner();

            // Refresh playlist dropdown labels ("(N tracks)")
            RefreshPlaylistComboDisplay(_cmbEditorPlaylist);
            RefreshPlaylistComboDisplay(_cmbDupPlaylist);
        }

        private static void RefreshPlaylistComboDisplay(ComboBox combo)
        {
            var sel = combo.SelectedItem;
            combo.Items.Refresh();
            combo.SelectedItem = null;
            combo.SelectedItem = sel;
        }

        private void UpdateDuplicateSummaryBanner()
        {
            if (_lastDupScan == null || _activeDupPlaylist == null)
            {
                _txtDupSummary.Text = L.T("dup_initial_summary");
                _txtDupNote.Text = L.T("dup_initial_note");
                return;
            }

            if (_lastDupScan.Duplicates.Count == 0)
            {
                _txtDupSummary.Text = L.F("dup_none_found", _activeDupPlaylist.Name, _lastDupScan.AllItems.Count);
                _txtDupNote.Text = L.T("dup_try_name_mode");
            }
            else
            {
                _txtDupSummary.Text = L.F("dup_found_summary",
                    _activeDupPlaylist.Name,
                    _lastDupScan.AllItems.Count,
                    _lastDupScan.Duplicates.Count,
                    _lastDupScan.KeptItems.Count);
                _txtDupNote.Text = _lastDupScan.LocalTrackCount > 0
                    ? L.F("dup_local_warning", _lastDupScan.LocalTrackCount)
                    : L.T("dup_clean_ready_note");
            }
        }

        private async void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(_config.ClientId) && !string.IsNullOrWhiteSpace(_config.EncryptedRefreshToken))
            {
                await RestoreOrTestSessionAsync(false);
            }
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            if (_activeCts != null)
            {
                try { _activeCts.Cancel(); } catch { }
            }
            _httpClient.Dispose();
        }

        private void OnTokensUpdated(SpotifyTokens tokens)
        {
            if (tokens != null && !string.IsNullOrEmpty(tokens.RefreshToken))
            {
                _config.EncryptedRefreshToken = _configStore.ProtectSecret(tokens.RefreshToken);
                _configStore.SaveConfig(_config);
            }
        }

        private void SwitchView(string name)
        {
            _viewSetup.Visibility = name == "Setup" ? Visibility.Visible : Visibility.Collapsed;
            _viewLiked.Visibility = name == "Liked" ? Visibility.Visible : Visibility.Collapsed;
            _viewPlaylists.Visibility = name == "Playlists" ? Visibility.Visible : Visibility.Collapsed;
            _viewEditor.Visibility = name == "Editor" ? Visibility.Visible : Visibility.Collapsed;
            _viewDuplicates.Visibility = name == "Duplicates" ? Visibility.Visible : Visibility.Collapsed;

            _navSetup.Tag = name == "Setup" ? "Active" : null;
            _navLiked.Tag = name == "Liked" ? "Active" : null;
            _navPlaylists.Tag = name == "Playlists" ? "Active" : null;
            _navEditor.Tag = name == "Editor" ? "Active" : null;
            _navDuplicates.Tag = name == "Duplicates" ? "Active" : null;
        }

        private bool SaveClientIdFromUi(bool notifyUser)
        {
            var id = (_txtClientId.Text ?? "").Trim();
            if (string.IsNullOrEmpty(id))
            {
                if (notifyUser)
                {
                    DarkDialogs.ShowMessage(_window, L.T("msg_cid_missing_title"), L.T("msg_cid_missing_body"), true, null);
                }
                return false;
            }

            if (!string.Equals(_config.ClientId, id, StringComparison.Ordinal))
            {
                _config.ClientId = id;
                _config.EncryptedRefreshToken = "";
            }
            _configStore.SaveConfig(_config);

            if (notifyUser)
            {
                SetStatus(L.T("msg_cid_saved"));
            }
            return true;
        }

        private bool EnsureConnected()
        {
            if (!_apiClient.HasSession)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_connect_required_title"), L.T("msg_connect_required_body"), true, null);
                SwitchView("Setup");
                return false;
            }
            return true;
        }

        private void UpdateAccountCard()
        {
            if (_currentUser != null && _apiClient.HasSession)
            {
                _statusDot.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1DB954"));
                _txtAccountName.Text = _currentUser.DisplayName;
                _txtAccountPlan.Text = string.IsNullOrEmpty(_currentUser.Product)
                    ? L.T("account_default_plan")
                    : L.F("account_plan_prefix", _currentUser.Product.ToUpperInvariant());
                _btnLogout.Visibility = Visibility.Visible;
            }
            else
            {
                _statusDot.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7A7A7A"));
                _txtAccountName.Text = L.T("account_disconnected");
                _txtAccountPlan.Text = L.T("account_connect_hint");
                _btnLogout.Visibility = Visibility.Collapsed;
            }
        }

        private void Logout()
        {
            _currentUser = null;
            _apiClient.SetCredentials(_config.ClientId, null);
            _config.EncryptedRefreshToken = "";
            _configStore.SaveConfig(_config);

            _allLikedTracks.Clear();
            _visibleLikedTracks.Clear();
            _allPlaylists.Clear();
            _visiblePlaylists.Clear();
            _comboPlaylists.Clear();
            _allEditorTracks.Clear();
            _visibleEditorTracks.Clear();
            _activeEditorPlaylist = null;
            _searchResults.Clear();
            _dupEntries.Clear();
            _activeDupPlaylist = null;
            _lastDupScan = null;
            _btnDupClean.IsEnabled = false;

            UpdateAccountCard();
            UpdateLikedSummary();
            UpdatePlaylistsSummary();
            UpdateDuplicateSummaryBanner();
            _txtEditorTracksHeader.Text = L.T("editor_tracks_header");
            SetStatus(L.T("msg_logged_out"));
            SwitchView("Setup");
        }

        private async Task RunBusyAsync(string startMessage, Func<IProgress<ProgressInfo>, CancellationToken, Task> action)
        {
            if (_isBusy)
            {
                SetStatus(L.T("msg_busy_wait"));
                return;
            }

            _isBusy = true;
            _activeCts = new CancellationTokenSource();
            SetStatus(startMessage);
            _progressBar.Visibility = Visibility.Visible;
            _progressBar.IsIndeterminate = true;
            _btnCancelOp.Visibility = Visibility.Visible;

            var progress = new Progress<ProgressInfo>(delegate(ProgressInfo info)
            {
                if (info == null) return;
                SetStatus(info.Message);
                _progressBar.IsIndeterminate = info.IsIndeterminate;
                if (!info.IsIndeterminate && info.Total > 0)
                {
                    _progressBar.Maximum = info.Total;
                    _progressBar.Value = Math.Min(info.Current, info.Total);
                }
            });

            try
            {
                await action(progress, _activeCts.Token);
            }
            catch (OperationCanceledException)
            {
                SetStatus(L.T("msg_cancelled"));
            }
            catch (Exception ex)
            {
                SetStatus(L.F("msg_error_status", ex.Message));
                DarkDialogs.ShowMessage(_window, L.T("msg_op_error_title"), ex.Message, true, null);
            }
            finally
            {
                _isBusy = false;
                _progressBar.Visibility = Visibility.Hidden;
                _progressBar.IsIndeterminate = false;
                _progressBar.Value = 0;
                _btnCancelOp.Visibility = Visibility.Collapsed;
                if (_activeCts != null)
                {
                    _activeCts.Dispose();
                    _activeCts = null;
                }
            }
        }

        private void SetStatus(string text)
        {
            _txtStatus.Text = text ?? "";
        }

        // ===================== AUTHENTICATION =====================

        private async Task LoginInteractiveAsync()
        {
            if (!SaveClientIdFromUi(true)) return;

            await RunBusyAsync(L.T("status_waiting_login"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var tokens = await _authService.AuthorizeInteractiveAsync(_config.ClientId, ct);
                _apiClient.SetCredentials(_config.ClientId, tokens);
                OnTokensUpdated(tokens);

                progress.Report(new ProgressInfo(L.T("status_fetching_profile"), 0, 0, true));
                _currentUser = await _apiClient.GetCurrentUserAsync(ct);
                UpdateAccountCard();

                progress.Report(new ProgressInfo(L.T("status_loading_playlists"), 0, 0, true));
                var playlists = await _apiClient.GetUserPlaylistsAsync(progress, ct);
                SetPlaylistsData(playlists);

                SetStatus(L.F("status_welcome", _currentUser.DisplayName, playlists.Count));
                SwitchView("Liked");
            });
        }

        private async Task RestoreOrTestSessionAsync(bool showDialog)
        {
            if (string.IsNullOrWhiteSpace(_config.ClientId))
            {
                if (showDialog)
                {
                    DarkDialogs.ShowMessage(_window, L.T("msg_test_conn_title"), L.T("msg_test_need_cid"), true, null);
                }
                return;
            }

            await RunBusyAsync(L.T("status_checking_session"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                if (!_apiClient.HasSession)
                {
                    var refreshToken = _configStore.UnprotectSecret(_config.EncryptedRefreshToken);
                    if (string.IsNullOrEmpty(refreshToken))
                    {
                        if (showDialog)
                        {
                            DarkDialogs.ShowMessage(_window, L.T("msg_no_session_title"), L.T("msg_no_session_body"), false, null);
                        }
                        return;
                    }

                    var tokens = await _authService.RefreshTokenAsync(_config.ClientId, refreshToken, ct);
                    _apiClient.SetCredentials(_config.ClientId, tokens);
                    OnTokensUpdated(tokens);
                }

                _currentUser = await _apiClient.GetCurrentUserAsync(ct);
                UpdateAccountCard();

                var playlists = await _apiClient.GetUserPlaylistsAsync(progress, ct);
                SetPlaylistsData(playlists);

                SetStatus(L.F("status_connected_brief", _currentUser.DisplayName, playlists.Count));
                if (showDialog)
                {
                    DarkDialogs.ShowMessage(
                        _window,
                        L.T("msg_conn_ok_title"),
                        L.F("msg_conn_ok_body",
                            _currentUser.DisplayName,
                            string.IsNullOrEmpty(_currentUser.Product) ? L.T("plan_unknown") : _currentUser.Product,
                            playlists.Count),
                        false,
                        null);
                }
            });
        }

        // ===================== LIKED SONGS =====================

        private async Task LoadLikedTracksAsync()
        {
            if (!EnsureConnected()) return;

            await RunBusyAsync(L.T("status_loading_liked"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var tracks = await _apiClient.GetLikedTracksAsync(progress, ct);
                HookTrackSelectionEvents(tracks, UpdateLikedSummary);
                _allLikedTracks = tracks;
                ApplyLikedFilter();
                SetStatus(L.F("status_liked_loaded", tracks.Count));
            });
        }

        private void ApplyLikedFilter()
        {
            var q = (_txtLikedFilter.Text ?? "").Trim().ToLowerInvariant();
            _visibleLikedTracks.Clear();
            for (int i = 0; i < _allLikedTracks.Count; i++)
            {
                var t = _allLikedTracks[i];
                if (string.IsNullOrEmpty(q) ||
                    t.Name.ToLowerInvariant().Contains(q) ||
                    t.ArtistsText.ToLowerInvariant().Contains(q) ||
                    t.AlbumName.ToLowerInvariant().Contains(q))
                {
                    _visibleLikedTracks.Add(t);
                }
            }
            UpdateLikedSummary();
        }

        private void UpdateLikedSummary()
        {
            int total = _allLikedTracks.Count;
            int visible = _visibleLikedTracks.Count;
            int selected = _allLikedTracks.Count(t => t.IsSelected);
            if (total == 0)
            {
                _txtLikedSummary.Text = _apiClient.HasSession
                    ? L.T("liked_empty_summary")
                    : L.T("liked_initial_summary");
            }
            else
            {
                _txtLikedSummary.Text = L.F("liked_stats_summary", total, visible, selected);
            }
        }

        private async Task DeleteSelectedLikedTracksAsync()
        {
            if (!EnsureConnected()) return;
            var selected = _allLikedTracks.Where(t => t.IsSelected && !t.IsLocal && t.Uri.StartsWith("spotify:track:", StringComparison.OrdinalIgnoreCase)).ToList();
            if (selected.Count == 0)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_no_sel_title"), L.T("msg_liked_sel_required"), false, null);
                return;
            }

            bool ok = DarkDialogs.ShowConfirm(
                _window,
                L.T("confirm_del_liked_sel_title"),
                L.F("confirm_del_liked_sel_body", selected.Count),
                L.T("confirm_del_sel_btn"),
                true,
                null);
            if (!ok) return;

            string backupPath = _configStore.SaveTracksBackup("liked_deleted_selection", selected, null);

            await RunBusyAsync(L.T("status_deleting_liked_sel"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var uris = selected.Select(t => t.Uri).ToList();
                await _apiClient.RemoveLikedTracksAsync(uris, progress, ct);

                var removedSet = new HashSet<string>(uris, StringComparer.Ordinal);
                _allLikedTracks.RemoveAll(t => removedSet.Contains(t.Uri));
                RenumberTracks(_allLikedTracks);
                ApplyLikedFilter();

                SetStatus(L.F("status_liked_deleted", uris.Count));
                DarkDialogs.ShowMessage(
                    _window,
                    L.T("msg_del_done_title"),
                    L.F("msg_del_done_body", uris.Count, backupPath),
                    false,
                    _configStore.BackupsDirectory);
            });
        }

        private async Task DeleteAllLikedTracksAsync()
        {
            if (!EnsureConnected()) return;

            if (_allLikedTracks.Count == 0)
            {
                await LoadLikedTracksAsync();
                if (_allLikedTracks.Count == 0)
                {
                    DarkDialogs.ShowMessage(_window, L.T("msg_list_empty_title"), L.T("msg_no_liked_found"), false, null);
                    return;
                }
            }

            var deletable = _allLikedTracks.Where(t => !t.IsLocal && t.Uri.StartsWith("spotify:track:", StringComparison.OrdinalIgnoreCase)).ToList();
            if (deletable.Count == 0)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_no_deletable_title"), L.T("msg_no_deletable_body"), false, null);
                return;
            }

            bool ok = DarkDialogs.ShowConfirm(
                _window,
                L.T("confirm_del_all_liked_title"),
                L.F("confirm_del_all_liked_body", deletable.Count),
                L.T("confirm_del_all_btn"),
                true,
                L.T("dlg_confirm_keyword"));
            if (!ok) return;

            string backupPath = _configStore.SaveTracksBackup("liked_full_backup", _allLikedTracks, null);

            await RunBusyAsync(L.T("status_deleting_all_liked"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var uris = deletable.Select(t => t.Uri).ToList();
                await _apiClient.RemoveLikedTracksAsync(uris, progress, ct);

                var removedSet = new HashSet<string>(uris, StringComparer.Ordinal);
                _allLikedTracks.RemoveAll(t => removedSet.Contains(t.Uri));
                RenumberTracks(_allLikedTracks);
                ApplyLikedFilter();

                SetStatus(L.F("status_all_liked_deleted", uris.Count));
                DarkDialogs.ShowMessage(
                    _window,
                    L.T("msg_clean_done_title"),
                    L.F("msg_clean_all_liked_body", uris.Count, backupPath),
                    false,
                    _configStore.BackupsDirectory);
            });
        }

        private async Task TransferLikedToPlaylistAsync()
        {
            if (!EnsureConnected()) return;
            if (_allLikedTracks.Count == 0)
            {
                await LoadLikedTracksAsync();
                if (_allLikedTracks.Count == 0)
                {
                    DarkDialogs.ShowMessage(_window, L.T("msg_list_empty_title"), L.T("msg_no_liked_found"), false, null);
                    return;
                }
            }

            int selectedCount = _allLikedTracks.Count(t => t.IsSelected && !t.IsLocal);
            var dialogRes = DarkDialogs.ShowCreatePlaylistDialog(
                _window,
                L.T("dlg_transfer_title"),
                L.F("dlg_transfer_default_name", DateTime.Now.ToString("yyyy-MM-dd")),
                L.T("dlg_transfer_default_desc"),
                selectedCount,
                _allLikedTracks.Count(t => !t.IsLocal));

            if (dialogRes == null) return;

            var sourceTracks = dialogRes.OnlySelected
                ? _allLikedTracks.Where(t => t.IsSelected && !t.IsLocal).ToList()
                : _allLikedTracks.Where(t => !t.IsLocal).ToList();

            if (sourceTracks.Count == 0)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_no_transfer_title"), L.T("msg_no_transfer_body"), false, null);
                return;
            }

            await RunBusyAsync(L.T("status_creating_playlist"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var created = await _apiClient.CreatePlaylistAsync(dialogRes.Name, dialogRes.Description, dialogRes.IsPublic, ct);
                var uris = sourceTracks.Select(t => t.Uri).ToList();
                await _apiClient.AddItemsToPlaylistAsync(created.Id, uris, progress, ct);

                var playlists = await _apiClient.GetUserPlaylistsAsync(progress, ct);
                SetPlaylistsData(playlists);

                SetStatus(L.F("status_transfer_done", created.Name, uris.Count));
                DarkDialogs.ShowMessage(
                    _window,
                    L.T("msg_transfer_done_title"),
                    L.F("msg_transfer_done_body", created.Name, uris.Count),
                    false,
                    null);
            });
        }

        // ===================== PLAYLISTS MANAGER =====================

        private async Task LoadPlaylistsAsync()
        {
            if (!EnsureConnected()) return;

            await RunBusyAsync(L.T("status_loading_playlists"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var playlists = await _apiClient.GetUserPlaylistsAsync(progress, ct);
                SetPlaylistsData(playlists);
                SetStatus(L.F("status_playlists_loaded", playlists.Count));
            });
        }

        private void SetPlaylistsData(List<PlaylistItem> playlists)
        {
            string prevEditorId = _activeEditorPlaylist != null ? _activeEditorPlaylist.Id : null;
            string prevDupId = _activeDupPlaylist != null ? _activeDupPlaylist.Id : null;

            for (int i = 0; i < playlists.Count; i++)
            {
                playlists[i].PropertyChanged += delegate(object s, PropertyChangedEventArgs e)
                {
                    if (e.PropertyName == "IsSelected") UpdatePlaylistsSummary();
                };
            }

            _allPlaylists = playlists;
            ApplyPlaylistsFilter();

            _comboPlaylists.Clear();
            for (int i = 0; i < playlists.Count; i++)
            {
                _comboPlaylists.Add(playlists[i]);
            }

            if (!string.IsNullOrEmpty(prevEditorId))
            {
                _cmbEditorPlaylist.SelectedItem = _comboPlaylists.FirstOrDefault(p => p.Id == prevEditorId);
            }
            if (_cmbEditorPlaylist.SelectedItem == null && _comboPlaylists.Count > 0)
            {
                _cmbEditorPlaylist.SelectedIndex = 0;
            }

            if (!string.IsNullOrEmpty(prevDupId))
            {
                _cmbDupPlaylist.SelectedItem = _comboPlaylists.FirstOrDefault(p => p.Id == prevDupId);
            }
            if (_cmbDupPlaylist.SelectedItem == null && _comboPlaylists.Count > 0)
            {
                _cmbDupPlaylist.SelectedIndex = 0;
            }
        }

        private void ApplyPlaylistsFilter()
        {
            var q = (_txtPlaylistsFilter.Text ?? "").Trim().ToLowerInvariant();
            _visiblePlaylists.Clear();
            for (int i = 0; i < _allPlaylists.Count; i++)
            {
                var p = _allPlaylists[i];
                if (string.IsNullOrEmpty(q) ||
                    p.Name.ToLowerInvariant().Contains(q) ||
                    p.OwnerName.ToLowerInvariant().Contains(q) ||
                    p.Description.ToLowerInvariant().Contains(q))
                {
                    _visiblePlaylists.Add(p);
                }
            }
            UpdatePlaylistsSummary();
        }

        private void UpdatePlaylistsSummary()
        {
            int total = _allPlaylists.Count;
            int visible = _visiblePlaylists.Count;
            int selected = _allPlaylists.Count(p => p.IsSelected);
            if (total == 0)
            {
                _txtPlaylistsSummary.Text = _apiClient.HasSession
                    ? L.T("playlists_empty_summary")
                    : L.T("playlists_initial_summary");
            }
            else
            {
                _txtPlaylistsSummary.Text = L.F("playlists_stats_summary", total, visible, selected);
            }
        }

        private async Task CreatePlaylistInteractiveAsync()
        {
            if (!EnsureConnected()) return;

            var dialogRes = DarkDialogs.ShowCreatePlaylistDialog(_window, L.T("dlg_create_pl_title"), "", "", 0, 0);
            if (dialogRes == null) return;

            await RunBusyAsync(L.T("status_creating_playlist"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var created = await _apiClient.CreatePlaylistAsync(dialogRes.Name, dialogRes.Description, dialogRes.IsPublic, ct);
                var playlists = await _apiClient.GetUserPlaylistsAsync(progress, ct);
                SetPlaylistsData(playlists);

                SetStatus(L.F("status_pl_created", created.Name));
                DarkDialogs.ShowMessage(_window, L.T("msg_pl_created_title"), L.F("msg_pl_created_body", created.Name), false, null);
            });
        }

        private async Task DeleteSelectedPlaylistsAsync()
        {
            if (!EnsureConnected()) return;
            var selected = _allPlaylists.Where(p => p.IsSelected).ToList();
            if (selected.Count == 0)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_no_sel_title"), L.T("msg_pl_sel_del_required"), false, null);
                return;
            }

            var preview = string.Join("\n• ", selected.Take(8).Select(p => p.Name).ToArray());
            if (selected.Count > 8)
            {
                preview += L.F("msg_pl_and_more", selected.Count - 8);
            }

            bool ok = DarkDialogs.ShowConfirm(
                _window,
                L.T("confirm_del_pl_title"),
                L.F("confirm_del_pl_body", selected.Count, preview),
                L.T("confirm_remove_btn"),
                true,
                selected.Count >= 5 ? L.T("dlg_confirm_keyword") : null);
            if (!ok) return;

            await RunBusyAsync(L.T("status_removing_playlists"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var uris = selected.Select(p => p.Uri).ToList();
                await _apiClient.RemovePlaylistsFromLibraryAsync(uris, progress, ct);

                var removedIds = new HashSet<string>(selected.Select(p => p.Id), StringComparer.Ordinal);
                var remaining = _allPlaylists.Where(p => !removedIds.Contains(p.Id)).ToList();
                SetPlaylistsData(remaining);

                SetStatus(L.F("status_playlists_removed", selected.Count));
                DarkDialogs.ShowMessage(_window, L.T("msg_done_title"), L.F("msg_playlists_removed_body", selected.Count), false, null);
            });
        }

        private PlaylistItem GetSingleTargetPlaylist()
        {
            var checkedOnes = _allPlaylists.Where(p => p.IsSelected).ToList();
            if (checkedOnes.Count == 1) return checkedOnes[0];

            var rowSel = _gridPlaylists.SelectedItem as PlaylistItem;
            if (rowSel != null) return rowSel;

            if (checkedOnes.Count > 1) return checkedOnes[0];
            return null;
        }

        private async Task OpenSelectedPlaylistInEditorAsync()
        {
            var target = GetSingleTargetPlaylist();
            if (target == null)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_pick_pl_title"), L.T("msg_pick_pl_edit"), false, null);
                return;
            }
            _cmbEditorPlaylist.SelectedItem = _comboPlaylists.FirstOrDefault(p => p.Id == target.Id);
            SwitchView("Editor");
            await LoadEditorTracksAsync();
        }

        private async Task OpenSelectedPlaylistInDuplicatesAsync()
        {
            var target = GetSingleTargetPlaylist();
            if (target == null)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_pick_pl_title"), L.T("msg_pick_pl_dup"), false, null);
                return;
            }
            _cmbDupPlaylist.SelectedItem = _comboPlaylists.FirstOrDefault(p => p.Id == target.Id);
            SwitchView("Duplicates");
            await ScanDuplicatesAsync();
        }

        // ===================== PLAYLIST EDITOR =====================

        private async Task LoadEditorTracksAsync()
        {
            if (!EnsureConnected()) return;
            var pl = _cmbEditorPlaylist.SelectedItem as PlaylistItem;
            if (pl == null)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_pick_pl_title"), L.T("msg_pick_pl_top"), false, null);
                return;
            }

            await RunBusyAsync(L.F("status_loading_pl_tracks", pl.Name), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var items = await _apiClient.GetPlaylistItemsAsync(pl.Id, progress, ct);
                _activeEditorPlaylist = pl;
                _allEditorTracks = items;
                ApplyEditorFilter();
                _txtEditorTracksHeader.Text = L.F("editor_tracks_header_count", pl.Name, items.Count);
                SetStatus(L.F("status_pl_tracks_loaded", pl.Name, items.Count));
            });
        }

        private void ApplyEditorFilter()
        {
            var q = (_txtEditorFilter.Text ?? "").Trim().ToLowerInvariant();
            _visibleEditorTracks.Clear();
            for (int i = 0; i < _allEditorTracks.Count; i++)
            {
                var t = _allEditorTracks[i];
                if (string.IsNullOrEmpty(q) ||
                    t.Name.ToLowerInvariant().Contains(q) ||
                    t.ArtistsText.ToLowerInvariant().Contains(q) ||
                    t.AlbumName.ToLowerInvariant().Contains(q))
                {
                    _visibleEditorTracks.Add(t);
                }
            }
        }

        private async Task RemoveSelectedEditorTracksAsync()
        {
            if (!EnsureConnected()) return;
            if (_activeEditorPlaylist == null)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_pl_not_loaded_title"), L.T("msg_editor_load_first"), false, null);
                return;
            }

            if (!CanUserEditPlaylist(_activeEditorPlaylist))
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_no_edit_perm_title"), L.T("msg_no_edit_perm_body"), true, null);
                return;
            }

            var selected = _allEditorTracks.Where(t => t.IsSelected && !t.IsLocal).ToList();
            if (selected.Count == 0)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_no_sel_title"), L.T("msg_editor_sel_remove"), false, null);
                return;
            }

            bool ok = DarkDialogs.ShowConfirm(
                _window,
                L.T("confirm_remove_tracks_title"),
                L.F("confirm_remove_tracks_body", _activeEditorPlaylist.Name, selected.Count),
                L.T("confirm_remove_short"),
                true,
                null);
            if (!ok) return;

            await RunBusyAsync(L.T("status_removing_pl_tracks"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var uris = selected.Select(t => t.Uri).ToList();
                await _apiClient.RemoveItemsFromPlaylistAsync(_activeEditorPlaylist.Id, uris, _activeEditorPlaylist.SnapshotId, progress, ct);

                var refreshed = await _apiClient.GetPlaylistItemsAsync(_activeEditorPlaylist.Id, progress, ct);
                _allEditorTracks = refreshed;
                ApplyEditorFilter();
                _txtEditorTracksHeader.Text = L.F("editor_tracks_header_count", _activeEditorPlaylist.Name, refreshed.Count);
                SetStatus(L.F("status_pl_tracks_removed", uris.Count));
            });
        }

        private async Task SearchTracksAsync(bool loadMore)
        {
            if (!EnsureConnected()) return;
            var query = loadMore ? _lastSearchQuery : (_txtSearchQuery.Text ?? "").Trim();
            if (string.IsNullOrEmpty(query))
            {
                SetStatus(L.T("status_enter_search"));
                return;
            }

            int nextOffset = loadMore ? (_searchOffset + SpotifyApiClient.SearchMaxLimit) : 0;

            await RunBusyAsync(L.F("status_searching", query), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var found = await _apiClient.SearchTracksAsync(query, nextOffset, ct);
                if (!loadMore)
                {
                    _searchResults.Clear();
                }

                for (int i = 0; i < found.Count; i++)
                {
                    _searchResults.Add(found[i]);
                }

                _lastSearchQuery = query;
                _searchOffset = nextOffset;
                _btnSearchMore.IsEnabled = found.Count == SpotifyApiClient.SearchMaxLimit;
                SetStatus(L.F("status_search_count", query, _searchResults.Count));
            });
        }

        private async Task AddSelectedSearchTracksAsync()
        {
            if (!EnsureConnected()) return;
            var targetPl = _cmbEditorPlaylist.SelectedItem as PlaylistItem;
            if (targetPl == null)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_pick_pl_title"), L.T("msg_pick_pl_add"), false, null);
                return;
            }

            if (!CanUserEditPlaylist(targetPl))
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_no_edit_perm_title"), L.T("msg_no_add_perm_body"), true, null);
                return;
            }

            var selected = _searchResults.Where(t => t.IsSelected && !string.IsNullOrEmpty(t.Uri)).ToList();
            if (selected.Count == 0)
            {
                var rowSel = _gridSearchResults.SelectedItem as TrackItem;
                if (rowSel != null && !string.IsNullOrEmpty(rowSel.Uri))
                {
                    selected.Add(rowSel);
                }
            }

            if (selected.Count == 0)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_pick_search_tracks_title"), L.T("msg_pick_search_tracks_body"), false, null);
                return;
            }

            await RunBusyAsync(L.T("status_adding_tracks"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var uris = selected.Select(t => t.Uri).ToList();
                await _apiClient.AddItemsToPlaylistAsync(targetPl.Id, uris, progress, ct);

                for (int i = 0; i < selected.Count; i++)
                {
                    selected[i].IsSelected = false;
                }

                var refreshed = await _apiClient.GetPlaylistItemsAsync(targetPl.Id, progress, ct);
                _activeEditorPlaylist = targetPl;
                _allEditorTracks = refreshed;
                ApplyEditorFilter();
                _txtEditorTracksHeader.Text = L.F("editor_tracks_header_count", targetPl.Name, refreshed.Count);

                SetStatus(L.F("status_tracks_added", targetPl.Name, uris.Count));
            });
        }

        // ===================== DUPLICATE CLEANER =====================

        private async Task ScanDuplicatesAsync()
        {
            if (!EnsureConnected()) return;
            var pl = _cmbDupPlaylist.SelectedItem as PlaylistItem;
            if (pl == null)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_pick_pl_title"), L.T("msg_pick_pl_scan"), false, null);
                return;
            }

            var mode = _cmbDupMode.SelectedIndex == 1
                ? DuplicateMatchMode.NameAndArtist
                : DuplicateMatchMode.ExactUri;

            await RunBusyAsync(L.F("status_scanning_dup", pl.Name), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var items = await _apiClient.GetPlaylistItemsAsync(pl.Id, progress, ct);
                var scan = SpotifyApiClient.FindDuplicates(items, mode);

                _activeDupPlaylist = pl;
                _lastDupScan = scan;
                _dupEntries.Clear();
                for (int i = 0; i < scan.Duplicates.Count; i++)
                {
                    _dupEntries.Add(scan.Duplicates[i]);
                }

                UpdateDuplicateSummaryBanner();
                _btnDupClean.IsEnabled = scan.Duplicates.Count > 0 && scan.LocalTrackCount == 0;

                SetStatus(L.F("status_scan_done", scan.Duplicates.Count));
            });
        }

        private async Task CleanDuplicatesAsync()
        {
            if (!EnsureConnected()) return;
            if (_activeDupPlaylist == null || _lastDupScan == null || _lastDupScan.Duplicates.Count == 0)
            {
                return;
            }

            if (!CanUserEditPlaylist(_activeDupPlaylist))
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_no_edit_perm_title"), L.T("msg_no_edit_perm_body"), true, null);
                return;
            }

            if (_lastDupScan.LocalTrackCount > 0)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_local_files_title"), L.T("msg_local_files_body"), true, null);
                return;
            }

            bool ok = DarkDialogs.ShowConfirm(
                _window,
                L.T("confirm_clean_dup_title"),
                L.F("confirm_clean_dup_body",
                    _activeDupPlaylist.Name,
                    _lastDupScan.Duplicates.Count,
                    _lastDupScan.KeptItems.Count),
                L.T("confirm_clean_btn"),
                true,
                null);
            if (!ok) return;

            string backupPath = _configStore.SaveTracksBackup("playlist_dup_backup_" + _activeDupPlaylist.Name, _lastDupScan.AllItems, null);

            await RunBusyAsync(L.T("status_cleaning_dup"), async delegate(IProgress<ProgressInfo> progress, CancellationToken ct)
            {
                var cleanUris = _lastDupScan.KeptItems.Select(t => t.Uri).ToList();
                await _apiClient.ReplacePlaylistItemsAsync(_activeDupPlaylist.Id, cleanUris, progress, ct);

                int removedCount = _lastDupScan.Duplicates.Count;
                string plName = _activeDupPlaylist.Name;
                _dupEntries.Clear();
                _lastDupScan = null;
                _btnDupClean.IsEnabled = false;
                _txtDupSummary.Text = L.F("dup_cleaned_summary", plName, removedCount);
                _txtDupNote.Text = L.T("dup_initial_note");

                SetStatus(L.F("status_dup_cleaned", removedCount));
                DarkDialogs.ShowMessage(
                    _window,
                    L.T("msg_clean_done_title"),
                    L.F("msg_dup_cleaned_body", plName, removedCount, backupPath),
                    false,
                    _configStore.BackupsDirectory);
            });
        }

        // ===================== HELPERS =====================

        private bool CanUserEditPlaylist(PlaylistItem pl)
        {
            if (pl == null) return false;
            if (pl.IsCollaborative) return true;
            if (_currentUser == null || string.IsNullOrEmpty(pl.OwnerId)) return true;
            return string.Equals(pl.OwnerId, _currentUser.Id, StringComparison.OrdinalIgnoreCase);
        }

        private void BackupTracksInteractive(string defaultPrefix, List<TrackItem> tracks)
        {
            if (tracks == null || tracks.Count == 0)
            {
                DarkDialogs.ShowMessage(_window, L.T("msg_backup_title"), L.T("msg_backup_empty"), false, null);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Title = L.T("dlg_save_backup_title"),
                Filter = L.T("dlg_json_filter"),
                InitialDirectory = _configStore.BackupsDirectory,
                FileName = string.Format("{0}_{1}.json", defaultPrefix, DateTime.Now.ToString("yyyyMMdd_HHmmss"))
            };

            if (dlg.ShowDialog(_window) == true)
            {
                var path = _configStore.SaveTracksBackup(defaultPrefix, tracks, dlg.FileName);
                SetStatus(L.F("status_backup_saved", path));
                DarkDialogs.ShowMessage(
                    _window,
                    L.T("msg_backup_saved_title"),
                    L.F("msg_backup_saved_body", tracks.Count, path),
                    false,
                    System.IO.Path.GetDirectoryName(path));
            }
        }

        private static void HookTrackSelectionEvents(List<TrackItem> tracks, Action onChange)
        {
            for (int i = 0; i < tracks.Count; i++)
            {
                tracks[i].PropertyChanged += delegate(object s, PropertyChangedEventArgs e)
                {
                    if (e.PropertyName == "IsSelected" && onChange != null)
                    {
                        onChange();
                    }
                };
            }
        }

        private static void SetSelection(IEnumerable<TrackItem> tracks, bool selected)
        {
            foreach (var t in tracks)
            {
                t.IsSelected = selected;
            }
        }

        private static void SetPlaylistSelection(IEnumerable<PlaylistItem> playlists, bool selected)
        {
            foreach (var p in playlists)
            {
                p.IsSelected = selected;
            }
        }

        private static void RenumberTracks(List<TrackItem> tracks)
        {
            for (int i = 0; i < tracks.Count; i++)
            {
                tracks[i].Position = i + 1;
            }
        }
    }
}
