using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace SpotifyManager
{
    public class CreatePlaylistResult
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public bool IsPublic { get; set; }
        public bool OnlySelected { get; set; }
    }

    public static class DarkDialogs
    {
        private static readonly Brush BgWindow = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#181818"));
        private static readonly Brush BgInput = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#242424"));
        private static readonly Brush BorderColor = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#343434"));
        private static readonly Brush AccentGreen = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1DB954"));
        private static readonly Brush DangerRed = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C62828"));
        private static readonly Brush TextWhite = Brushes.White;
        private static readonly Brush TextMuted = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B3B3B3"));

        public static void ShowMessage(Window owner, string title, string message, bool isError, string backupFolderToOpen)
        {
            var win = CreateBaseDialog(owner, title, 470);
            var root = new StackPanel { Margin = new Thickness(24) };

            var header = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 14) };
            var badge = new Border
            {
                Width = 30,
                Height = 30,
                CornerRadius = new CornerRadius(15),
                Background = isError ? DangerRed : AccentGreen,
                Margin = new Thickness(0, 0, 10, 0)
            };
            badge.Child = new TextBlock
            {
                Text = isError ? "!" : "✓",
                Foreground = isError ? Brushes.White : Brushes.Black,
                FontWeight = FontWeights.Bold,
                FontSize = 15,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            header.Children.Add(badge);
            header.Children.Add(new TextBlock
            {
                Text = title,
                Foreground = TextWhite,
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            });
            root.Children.Add(header);

            root.Children.Add(new TextBlock
            {
                Text = message,
                Foreground = TextMuted,
                FontSize = 13.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 20)
            });

            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            if (!string.IsNullOrEmpty(backupFolderToOpen))
            {
                var btnOpen = CreateButton(owner, L.T("dlg_open_backups"), false, false);
                btnOpen.Margin = new Thickness(0, 0, 8, 0);
                btnOpen.Click += delegate
                {
                    try { Process.Start("explorer.exe", backupFolderToOpen); } catch { }
                };
                btnRow.Children.Add(btnOpen);
            }

            var btnOk = CreateButton(owner, L.T("dlg_ok"), !isError, isError);
            btnOk.Click += delegate { win.DialogResult = true; win.Close(); };
            btnRow.Children.Add(btnOk);

            root.Children.Add(btnRow);
            win.Content = root;
            win.ShowDialog();
        }

        public static bool ShowConfirm(Window owner, string title, string message, string confirmButtonText, bool isDanger, string requiredKeyword)
        {
            var win = CreateBaseDialog(owner, title, 490);
            var root = new StackPanel { Margin = new Thickness(24) };

            root.Children.Add(new TextBlock
            {
                Text = title,
                Foreground = isDanger ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF6B6B")) : TextWhite,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 12)
            });

            root.Children.Add(new TextBlock
            {
                Text = message,
                Foreground = TextMuted,
                FontSize = 13.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 16)
            });

            TextBox txtKeyword = null;
            if (!string.IsNullOrEmpty(requiredKeyword))
            {
                root.Children.Add(new TextBlock
                {
                    Text = L.F("dlg_confirm_type_prompt", requiredKeyword),
                    Foreground = TextWhite,
                    FontSize = 12.5,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 6)
                });
                txtKeyword = CreateTextBox(owner, "");
                txtKeyword.Margin = new Thickness(0, 0, 0, 18);
                root.Children.Add(txtKeyword);
            }

            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var btnCancel = CreateButton(owner, L.T("dlg_cancel"), false, false);
            btnCancel.Margin = new Thickness(0, 0, 8, 0);
            btnCancel.Click += delegate { win.DialogResult = false; win.Close(); };

            var btnConfirm = CreateButton(owner, confirmButtonText, !isDanger, isDanger);
            if (!string.IsNullOrEmpty(requiredKeyword))
            {
                btnConfirm.IsEnabled = false;
                txtKeyword.TextChanged += delegate
                {
                    btnConfirm.IsEnabled = string.Equals(txtKeyword.Text.Trim(), requiredKeyword, StringComparison.Ordinal);
                };
            }
            btnConfirm.Click += delegate { win.DialogResult = true; win.Close(); };

            btnRow.Children.Add(btnCancel);
            btnRow.Children.Add(btnConfirm);
            root.Children.Add(btnRow);

            win.Content = root;
            if (txtKeyword != null)
            {
                win.Loaded += delegate { txtKeyword.Focus(); };
            }

            return win.ShowDialog() == true;
        }

        public static CreatePlaylistResult ShowCreatePlaylistDialog(
            Window owner,
            string title,
            string defaultName,
            string defaultDescription,
            int selectedCount,
            int totalCount)
        {
            var win = CreateBaseDialog(owner, title, 490);
            var root = new StackPanel { Margin = new Thickness(24) };

            root.Children.Add(new TextBlock
            {
                Text = title,
                Foreground = TextWhite,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 16)
            });

            RadioButton rbSelected = null;
            RadioButton rbAll = null;
            if (totalCount > 0)
            {
                root.Children.Add(new TextBlock
                {
                    Text = L.T("dlg_transfer_which"),
                    Foreground = TextMuted,
                    FontSize = 12.5,
                    Margin = new Thickness(0, 0, 0, 6)
                });

                rbAll = new RadioButton
                {
                    Content = L.F("dlg_transfer_all", totalCount),
                    Foreground = TextWhite,
                    FontSize = 13,
                    IsChecked = selectedCount == 0,
                    Margin = new Thickness(0, 0, 0, 4)
                };
                rbSelected = new RadioButton
                {
                    Content = L.F("dlg_transfer_selected", selectedCount),
                    Foreground = TextWhite,
                    FontSize = 13,
                    IsEnabled = selectedCount > 0,
                    IsChecked = selectedCount > 0,
                    Margin = new Thickness(0, 0, 0, 14)
                };
                root.Children.Add(rbAll);
                root.Children.Add(rbSelected);
            }

            root.Children.Add(new TextBlock { Text = L.T("dlg_playlist_name_label"), Foreground = TextMuted, FontSize = 12.5, Margin = new Thickness(0, 0, 0, 5) });
            var txtName = CreateTextBox(owner, defaultName ?? "");
            txtName.Margin = new Thickness(0, 0, 0, 12);
            root.Children.Add(txtName);

            root.Children.Add(new TextBlock { Text = L.T("dlg_playlist_desc_label"), Foreground = TextMuted, FontSize = 12.5, Margin = new Thickness(0, 0, 0, 5) });
            var txtDesc = CreateTextBox(owner, defaultDescription ?? "");
            txtDesc.Margin = new Thickness(0, 0, 0, 14);
            root.Children.Add(txtDesc);

            var chkPublic = new CheckBox
            {
                Content = L.T("dlg_playlist_public_check"),
                Foreground = TextWhite,
                FontSize = 13,
                IsChecked = false,
                Margin = new Thickness(0, 0, 0, 20)
            };
            if (owner != null)
            {
                var chkStyle = owner.TryFindResource(typeof(CheckBox)) as Style;
                if (chkStyle != null) chkPublic.Style = chkStyle;
            }
            root.Children.Add(chkPublic);

            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };

            var btnCancel = CreateButton(owner, L.T("dlg_cancel"), false, false);
            btnCancel.Margin = new Thickness(0, 0, 8, 0);
            btnCancel.Click += delegate { win.DialogResult = false; win.Close(); };

            var btnCreate = CreateButton(owner, L.T("dlg_create"), true, false);
            btnCreate.Click += delegate
            {
                if (string.IsNullOrWhiteSpace(txtName.Text))
                {
                    txtName.Focus();
                    return;
                }
                win.DialogResult = true;
                win.Close();
            };

            btnRow.Children.Add(btnCancel);
            btnRow.Children.Add(btnCreate);
            root.Children.Add(btnRow);

            win.Content = root;
            win.Loaded += delegate { txtName.Focus(); txtName.SelectAll(); };

            if (win.ShowDialog() == true)
            {
                return new CreatePlaylistResult
                {
                    Name = txtName.Text.Trim(),
                    Description = txtDesc.Text.Trim(),
                    IsPublic = chkPublic.IsChecked == true,
                    OnlySelected = rbSelected != null && rbSelected.IsChecked == true
                };
            }
            return null;
        }

        private static Window CreateBaseDialog(Window owner, string title, double width)
        {
            return new Window
            {
                Title = title,
                Owner = owner,
                Width = width,
                SizeToContent = SizeToContent.Height,
                WindowStartupLocation = owner != null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen,
                ResizeMode = ResizeMode.NoResize,
                Background = BgWindow,
                Foreground = TextWhite,
                FontFamily = new FontFamily("Segoe UI")
            };
        }

        private static TextBox CreateTextBox(Window owner, string text)
        {
            var tb = new TextBox
            {
                Text = text,
                Background = BgInput,
                Foreground = TextWhite,
                CaretBrush = AccentGreen,
                BorderBrush = BorderColor,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8),
                FontSize = 13
            };
            if (owner != null)
            {
                var style = owner.TryFindResource("DarkTextBox") as Style;
                if (style != null) tb.Style = style;
            }
            return tb;
        }

        private static Button CreateButton(Window owner, string text, bool isPrimary, bool isDanger)
        {
            Brush bg = isDanger ? DangerRed : (isPrimary ? AccentGreen : BgInput);
            Brush fg = isPrimary && !isDanger ? Brushes.Black : Brushes.White;
            var btn = new Button
            {
                Content = text,
                Background = bg,
                Foreground = fg,
                FontWeight = isPrimary || isDanger ? FontWeights.SemiBold : FontWeights.Normal,
                FontSize = 13,
                Padding = new Thickness(16, 9, 16, 9),
                BorderBrush = isPrimary || isDanger ? bg : BorderColor,
                BorderThickness = new Thickness(1),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            if (owner != null)
            {
                string key = isDanger ? "DangerButton" : (isPrimary ? "PrimaryButton" : "SecondaryButton");
                var style = owner.TryFindResource(key) as Style;
                if (style != null) btn.Style = style;
            }
            return btn;
        }
    }
}
