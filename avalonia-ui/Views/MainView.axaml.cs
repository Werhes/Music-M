using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using VK_UI3.Controllers;
using VK_UI3.DB;
using VK_UI3.DownloadTrack;
using VK_UI3.Helpers.Navigation;
using VK_UI3.Services;
using VK_UI3.Views.Settings;
using VK_UI3.VKs.IVK;
using VkNet.Model.Attachments;
using static VK_UI3.Views.SectionView;

namespace VK_UI3.Views
{
    public partial class MainView : UserControl
    {
        public static MainView mainView { get; set; }

        private static ContentControl frame;
        private bool lyrClosed = true;

        public bool PlayNowPanelListCLosed { get; set; } = true;

        public ContentControl ContentFramePublic => ContentFrame;

        public MainView()
        {
            InitializeComponent();
            mainView = this;
            frame = ContentFrame;

            AttachedToVisualTree += MainView_AttachedToVisualTree;
            DetachedFromVisualTree += MainView_DetachedFromVisualTree;
        }

        private void MainView_AttachedToVisualTree(object sender, VisualTreeAttachmentEventArgs e)
        {
            if (!new CheckFFmpeg().IsExist())
            {
                MainWindow.mainWindow?.requstDownloadFFMpegAsync();
            }

            MainWindow.mainWindow.onBackClicked += BackHandler;
            UpdateDevFeaturesMenuVisibility();
            UpdateBetterPlayerVisibility();
            MainWindow.mainWindow?.MainWindow_showRefresh();

            if (ContentFrame.Content == null)
            {
                NavMenu.SelectedIndex = 0;
                if (ContentFrame.Content == null)
                    OpenMyPage(SectionType.MyListAudio);
            }
        }

        private void MainView_DetachedFromVisualTree(object sender, VisualTreeAttachmentEventArgs e)
        {
            if (MainWindow.mainWindow != null)
            {
                MainWindow.mainWindow.onBackClicked -= BackHandler;
            }
        }

        private void BackHandler(object sender, EventArgs e)
        {
            DispatcherQueue.GetForCurrentThread().TryEnqueue(() =>
            {
                if (ContentFrame.CanGoBack())
                    ContentFrame.GoBack();
                UpdateBackButton();
            });
        }

        private static void UpdateBackButton()
        {
            if (mainView?.ContentFrame == null || MainWindow.mainWindow == null)
                return;

            if (mainView.ContentFrame.CanGoBack())
                MainWindow.mainWindow.backBTNShow();
            else
                MainWindow.mainWindow.backBTNHide();
        }

        private void NavMenu_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (NavMenu.SelectedItem is not ListBoxItem item)
                return;

            switch (item.Tag as string)
            {
                case "my":
                    OpenMyPage(SectionType.MyListAudio);
                    break;
                case "mylists":
                    OpenPlayListLists(null, OpenedPlayList.all);
                    break;
                case "playlists":
                    OpenSection("playlists", SectionType.UserPlayListList);
                    break;
                case "friends":
                    OpenMyPage(SectionType.LoadFriends);
                    break;
                case "attachments":
                    OpenMyPage(SectionType.ConversDialogs);
                    break;
                case "foryou":
                    OpenSection("foryou", SectionType.UserSection);
                    break;
                case "settings":
                    OpenSettingsPage();
                    break;
                case "dev":
                    OpenDevFeaturesPage();
                    break;
            }
        }

        public void UpdateDevFeaturesMenuVisibility()
        {
            bool enabled = CacheSettingsManager.IsDevFeaturesEnabled();
            DispatcherQueue.GetForCurrentThread().TryEnqueue(() =>
            {
                if (DevFeaturesNavItem != null)
                    DevFeaturesNavItem.IsVisible = enabled;
            });
        }

        public void UpdateBetterPlayerVisibility()
        {
            bool enabled = CacheSettingsManager.IsBetterPlayerEnabled();
            DispatcherQueue.GetForCurrentThread().TryEnqueue(() =>
            {
                if (BetterPlayerCtrl == null || StandardPlayerFrame == null)
                    return;
                BetterPlayerCtrl.IsVisible = enabled;
                StandardPlayerFrame.IsVisible = !enabled;
            });
        }

        public void ToggleLyricsPanel()
        {
            if (!PlayNowPanelListCLosed)
                TogglePlayNowPanel();

            lyrClosed = !lyrClosed;
            LyricPage.IsVisible = !lyrClosed;
        }

        public void TogglePlayNowPanel()
        {
            if (!lyrClosed)
                ToggleLyricsPanel();

            PlayNowPanelListCLosed = !PlayNowPanelListCLosed;
            SectionViewPageNowPlayingList.IsVisible = !PlayNowPanelListCLosed;
        }

        internal void setNewPlayingList(IVKGetAudio value)
        {
            if (PlayNowPanelListCLosed || value == null)
                return;
        }

        public void showSearch()
        {
        }

        public void hideSearch()
        {
        }

        public void SearchSetText(string text)
        {
        }

        public void openGenerator(IVKGetAudio iVKGetAudio, string unicID, string genBy = "genBy")
        {
        }

        public void openGenerator(AudioPlaylist playList, string unicID, string genBy = null)
        {
        }

        public static void OpenMyPage(SectionType sectionType)
        {
            ClosePlayNowIfOpen();
            NavigateWait(new WaitParameters { sectionType = sectionType });
        }

        public static void OpenPlayListLists(long? id = null, OpenedPlayList openedPlayList = OpenedPlayList.all)
        {
            ClosePlayNowIfOpen();
            NavigateWait(new WaitParameters
            {
                sectionType = SectionType.UserPlayListList,
                SectionID = (id ?? AccountsDB.activeAccount.id).ToString(),
                openedPlayList = openedPlayList
            });
        }

        public static void OpenIVkAudio(IVKGetAudio iVKGetAudio)
        {
            ClosePlayNowIfOpen();
            NavigateWait(new WaitParameters
            {
                sectionType = SectionType.CustomIVKGetAudio,
                iVKGetAudio = iVKGetAudio
            });
        }

        public static void OpenPlayList(AudioPlaylist playlist)
        {
            ClosePlayNowIfOpen();
            NavigateWait(new WaitParameters
            {
                sectionType = SectionType.PlayList,
                Playlist = playlist
            });
        }

        public static void OpenPlayList(IVKGetAudio iVKGetAudio)
        {
            ClosePlayNowIfOpen();
            NavigateWait(new WaitParameters
            {
                sectionType = SectionType.PlayList,
                iVKGetAudio = iVKGetAudio
            });
        }

        public static void OpenPlayList(long albumID, long albumOwnerID, string albumAccessKey = null)
        {
            ClosePlayNowIfOpen();
            var playlist = new AudioPlaylist
            {
                Id = albumID,
                OwnerId = albumOwnerID,
                AccessKey = albumAccessKey
            };
            NavigateWait(new WaitParameters
            {
                sectionType = SectionType.PlayList,
                Playlist = playlist
            });
        }

        public static void OpenSection(string sectionID, SectionType sectionType = SectionType.None)
        {
            ClosePlayNowIfOpen();
            NavigateWait(new WaitParameters
            {
                SectionID = sectionID,
                sectionType = sectionID == "search" ? SectionType.Search : sectionType
            });
        }

        public static void OpenSearchSection(string searchString)
        {
            ClosePlayNowIfOpen();
            NavigateWait(new WaitParameters
            {
                SectionID = "search",
                searchText = searchString,
                sectionType = SectionType.Search
            });
        }

        public static void OpenSettingsPage()
        {
            mainView?.hideSearch();
            ClosePlayNowIfOpen();
            if (mainView?.ContentFrame == null)
                return;
            mainView.ContentFrame.Navigate(typeof(SettingsPage));
            UpdateBackButton();
        }

        public static void OpenDevFeaturesPage()
        {
            mainView?.hideSearch();
            ClosePlayNowIfOpen();
            if (mainView?.ContentFrame == null)
                return;
            mainView.ContentFrame.Navigate(typeof(DevFeaturesPage));
            UpdateBackButton();
        }

        private static void NavigateWait(WaitParameters args)
        {
            if (mainView?.ContentFrame == null)
                return;
            mainView.ContentFrame.Navigate(typeof(WaitView), args);
            UpdateBackButton();
        }

        private static void ClosePlayNowIfOpen()
        {
            if (mainView != null && !mainView.PlayNowPanelListCLosed)
                mainView.TogglePlayNowPanel();
        }

        public enum OpenedPlayList
        {
            all,
            created,
            followed
        }
    }
}
