using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using VK_UI3.DB;
using VK_UI3.DownloadTrack;
using VK_UI3.Helpers;
using VK_UI3.Views;
using VK_UI3.Views.Tasks;
using VK_UI3.VKs;
using VK_UI3.VKs.IVK;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Pickers;
using static VK_UI3.Views.SectionView;

namespace VK_UI3.Controls
{
    public partial class AudioControlFlyOut : UserControl
    {
        public ExtendedAudio dataTrack { get; set; }
        public event EventHandler<object> Opened;

        private readonly Flyout _flyout = new();
        private readonly DispatcherQueue _dispatcherQueue = DispatcherQueue.GetForCurrentThread();
        private bool waitDisliked;

        public AudioControlFlyOut()
        {
            InitializeComponent();
            _flyout.Content = this;
            _flyout.Opened += (_, _) =>
            {
                if (dataTrack == null)
                {
                    _flyout.Hide();
                    return;
                }
                updateUIFlyOut();
                Opened?.Invoke(this, EventArgs.Empty);
            };
        }

        public void ShowAt(Control target)
        {
            if (dataTrack == null)
                return;
            updateUIFlyOut();
            Opened?.Invoke(this, EventArgs.Empty);
            if (target != null)
                _flyout.ShowAt(target);
        }

        public void updateUIFlyOut()
        {
            if (dataTrack?.audio == null)
                return;

            TrackTitleText.Text = $"{dataTrack.audio.Artist} — {dataTrack.audio.Title}";
            bool isOwner = dataTrack.audio.OwnerId == AccountsDB.activeAccount.id;

            EditTrack.IsVisible = dataTrack.audio.Release_audio_id == null && isOwner;

            if (dataTrack.iVKGetAudio is PlayListVK)
                AddRemove.Content = "Добавить к себе";
            else
                AddRemove.Content = isOwner ? "Удалить" : "Добавить к себе";

            if (dataTrack.iVKGetAudio is PlayListVK)
            {
                AddRemoveMass.IsVisible = true;
                DelRemoveMass.IsVisible = false;
            }
            else
            {
                bool isNowOwnerNo = false, isNowOwner = false;
                foreach (var item in dataTrack.iVKGetAudio.getSelectedList())
                {
                    if (item.audio.OwnerId == AccountsDB.activeAccount.id) isNowOwner = true;
                    else isNowOwnerNo = true;
                    if (isNowOwner || isNowOwnerNo) break;
                }
                AddRemoveMass.IsVisible = isNowOwnerNo;
                DelRemoveMass.IsVisible = isNowOwner;
            }

            if (dataTrack.iVKGetAudio is PlayListVK pl && pl.playlist.Permissions.Edit)
            {
                RemovePlayList.IsVisible = true;
                RemovePlayListMass.IsVisible = dataTrack.iVKGetAudio.getSelectedList().Any();
            }
            else
            {
                RemovePlayList.IsVisible = false;
                RemovePlayListMass.IsVisible = false;
            }

            AddArtistIgnore.IsVisible = !string.IsNullOrEmpty(dataTrack.audio.Artist);
            if (AddArtistIgnore.IsVisible)
            {
                AddArtistIgnore.Content = new SkipPerformerDB().skipIsSet(dataTrack.audio.Artist)
                    ? "Не пропускать треки исполнителя"
                    : "Пропускать треки исполнителя";
            }

            FlyGoAlbum.IsVisible = dataTrack.audio.Album != null;
            SetIconDislike();

            var hasSelection = dataTrack.iVKGetAudio.getSelectedList().Any();
            FirstSeparator.IsVisible = SecondSeparator.IsVisible = DeselectAllBtn.IsVisible = hasSelection;
            if (!hasSelection)
            {
                AddRemoveMass.IsVisible = DelRemoveMass.IsVisible = false;
                RemovePlayListMass.IsVisible = false;
            }
        }

        private void SetIconDislike()
        {
            var key = dataTrack.audio.Dislike ? "FilledDislike" : "Dislike";
            if (Application.Current?.Resources.TryGetValue(key, out var res) == true && res is string pathData)
            {
                try { IconDis.Data = StreamGeometry.Parse("M" + pathData.Trim()); }
                catch { }
            }
        }

        private void EditTrack_Click(object sender, RoutedEventArgs e) { }

        public async void AddRemove_Click(object sender, RoutedEventArgs e)
        {
            var vkService = VK.vkService;
            if (dataTrack.audio.OwnerId == AccountsDB.activeAccount.id && dataTrack.iVKGetAudio is not PlayListVK)
            {
                await vkService.AudioDeleteAsync((long)dataTrack.audio.Id, (long)dataTrack.audio.OwnerId);
                _dispatcherQueue.TryEnqueue(() => dataTrack.iVKGetAudio.DeleteTrackFromList(dataTrack));
            }
            else
                vkService.AudioAddAsync((long)dataTrack.audio.Id, (long)dataTrack.audio.OwnerId);
        }

        public void AddArtistIgnore_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(dataTrack.audio.Artist)) return;
            var skipPerf = new SkipPerformerDB();
            if (skipPerf.skipIsSet(dataTrack.audio.Artist))
                skipPerf.DelPerformer(dataTrack.audio.Artist);
            else
                skipPerf.createSkip(dataTrack.audio.Artist);
            updateUIFlyOut();
        }

        private async void RemovePlayList_Click(object sender, RoutedEventArgs e)
        {
            if (dataTrack.iVKGetAudio is not PlayListVK) return;
            _ = Task.Run(async () =>
            {
                if (await VK.deleteFromPlaylist((long)dataTrack.audio.Id, (long)dataTrack.audio.OwnerId,
                        (dataTrack.iVKGetAudio as PlayListVK).playlist.Id))
                    _dispatcherQueue.TryEnqueue(() => dataTrack.iVKGetAudio.DeleteTrackFromList(dataTrack));
            });
        }

        private void ShowAsse_Click(object sender, RoutedEventArgs e)
        {
            var rec = new Recommendations(dataTrack.audio.FullId, _dispatcherQueue)
            {
                name = $"Похоже на \"{dataTrack.audio.Title}\" от {dataTrack.audio.Artist}"
            };
            if (dataTrack.audio.Album != null)
            {
                rec.photoUri = new Uri(
                    dataTrack.audio.Album.Thumb.Photo1200 ??
                    dataTrack.audio.Album.Thumb.Photo600 ??
                    dataTrack.audio.Album.Thumb.Photo300 ??
                    dataTrack.audio.Album.Thumb.Photo270 ??
                    dataTrack.audio.Album.Thumb.Photo135 ??
                    dataTrack.audio.Album.Thumb.Photo34 ?? null);
            }
            MainView.OpenIVkAudio(rec);
        }

        private void GoToAlbum_Click(object sender, RoutedEventArgs e)
        {
            MainView.OpenPlayList(dataTrack.audio.Album.Id, dataTrack.audio.Album.OwnerId, dataTrack.audio.Album.AccessKey);
        }

        private async void PickFolderDownload_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var folderPicker = new FolderPicker();
                folderPicker.FileTypeFilter.Add("*");
                WinRT.Interop.InitializeWithWindow.Initialize(folderPicker, MainWindow.hvn);
                var folder = await folderPicker.PickSingleFolderAsync();
                if (folder == null) return;
                PathTable.AddPath(folder.Path);
                var iVKGetAudio = new SimpleAudio(_dispatcherQueue)
                {
                    name = dataTrack.audio.Title,
                    itsAll = true,
                    countTracks = 1
                };
                iVKGetAudio.listAudio.Add(dataTrack);
                _ = Task.Run(() => new PlayListDownload(iVKGetAudio, folder.Path, _dispatcherQueue, true));
            }
            catch { }
        }

        private void CopyLink_Click(object sender, RoutedEventArgs e)
        {
            var dataPackage = new DataPackage();
            dataPackage.SetText($"https://vk.ru/audio{dataTrack.audio.OwnerId}_{dataTrack.audio.Id}");
            Clipboard.SetContent(dataPackage);
        }

        private void DislikeClick(object sender, RoutedEventArgs e)
        {
            if (waitDisliked) return;
            waitDisliked = true;
            _ = Task.Run(async () =>
            {
                if (dataTrack.audio.Dislike)
                {
                    if (await VK.RemoveDislike((long)dataTrack.audio.Id, (long)dataTrack.audio.OwnerId))
                        dataTrack.audio.Dislike = !dataTrack.audio.Dislike;
                }
                else if (await VK.AddDislike((long)dataTrack.audio.Id, (long)dataTrack.audio.OwnerId))
                    dataTrack.audio.Dislike = !dataTrack.audio.Dislike;

                _dispatcherQueue.TryEnqueue(updateUIFlyOut);
                waitDisliked = false;
            });
        }

        private void DeselectAllBtn_Click(object sender, RoutedEventArgs e) => dataTrack.iVKGetAudio.deselectAll();

        private void RemovePlayListMass_Click(object sender, RoutedEventArgs e)
        {
            if (dataTrack.iVKGetAudio is not PlayListVK) return;
            var tasks = new List<Func<Task>>();
            foreach (var item in dataTrack.iVKGetAudio.getSelectedList())
            {
                tasks.Add(async () =>
                {
                    if (await VK.deleteFromPlaylist((long)item.audio.Id, (long)item.audio.OwnerId,
                            (item.iVKGetAudio as PlayListVK).playlist.Id))
                        _dispatcherQueue.TryEnqueue(() => item.iVKGetAudio.DeleteTrackFromList(item));
                });
            }
            new TaskListActions(tasks, tasks.Count, "Удаляю треки из плейлиста...", null, null, 1000);
        }

        private void AddRemoveMass_Click(object sender, RoutedEventArgs e)
        {
            var vkService = VK.vkService;
            var tasks = dataTrack.iVKGetAudio.getSelectedList()
                .Select(item => (Func<Task>)(async () =>
                    await vkService.AudioAddAsync((long)item.audio.Id, (long)item.audio.OwnerId)))
                .ToList();
            new TaskListActions(tasks, tasks.Count, "Добавляю треки в профиль...", null, null, 3500);
        }

        private void DelRemoveMass_Click(object sender, RoutedEventArgs e)
        {
            var vkService = VK.vkService;
            var tasks = new List<Func<Task>>();
            foreach (var item in dataTrack.iVKGetAudio.getSelectedList())
            {
                tasks.Add(async () =>
                {
                    await vkService.AudioDeleteAsync((long)item.audio.Id, (long)item.audio.OwnerId);
                    _dispatcherQueue.TryEnqueue(() => dataTrack.iVKGetAudio.DeleteTrackFromList(item));
                });
            }
            new TaskListActions(tasks, tasks.Count, "Удаляю треки из профиля...", null, null, 1000);
        }
    }
}
