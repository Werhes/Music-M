using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using System;
using System.Diagnostics;
using System.Reflection;
using VK_UI3.DB;
using VK_UI3.Services;
using VK_UI3.Views;

namespace VK_UI3.Views.Settings
{
    public partial class SettingsPage : UserControl
    {
        private bool _suppress = true;

        public SettingsPage()
        {
            InitializeComponent();
            LoadSettings();
            _suppress = false;
        }

        private void LoadSettings()
        {
            HideTrayToggle.IsChecked = IsOn("hideTray");
            var autoUpdate = SettingsTable.GetSetting("autoUpdateEnabled");
            AutoUpdateCheck.IsChecked = autoUpdate == null || autoUpdate.settingValue != "0";
            NavAnimationsToggle.IsChecked = IsOn("disableNavigationAnimations");
            DiscordToggle.IsChecked = IsOn("DisableDiscordIntegration");

            BetterPlayerToggle.IsChecked = CacheSettingsManager.IsBetterPlayerEnabled();
            DevFeaturesToggle.IsChecked = CacheSettingsManager.IsDevFeaturesEnabled();
            ImageCacheToggle.IsChecked = CacheSettingsManager.IsImageCacheEnabled();
            DownloadQueueToggle.IsChecked = CacheSettingsManager.IsDownloadQueueEnabled();
            AutoClearCacheToggle.IsChecked = CacheSettingsManager.IsAutoClearImageCacheOnStart();
            MemoryCacheToggle.IsChecked = CacheSettingsManager.IsMemoryCacheEnabled();

            MaxDownloadsSlider.Value = CacheSettingsManager.GetMaxConcurrentDownloads();
            MaxDownloadsValue.Text = ((int)MaxDownloadsSlider.Value).ToString();
            MaxFilesSlider.Value = CacheSettingsManager.GetImageCacheMaxFiles();
            MaxFilesValue.Text = ((int)MaxFilesSlider.Value).ToString();
            MemoryTimeSlider.Value = CacheSettingsManager.GetMemoryCacheTimeLiveMinutes();
            MemoryTimeValue.Text = ((int)MemoryTimeSlider.Value).ToString();
            PhotoCacheSlider.Value = CacheSettingsManager.GetPhotoCacheSizeMb();
            PhotoCacheValue.Text = ((int)PhotoCacheSlider.Value).ToString();

            SelectBackdrop(SettingsTable.GetSetting("backDrop")?.settingValue ?? "acrylic_default");

            var version = Assembly.GetExecutingAssembly().GetName().Version;
            VersionText.Text = version == null
                ? ""
                : $"{version.Major}.{version.Minor}.{version.Build}.{version.Revision}";
        }

        private static bool IsOn(string key)
        {
            var setting = SettingsTable.GetSetting(key);
            return setting != null && setting.settingValue == "1";
        }

        private static void SetOn(string key, bool? enabled)
        {
            SettingsTable.SetSetting(key, enabled == true ? "1" : "0");
        }

        private void SelectBackdrop(string key)
        {
            for (var i = 0; i < BackDropCombo.Items.Count; i++)
            {
                if (BackDropCombo.Items[i] is ComboBoxItem item && (item.Tag as string) == key)
                {
                    BackDropCombo.SelectedIndex = i;
                    return;
                }
            }

            BackDropCombo.SelectedIndex = 3;
        }

        private void HideTrayToggle_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (_suppress)
                return;
            SetOn("hideTray", HideTrayToggle.IsChecked);
        }

        private void AutoUpdateCheck_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (_suppress)
                return;
            SetOn("autoUpdateEnabled", AutoUpdateCheck.IsChecked);
        }

        private void NavAnimationsToggle_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (_suppress)
                return;
            SetOn("disableNavigationAnimations", NavAnimationsToggle.IsChecked);
        }

        private void DiscordToggle_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (_suppress)
                return;
            SetOn("DisableDiscordIntegration", DiscordToggle.IsChecked);
        }

        private void BetterPlayerToggle_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (_suppress)
                return;
            CacheSettingsManager.SetBetterPlayerEnabled(BetterPlayerToggle.IsChecked == true);
            MainView.mainView?.UpdateBetterPlayerVisibility();
        }

        private void DevFeaturesToggle_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (_suppress)
                return;
            CacheSettingsManager.SetDevFeaturesEnabled(DevFeaturesToggle.IsChecked == true);
            MainView.mainView?.UpdateDevFeaturesMenuVisibility();
        }

        private void ImageCacheToggle_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (_suppress)
                return;
            CacheSettingsManager.SetImageCacheEnabled(ImageCacheToggle.IsChecked == true);
        }

        private void DownloadQueueToggle_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (_suppress)
                return;
            CacheSettingsManager.SetDownloadQueueEnabled(DownloadQueueToggle.IsChecked == true);
            CacheSettingsManager.ApplyAllCacheSettings();
        }

        private void AutoClearCacheToggle_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (_suppress)
                return;
            CacheSettingsManager.SetAutoClearImageCacheOnStart(AutoClearCacheToggle.IsChecked == true);
        }

        private void MemoryCacheToggle_IsCheckedChanged(object sender, RoutedEventArgs e)
        {
            if (_suppress)
                return;
            CacheSettingsManager.SetMemoryCacheEnabled(MemoryCacheToggle.IsChecked == true);
        }

        private void MaxDownloadsSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            var value = (int)e.NewValue;
            if (MaxDownloadsValue != null)
                MaxDownloadsValue.Text = value.ToString();
            if (_suppress)
                return;
            CacheSettingsManager.SetMaxConcurrentDownloads(value);
            CacheSettingsManager.ApplyAllCacheSettings();
        }

        private void MaxFilesSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            var value = (int)e.NewValue;
            if (MaxFilesValue != null)
                MaxFilesValue.Text = value.ToString();
            if (_suppress)
                return;
            CacheSettingsManager.SetImageCacheMaxFiles(value);
        }

        private void MemoryTimeSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            var value = (int)e.NewValue;
            if (MemoryTimeValue != null)
                MemoryTimeValue.Text = value.ToString();
            if (_suppress)
                return;
            CacheSettingsManager.SetMemoryCacheTimeLiveMinutes(value);
        }

        private void PhotoCacheSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            var value = (int)e.NewValue;
            if (PhotoCacheValue != null)
                PhotoCacheValue.Text = value.ToString();
            if (_suppress)
                return;
            CacheSettingsManager.SetPhotoCacheSizeMb(value);
        }

        private void BackDropCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppress)
                return;
            if (BackDropCombo.SelectedItem is not ComboBoxItem item)
                return;

            SettingsTable.SetSetting("backDrop", item.Tag as string ?? "acrylic_default");
            global::VK_UI3.MainWindow.updateMica?.Invoke(this, EventArgs.Empty);
        }

        private void ClearCacheButton_Click(object sender, RoutedEventArgs e)
        {
            CacheSettingsManager.ClearImageCache();
            ClearCacheButton.Content = "Кеш очищен";
        }

        private void TelegramLink_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo("https://t.me/music_m_rework") { UseShellExecute = true });
            }
            catch
            {
            }
        }
    }
}
