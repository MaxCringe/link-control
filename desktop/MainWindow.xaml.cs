using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using LinkControl.Core;
using Forms = System.Windows.Forms;

namespace LinkControl
{
    public partial class MainWindow : Window, IHostSink
    {
        private readonly AppConfig _config;
        private readonly StoreService _store = new StoreService();
        private readonly DispatcherTimer _toastTimer = new DispatcherTimer();

        private HostSession _session;
        private Forms.NotifyIcon _tray;
        private bool _reallyExit;
        private bool _closing;
        private string _deviceId;
        private string _pin;
        private bool _active;
        private bool _soundOn = true;
        private bool _dark = true;
        private bool _inputOn = true;
        private bool _clipOn = true;
        private string _lang = "ru";
        private IntPtr _hwnd;
        private DateTime _clipEcho = DateTime.MinValue;
        private string _statusError;
        private string _permPin;
        private System.Drawing.Icon _trayIcon;

        public MainWindow()
        {
            InitializeComponent();

            _config = AppConfig.Load();
            _deviceId = LoadDeviceId();
            _pin = GenerateDigits(6);
            _store.StateChanged += OnStoreState;

            _toastTimer.Interval = TimeSpan.FromSeconds(3.4);
            _toastTimer.Tick += OnToastTick;

            Loaded += OnLoaded;
        }

        /* ================= lifecycle ================= */

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            _hwnd = new WindowInteropHelper(this).Handle;
            HwndSource source = HwndSource.FromHwnd(_hwnd);
            if (source != null) source.AddHook(WndProc);
            try { Win32.AddClipboardFormatListener(_hwnd); } catch (Exception) { }
            Theme.Attach(this);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            LoadSettings();
            ApplyLanguage(_lang, false);
            ApplyTheme(_dark, false);

            _store.Initialize(_hwnd);
            if (_config.ForcePro) _store.SetPro(true);
            if (!_store.Packaged && File.Exists(DevProPath))
            {
                try
                {
                    if (File.ReadAllText(DevProPath).Trim() == "1") _store.SetPro(true);
                }
                catch (Exception) { }
            }

            ApplyPinForPlan();
            RefreshQr();
            UpdatePlan();
            UpdateStatus(false);

            StartAccessAsync(false);
        }

        private string DevProPath
        {
            get
            {
                string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LinkControl");
                Directory.CreateDirectory(root);
                return Path.Combine(root, "dev.pro");
            }
        }

        private void ApplyPinForPlan()
        {
            if (_store.IsPro && IsDigits(_permPin) && _permPin.Length == 6)
            {
                _pin = _permPin;
            }
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_tray != null && !_reallyExit)
            {
                e.Cancel = true;
                Hide();
                return;
            }

            _closing = true;
            SaveSettings();
            if (_session != null) { _session.Stop(); _session = null; }
            if (_tray != null) { _tray.Visible = false; _tray.Dispose(); _tray = null; }
            if (_trayIcon != null) { _trayIcon.Dispose(); _trayIcon = null; }
            try { Win32.RemoveClipboardFormatListener(_hwnd); } catch (Exception) { }
        }

        /* ================= session ================= */

        private async void StartAccessAsync(bool rotatePin)
        {
            if (_closing) return;
            if (rotatePin)
            {
                _pin = _store.IsPro && IsDigits(_permPin) && _permPin.Length == 6 ? _permPin : GenerateDigits(6);
                RefreshQr();
            }

            _active = true;
            _statusError = null;
            UpdateStatus(false);

            if (_session != null)
            {
                _session.Stop();
                _session = null;
            }

            HostSession session = new HostSession(_config.Relay, _pin, _deviceId, _store.IsPro, this);
            session.InputEnabled = _inputOn;
            session.ClipboardEnabled = _clipOn;
            _session = session;

            try
            {
                await session.StartAsync();
            }
            catch (Exception ex)
            {
                _statusError = ex.Message;
                ShowToast("Relay: " + ex.Message);
                UpdateStatus(false);
                ScheduleReconnect();
            }
        }

        private void StopAccess()
        {
            _active = false;
            _statusError = null;
            if (_session != null)
            {
                _session.Stop();
                _session = null;
            }
            _pin = _store.IsPro && IsDigits(_permPin) && _permPin.Length == 6 ? _permPin : GenerateDigits(6);
            RefreshQr();
            UpdateStatus(false);
            SessionInfo.Text = string.Empty;
            SoundFx.Play("tap");
        }

        private async void ScheduleReconnect()
        {
            await Task.Delay(3000);
            if (!_active || _closing) return;
            StartAccessAsync(false);
        }

        private void OnAccessClick(object sender, RoutedEventArgs e)
        {
            if (_active) StopAccess();
            else StartAccessAsync(true);
        }

        private void OnToggleClick(object sender, RoutedEventArgs e)
        {
            _inputOn = MouseToggle.IsChecked == true;
            _clipOn = ClipToggle.IsChecked == true;
            if (_session != null)
            {
                _session.InputEnabled = _inputOn;
                _session.ClipboardEnabled = _clipOn;
            }
            SoundFx.Play("tap");
        }

        /* ================= sink ================= */

        public void OnLinkState(bool connected)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (connected) _statusError = null;
                UpdateStatus(connected);
            }));
        }

        public void OnAuthed(bool pro, int monitors)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                UpdateStatus(true);
                SoundFx.Play("ok");
                ShowToast(I18n.T("online"));
            }));
        }

        public void OnRelayClosed(string reason)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                _statusError = "relay disconnected";
                UpdateStatus(false);
                ScheduleReconnect();
            }));
        }

        public void OnClipboard(string text)
        {
            if (!_clipOn || string.IsNullOrEmpty(text)) return;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                try
                {
                    _clipEcho = DateTime.UtcNow;
                    Clipboard.SetText(text);
                }
                catch (Exception) { }
            }));
        }

        public void OnStats(int clients, int width, int height, double fps)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (width <= 0) return;
                SessionInfo.Text = string.Format("{0}: {1}   ·   {2}×{3}   ·   {4:0} FPS",
                    I18n.T("clients"), clients, width, height, fps);
            }));
        }

        public void OnFileSaved(string path)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                ShowToast("Saved: " + Path.GetFileName(path));
                SoundFx.Play("ok");
            }));
        }

        public void OnCrisp(bool on)
        {
            Dispatcher.BeginInvoke(new Action(delegate { ShowToast("Crisp: " + (on ? "ON" : "OFF")); }));
        }

        public void OnNote(string message)
        {
            Dispatcher.BeginInvoke(new Action(delegate { ShowToast(message); }));
        }

        /* ================= chrome ================= */

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == Win32.WM_CLIPBOARDUPDATE) OnLocalClipboardChanged();
            return IntPtr.Zero;
        }

        private void OnLocalClipboardChanged()
        {
            if (!_clipOn || _session == null || !_session.IsAuthed) return;
            if ((DateTime.UtcNow - _clipEcho).TotalSeconds < 1.5) return;
            try
            {
                if (!Clipboard.ContainsText()) return;
                string text = Clipboard.GetText();
                if (string.IsNullOrEmpty(text)) return;
                _clipEcho = DateTime.UtcNow;
                Task ignored = _session.SendClipboardAsync(text);
            }
            catch (Exception) { }
        }

        private void OnTitleBarDrag(object sender, MouseButtonEventArgs e)
        {
            if (IsInteractive(e.OriginalSource)) return;
            try { DragMove(); } catch (Exception) { }
        }

        private static bool IsInteractive(object source)
        {
            DependencyObject node = source as DependencyObject;
            while (node != null)
            {
                if (node is Button || node is ToggleButton || node is TextBox) return true;
                try
                {
                    if (node is Visual || node is System.Windows.Media.Media3D.Visual3D) node = VisualTreeHelper.GetParent(node);
                    else node = LogicalTreeHelper.GetParent(node);
                }
                catch (Exception)
                {
                    return false;
                }
            }
            return false;
        }

        private void OnMinimizeClick(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void OnCloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void OnThemeClick(object sender, RoutedEventArgs e)
        {
            ApplyTheme(!_dark, true);
            SaveSettings();
        }

        private void OnSoundClick(object sender, RoutedEventArgs e)
        {
            _soundOn = !_soundOn;
            SoundFx.Enabled = _soundOn;
            SoundBtn.Content = _soundOn ? "\uE767" : "\uE74F";
            SoundFx.Play("tap");
            SaveSettings();
        }

        private void OnLangClick(object sender, RoutedEventArgs e)
        {
            ContextMenu menu = new ContextMenu();
            for (int i = 0; i < I18n.Codes.Length; i++)
            {
                MenuItem item = new MenuItem();
                item.Header = I18n.Names[i];
                item.Tag = I18n.Codes[i];
                item.IsChecked = I18n.Codes[i] == _lang;
                item.Click += OnLanguagePicked;
                menu.Items.Add(item);
            }
            menu.PlacementTarget = LangBtn;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private void OnLanguagePicked(object sender, RoutedEventArgs e)
        {
            MenuItem item = sender as MenuItem;
            if (item == null) return;
            ApplyLanguage((string)item.Tag, true);
        }

        private void ApplyLanguage(string code, bool persist)
        {
            I18n.SetLanguage(code);
            _lang = I18n.Current;

            SubText.Text = I18n.T("sub");
            IdLabel.Text = I18n.T("id");
            IdValue.Text = FormatGroup(_deviceId, 3);
            PinLine.Text = I18n.T("pin") + ": " + FormatGroup(_pin, 3);
            PinSaveBtn.Content = "OK";
            CopyText.Text = I18n.T("copy");
            MouseKbText.Text = I18n.T("mouseKb");
            ClipText.Text = I18n.T("clipboard");
            FooterSession.Text = I18n.T("session");
            FooterPrivacy.Text = I18n.T("privacy");
            AccessBtn.Content = I18n.T(_active ? "stop" : "start");
            UpdatePlan();
            UpdateStatus(_session != null);

            if (persist)
            {
                SaveSettings();
                SoundFx.Play("tap");
            }
        }

        private void ApplyTheme(bool dark, bool play)
        {
            _dark = dark;
            Theme.Apply(dark);
            Theme.Attach(this);
            ThemeBtn.Content = dark ? "\uE706" : "\uE708";
            if (play) SoundFx.Play("tap");
        }

        private void UpdateStatus(bool online)
        {
            string text;
            Brush fg;
            Brush bg;

            if (!_active)
            {
                text = I18n.T("offline");
                fg = (Brush)FindResource("FaintBrush");
                bg = (Brush)FindResource("HoverBrush");
            }
            else if (!online)
            {
                text = string.IsNullOrEmpty(_statusError) ? I18n.T("starting") : Clip(_statusError, 46);
                fg = (Brush)FindResource("Accent2Brush");
                bg = (Brush)FindResource("AccentSoftBrush");
            }
            else
            {
                text = I18n.T("online");
                fg = (Brush)FindResource("GoodBrush");
                bg = (Brush)FindResource("GoodSoftBrush");
            }

            StatusText.Text = text;
            StatusText.Foreground = fg;
            StatusChip.Background = bg;
            StatusChip.BorderBrush = fg;
            StatusDot.Fill = fg;
            AccessBtn.Content = I18n.T(_active ? "stop" : "start");
        }

        private void UpdatePlan()
        {
            bool pro = _store.IsPro;
            PlanText.Text = I18n.T(pro ? "pro" : "free");
            PlanChip.Background = (Brush)FindResource(pro ? "GoodSoftBrush" : "AccentSoftBrush");
            PlanText.Foreground = (Brush)FindResource(pro ? "GoodBrush" : "Accent2Brush");
            PlanChip.Cursor = _store.Packaged ? Cursors.Arrow : Cursors.Hand;
            PlanChip.ToolTip = _store.Packaged ? null : "Dev Pro test mode";
            StoreBtn.Visibility = pro ? Visibility.Collapsed : Visibility.Visible;
            StoreBtn.Content = I18n.T("upgrade");
            ProHint.Text = I18n.T("proHint");
            DropHint.Text = pro ? I18n.T("dropHint") : string.Empty;
            PinModeBtn.Visibility = pro ? Visibility.Visible : Visibility.Collapsed;
            if (!pro)
            {
                PinEditBox.Visibility = Visibility.Collapsed;
                PinSaveBtn.Visibility = Visibility.Collapsed;
            }
            if (pro) SetupTray();
        }

        private void OnStoreState(bool pro)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (pro) ApplyPinForPlan();
                UpdatePlan();
                if (_active) StartAccessAsync(false);
            }));
        }

        private void OnStoreClick(object sender, RoutedEventArgs e)
        {
            _store.Purchase();
            if (!_store.Packaged)
            {
                try { Process.Start("ms-windows-store://pdp/?productid=" + StoreService.ProAddOnId); }
                catch (Exception) { }
            }
        }

        private void OnCopyClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(InstantLink);
                ShowToast(I18n.T("copied"));
                SoundFx.Play("tap");
            }
            catch (Exception) { }
        }

        private void OnUrlClick(object sender, MouseButtonEventArgs e)
        {
            try { Process.Start(_config.Site); } catch (Exception) { }
        }

        private void OnPrivacyClick(object sender, MouseButtonEventArgs e)
        {
            try { Process.Start(_config.Site.TrimEnd('/') + "/privacy.html"); } catch (Exception) { }
        }

        private void OnPlanChipClick(object sender, MouseButtonEventArgs e)
        {
            if (_store.Packaged) return;
            bool next = !_store.IsPro;
            try { File.WriteAllText(DevProPath, next ? "1" : "0"); }
            catch (Exception) { }
            _store.SetPro(next);
            ShowToast("Dev Pro: " + (next ? "ON" : "OFF"));
        }

        private void OnPinEditToggle(object sender, RoutedEventArgs e)
        {
            bool show = PinEditBox.Visibility != Visibility.Visible;
            PinEditBox.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            PinSaveBtn.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (show)
            {
                PinEditBox.Text = _permPin;
                PinEditBox.Focus();
            }
        }

        private void OnPinSaveClick(object sender, RoutedEventArgs e)
        {
            if (!_store.IsPro) return;

            string digits = OnlyDigits(PinEditBox.Text);
            if (digits.Length == 0)
            {
                _permPin = string.Empty;
                _pin = GenerateDigits(6);
            }
            else if (digits.Length != 6)
            {
                ShowToast("PIN: 6 digits");
                return;
            }
            else
            {
                _permPin = digits;
                _pin = digits;
            }

            PinEditBox.Visibility = Visibility.Collapsed;
            PinSaveBtn.Visibility = Visibility.Collapsed;
            SaveSettings();
            RefreshQr();
            ShowToast(_permPin.Length == 6 ? "PIN saved" : "PIN reset");
            if (_active) StartAccessAsync(false);
        }

        private string InstantLink
        {
            get
            {
                return _config.Site.TrimEnd('/') + "/#id=" + _deviceId + "&pin=" + _pin;
            }
        }

        /* ================= files ================= */

        private void OnDragOver(object sender, DragEventArgs e)
        {
            e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        }

        private void OnDrop(object sender, DragEventArgs e)
        {
            string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
            if (files == null || files.Length == 0) return;
            if (!_store.IsPro)
            {
                ShowToast(I18n.T("proHint"));
                return;
            }
            if (_session == null) return;
            Task ignored = _session.SendFileAsync(files[0]);
        }

        /* ================= tray ================= */

        private void SetupTray()
        {
            if (_tray != null) return;
            try
            {
                _tray = new Forms.NotifyIcon();
                System.Drawing.Icon icon = null;
                try
                {
                    icon = System.Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName);
                }
                catch (Exception) { }
                if (icon == null) icon = System.Drawing.SystemIcons.Application;
                _trayIcon = icon;
                _tray.Icon = icon;
                _tray.Text = "Link Control";
                _tray.Visible = true;
                _tray.DoubleClick += delegate { RestoreWindow(); };

                Forms.ContextMenu menu = new Forms.ContextMenu();
                menu.MenuItems.Add("Open", delegate { RestoreWindow(); });
                menu.MenuItems.Add("Exit", delegate { _reallyExit = true; Close(); });
                _tray.ContextMenu = menu;
            }
            catch (Exception) { }
        }

        private void RestoreWindow()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        /* ================= helpers ================= */

        private void ShowToast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            ToastText.Text = message;
            Toast.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void OnToastTick(object sender, EventArgs e)
        {
            _toastTimer.Stop();
            Toast.Visibility = Visibility.Collapsed;
        }

        private void RefreshQr()
        {
            string url = InstantLink;
            UrlText.Text = _config.Site.Replace("https://", "").Replace("http://", "").TrimEnd('/');
            PinLine.Text = I18n.T("pin") + ": " + FormatGroup(_pin, 3);
            try
            {
                bool[,] modules = QrCode.Encode(url);
                QrImage.Source = RenderQr(modules, 6);
            }
            catch (Exception) { }
        }

        private static BitmapSource RenderQr(bool[,] modules, int scale)
        {
            int size = modules.GetLength(0);
            int quiet = 4;
            int total = (size + quiet * 2) * scale;
            byte[] pixels = new byte[total * total * 4];

            for (int i = 0; i < pixels.Length; i += 4)
            {
                pixels[i] = 255;
                pixels[i + 1] = 255;
                pixels[i + 2] = 255;
                pixels[i + 3] = 255;
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (!modules[x, y]) continue;
                    int px = (x + quiet) * scale;
                    int py = (y + quiet) * scale;
                    for (int dy = 0; dy < scale; dy++)
                    {
                        int row = ((py + dy) * total + px) * 4;
                        for (int dx = 0; dx < scale; dx++)
                        {
                            pixels[row + dx * 4] = 0x0B;
                            pixels[row + dx * 4 + 1] = 0x13;
                            pixels[row + dx * 4 + 2] = 0x22;
                        }
                    }
                }
            }

            BitmapSource source = BitmapSource.Create(total, total, 96, 96, PixelFormats.Bgra32, null, pixels, total * 4);
            source.Freeze();
            return source;
        }

        private static string GenerateDigits(int count)
        {
            byte[] buffer = new byte[count];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(buffer);
            }
            char[] chars = new char[count];
            chars[0] = (char)('1' + buffer[0] % 9);
            for (int i = 1; i < count; i++) chars[i] = (char)('0' + buffer[i] % 10);
            return new string(chars);
        }

        private static string FormatGroup(string digits, int group)
        {
            if (string.IsNullOrEmpty(digits)) return string.Empty;
            System.Text.StringBuilder builder = new System.Text.StringBuilder(digits.Length + 2);
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && i % group == 0) builder.Append(' ');
                builder.Append(digits[i]);
            }
            return builder.ToString();
        }

        private static bool IsDigits(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] < '0' || value[i] > '9') return false;
            }
            return true;
        }

        private static string Clip(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text.Length <= max ? text : text.Substring(0, max - 1) + "…";
        }

        private static string LoadDeviceId()
        {
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LinkControl");
            Directory.CreateDirectory(root);
            string path = Path.Combine(root, "device.id");
            try
            {
                if (File.Exists(path))
                {
                    string stored = File.ReadAllText(path).Trim();
                    if (stored.Length == 9 && IsDigits(stored)) return stored;
                }
            }
            catch (Exception) { }

            string id = GenerateDigits(9);
            try { File.WriteAllText(path, id); } catch (Exception) { }
            return id;
        }

        private string SettingsPath
        {
            get
            {
                string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LinkControl");
                Directory.CreateDirectory(root);
                return Path.Combine(root, "settings.ini");
            }
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return;
                string[] lines = File.ReadAllLines(SettingsPath);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    int split = line.IndexOf('=');
                    if (split <= 0) continue;
                    string key = line.Substring(0, split).Trim();
                    string value = line.Substring(split + 1).Trim();
                    if (key == "lang") _lang = value;
                    else if (key == "theme") _dark = value != "light";
                    else if (key == "sound") _soundOn = value != "0";
                    else if (key == "pin") _permPin = value;
                }
            }
            catch (Exception) { }
            SoundFx.Enabled = _soundOn;
            SoundBtn.Content = _soundOn ? "\uE767" : "\uE74F";
        }

        private void SaveSettings()
        {
            try
            {
                File.WriteAllText(SettingsPath,
                    "lang=" + _lang + Environment.NewLine +
                    "theme=" + (_dark ? "dark" : "light") + Environment.NewLine +
                    "sound=" + (_soundOn ? "1" : "0") + Environment.NewLine +
                    "pin=" + _permPin + Environment.NewLine);
            }
            catch (Exception) { }
        }

        private static string OnlyDigits(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            System.Text.StringBuilder builder = new System.Text.StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] >= '0' && value[i] <= '9') builder.Append(value[i]);
            }
            return builder.ToString();
        }

#if LOCAL_CHECK
        private void InitializeComponent() { }
        private Border StatusChip;
        private System.Windows.Shapes.Ellipse StatusDot;
        private TextBlock StatusText;
        private TextBlock SubText;
        private Button SoundBtn;
        private Button LangBtn;
        private Button ThemeBtn;
        private Button MinBtn;
        private Button CloseBtn;
        private Image QrImage;
        private TextBlock IdLabel;
        private TextBlock IdValue;
        private TextBlock PinLine;
        private TextBox PinEditBox;
        private Button PinSaveBtn;
        private Button PinModeBtn;
        private TextBlock UrlText;
        private Button CopyBtn;
        private TextBlock CopyText;
        private TextBlock SessionInfo;
        private TextBlock MouseKbText;
        private ToggleButton MouseToggle;
        private TextBlock ClipText;
        private ToggleButton ClipToggle;
        private Button AccessBtn;
        private Border PlanChip;
        private TextBlock PlanText;
        private TextBlock DropHint;
        private TextBlock ProHint;
        private Button StoreBtn;
        private TextBlock FooterSession;
        private TextBlock FooterPrivacy;
        private Border Toast;
        private TextBlock ToastText;
#endif
    }
}
