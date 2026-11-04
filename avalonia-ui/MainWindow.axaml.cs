using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using System;
using System.Threading.Tasks;
using VK_UI3.Compat;
using VK_UI3.DB;
using VK_UI3.DownloadTrack;
using VK_UI3.Helpers;
using VK_UI3.Services;
using VK_UI3.Services.Player;
using VK_UI3.Views;
using Windows.Win32.Foundation;

namespace VK_UI3
{
    public partial class MainWindow : Window
    {
        internal static HWND hvn;

        public static MainWindow mainWindow { get; set; }
        public static ContentControl contentFrame { get; private set; }
        public static EventHandler updateMica;
        public static EventHandler onRefreshClicked;
        public static WeakEventManager onDownloadClicked = new WeakEventManager();
        public static DownloadFileWithProgress downloadFileWithProgress;

        public bool justClose;
        public EventHandler onBackClicked;

        private TrayIconManager _trayIconManager;
        private bool _closingHandled;

        public DispatcherQueue DispatcherQueue { get; } = DispatcherQueue.GetForCurrentThread();

        public MainWindow()
        {
            InitializeComponent();
            mainWindow = this;
            contentFrame = ContentHost;

            Opened += MainWindow_Opened;
            Closing += MainWindow_Closing;
            Closed += MainWindow_Closed;
            PropertyChanged += MainWindow_PropertyChanged;

            updateMica += OnUpdateMica;
            ApplyBackdrop();

            MediaPlayerService.Initialize(this);
            InitializeShellContent();
        }

        private void MainWindow_Opened(object sender, EventArgs e)
        {
            var handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
            if (handle != IntPtr.Zero)
            {
                hvn = (HWND)handle;
                HotkeyService.Initialize(handle, DispatcherQueue);
            }
        }

        private void MainWindow_PropertyChanged(object sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == WindowStateProperty)
                UpdateMaximizeGlyph();
        }

        private void UpdateMaximizeGlyph()
        {
            if (MaximizeIcon == null)
                return;

            // E923 = restore, E922 = maximize
            MaximizeIcon.Glyph = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
            MaximizeBTN.SetValue(ToolTip.TipProperty,
                WindowState == WindowState.Maximized ? "Свернуть в окно" : "Развернуть");
        }

        private void TitleBar_PointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (e.ClickCount == 1 && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                BeginMoveDrag(e);
            }
        }

        private void TitleBar_DoubleTapped(object sender, TappedEventArgs e)
        {
            if (e.Source is Button or FontIcon { Parent: Button })
                return;
            ToggleMaximize();
        }

        private void MinimizeClick(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeClick(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void CloseClick(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void MainWindow_Closing(object sender, WindowClosingEventArgs e)
        {
            if (justClose || _closingHandled)
                return;

            var hideTray = SettingsTable.GetSetting("hideTray");
            if (hideTray?.settingValue == "1")
            {
                e.Cancel = true;
                HideToTray();
                return;
            }

            _closingHandled = true;
        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            updateMica -= OnUpdateMica;
            try { _trayIconManager?.Dispose(); } catch { }
            _trayIconManager = null;
        }

        private void HideToTray()
        {
            try
            {
                var handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
                if (handle != IntPtr.Zero)
                {
                    _trayIconManager ??= new TrayIconManager(handle, this);
                    _trayIconManager.ShowTrayIconAgain();
                }
            }
            catch
            {
            }

            Hide();
        }

        private void OnUpdateMica(object sender, EventArgs e) => ApplyBackdrop();

        private void ApplyBackdrop()
        {
            try
            {
                var setting = SettingsTable.GetSetting("backDrop");
                var value = setting?.settingValue ?? "acrylic_default";

                switch (value)
                {
                    case "null":
                        TransparencyLevelHint = new[] { WindowTransparencyLevel.None };
                        Background = new SolidColorBrush(Color.FromRgb(0x20, 0x20, 0x20));
                        break;
                    case "mica_base":
                    case "mica_basealt":
                        TransparencyLevelHint = new[] { WindowTransparencyLevel.Mica, WindowTransparencyLevel.AcrylicBlur, WindowTransparencyLevel.None };
                        Background = Brushes.Transparent;
                        break;
                    case "transparent":
                        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent, WindowTransparencyLevel.None };
                        Background = Brushes.Transparent;
                        break;
                    case "acrylic_default":
                    default:
                        TransparencyLevelHint = new[] { WindowTransparencyLevel.AcrylicBlur, WindowTransparencyLevel.Mica, WindowTransparencyLevel.None };
                        Background = new SolidColorBrush(Color.FromArgb(0x01, 0x1F, 0x1F, 0x1F));
                        break;
                }
            }
            catch
            {
                TransparencyLevelHint = new[] { WindowTransparencyLevel.Mica, WindowTransparencyLevel.None };
                Background = Brushes.Transparent;
            }
        }

        private void InitializeShellContent()
        {
            var accounts = AccountsDB.GetAllAccounts();
            if (accounts.Count == 0)
            {
                GoLogin();
            }
            else if (AccountsDB.GetActiveAccount() == null && accounts.Count > 1)
            {
                ContentHost.Content = new Views.LoginWindow.AccountList();
            }
            else
            {
                ContentHost.Content = new MainView();
            }
        }

        public void GoLogin()
        {
            ContentHost.Content = new Views.LoginWindow.Login();
        }

        public Task requstDownloadFFMpegAsync()
        {
            try
            {
                downloadFileWithProgress ??= new DownloadFileWithProgress();
                downloadFileWithProgress.DownloadFile();
                MainWindow_showDownload();
            }
            catch
            {
            }

            return Task.CompletedTask;
        }

        public void MainWindow_showDownload() => DownLoadBTN.IsVisible = true;
        public void MainWindow_hideDownload() => DownLoadBTN.IsVisible = false;
        public void MainWindow_showRefresh() => RefreshBTN.IsVisible = true;
        public void MainWindow_hideRefresh() => RefreshBTN.IsVisible = false;
        public void backBTNShow() => BackBTN.IsVisible = true;
        public void backBTNHide() => BackBTN.IsVisible = false;

        public void ShowTaskFlyOut()
        {
            TasksBTN.Flyout?.ShowAt(TasksBTN);
        }

        public void ShowWindowAgain()
        {
            Show();
            WindowState = WindowState == WindowState.Minimized ? WindowState.Normal : WindowState;
            Activate();
        }

        public void HideFromTaskbar()
        {
            HideToTray();
        }

        public static void onRefreshClickedvoid()
        {
            onRefreshClicked?.Invoke(null, EventArgs.Empty);
        }

        private void BackClick(object sender, RoutedEventArgs e)
        {
            onBackClicked?.Invoke(this, EventArgs.Empty);
        }

        private void RefreshClick_Click(object sender, RoutedEventArgs e)
        {
            onRefreshClickedvoid();
        }

        private void TasksBTN_Click(object sender, RoutedEventArgs e)
        {
            ShowTaskFlyOut();
        }
    }
}
