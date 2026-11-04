using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using System;
using System.Linq;
using System.Threading.Tasks;
using VK_UI3.DB;
using VK_UI3.DownloadTrack;
using VK_UI3.Helpers;
using VK_UI3.Helpers.Animations;
using VK_UI3.Services;
using VK_UI3.Services.Player;
using VK_UI3.Views;
using VK_UI3.VKs;
using VK_UI3.VKs.IVK;
using Windows.Media.Playback;
using Windows.Storage.Pickers;
using static VK_UI3.Views.SectionView;

namespace VK_UI3.Controllers
{
    /// <summary>
    /// Альфа-плеер в стиле MusicX для нижней панели (порт Avalonia).
    /// </summary>
    public partial class BetterPlayer : UserControl
    {
        private AnimationsChangeImage _coverChanger;
        private bool _isSeeking;
        private bool _isUpdatingVolume;
        private bool _suppressEvents;
        private bool _repeatEnabled;
        private bool _shuffleEnabled;
        private bool _liked;
        private bool _userToggled;
        private string _currentAudioKey;
        private readonly DispatcherQueue _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        public BetterPlayer()
        {
            InitializeComponent();
            AttachedToVisualTree += BetterPlayer_Attached;
            DetachedFromVisualTree += BetterPlayer_Detached;
        }

        private void BetterPlayer_Attached(object sender, VisualTreeAttachmentEventArgs e)
        {
            _coverChanger = new AnimationsChangeImage(CoverImage, _dispatcherQueue);

            MediaPlayerService.AudioPlayedChangeEvent += OnAudioPlayedChange;
            MediaPlayerService.PositionChanged += OnPositionChanged;
            MediaPlayerService.VolumeChanged += OnVolumeChanged;
            MediaPlayerService.MediaPlayer.CurrentStateChanged += OnCurrentStateChanged;
            FlyOutControl.Opened += FlyOutControl_Opened;

            ProgressSlider.PropertyChanged += ProgressSlider_OnPropertyChanged;
            VolumeSlider.PropertyChanged += VolumeSlider_OnPropertyChanged;

            RefreshTrackInfo();
            VolumeSlider.Value = MediaPlayerService.Volume;
            UpdatePlayButton();
            UpdateVisibility();
        }

        private void BetterPlayer_Detached(object sender, VisualTreeAttachmentEventArgs e)
        {
            MediaPlayerService.AudioPlayedChangeEvent -= OnAudioPlayedChange;
            MediaPlayerService.PositionChanged -= OnPositionChanged;
            MediaPlayerService.VolumeChanged -= OnVolumeChanged;
            MediaPlayerService.MediaPlayer.CurrentStateChanged -= OnCurrentStateChanged;
            FlyOutControl.Opened -= FlyOutControl_Opened;
            ProgressSlider.PropertyChanged -= ProgressSlider_OnPropertyChanged;
            VolumeSlider.PropertyChanged -= VolumeSlider_OnPropertyChanged;
        }

        private void FlyOutControl_Opened(object sender, object e)
        {
            FlyOutControl.dataTrack = MediaPlayerService.PlayingTrack;
        }

        private void OnAudioPlayedChange(object sender, EventArgs e)
        {
            _dispatcherQueue.TryEnqueue(() =>
            {
                RefreshTrackInfo();
                UpdateVisibility();
            });
        }

        private void UpdateVisibility()
        {
            if (!CacheSettingsManager.IsBetterPlayerEnabled())
            {
                IsVisible = false;
                return;
            }

            bool hasTrack = MediaPlayerService.PlayingTrack?.audio != null;
            IsVisible = hasTrack;
        }

        private void SetLikeVisual(bool liked)
        {
            LikeIconOutline.IsVisible = !liked;
            LikeIconFill.IsVisible = liked;
        }

        private void ResetLikeState()
        {
            _liked = false;
            SetLikeVisual(false);
        }

        private void RefreshTrackInfo()
        {
            var audio = MediaPlayerService.PlayingTrack?.audio;
            if (audio == null)
                return;

            TitleText.Text = audio.Title ?? string.Empty;
            ArtistText.Text = audio.Artist ?? string.Empty;

            string thumb = audio.Album?.Thumb?.Photo600
                         ?? audio.Album?.Thumb?.Photo300
                         ?? audio.Album?.Thumb?.Photo270
                         ?? audio.Album?.Thumb?.Photo68
                         ?? audio.Album?.Thumb?.Photo34;
            if (!string.IsNullOrEmpty(thumb) && thumb != "null")
                _coverChanger?.ChangeImageWithAnimation(thumb);

            var session = MediaPlayerService.MediaPlayer.PlaybackSession;
            double duration = session?.NaturalDuration.TotalSeconds ?? 0;
            _suppressEvents = true;
            ProgressSlider.Maximum = duration > 0 ? duration : 1;
            ProgressSlider.Value = 0;
            _suppressEvents = false;
            DurationText.Text = Format(session?.NaturalDuration);
            PositionText.Text = "0:00";

            ResetLikeState();
            _ = ApplyLikedStateAsync();
            UpdatePlayButton();
        }

        private async Task ApplyLikedStateAsync()
        {
            var audio = MediaPlayerService.PlayingTrack?.audio;
            if (audio == null)
                return;

            string key = $"{audio.OwnerId}_{audio.Id}";
            if (_currentAudioKey == key)
                return;

            _currentAudioKey = key;
            _userToggled = false;

            try
            {
                bool liked = await VK.IsAudioLiked(audio.Id, audio.OwnerId);
                if (_userToggled)
                    return;

                _liked = liked;
                SetLikeVisual(liked);
            }
            catch
            {
                if (_userToggled)
                    return;

                _liked = false;
                SetLikeVisual(false);
            }
        }

        private void OnPositionChanged(object sender, TimeSpan e)
        {
            _dispatcherQueue.TryEnqueue(() =>
            {
                if (_isSeeking)
                    return;

                _suppressEvents = true;
                ProgressSlider.Value = Math.Min(e.TotalSeconds, ProgressSlider.Maximum);
                _suppressEvents = false;
                PositionText.Text = Format(e);
            });
        }

        private void OnVolumeChanged(object sender, VolumeChangedEventArgs e)
        {
            _dispatcherQueue.TryEnqueue(() =>
            {
                _isUpdatingVolume = true;
                VolumeSlider.Value = e.Volume;
                _isUpdatingVolume = false;
            });
        }

        private void OnCurrentStateChanged(MediaPlayer sender, object args)
        {
            _dispatcherQueue.TryEnqueue(UpdatePlayButton);
        }

        private void UpdatePlayButton()
        {
            if (MediaPlayerService.MediaPlayer.PlaybackSession.PlaybackState == MediaPlaybackState.Playing)
                PlayPauseIcon.Glyph = "\uE103";
            else
                PlayPauseIcon.Glyph = "\uE102";
        }

        private void PlayPauseBtn_Click(object sender, RoutedEventArgs e)
        {
            var mp = MediaPlayerService.MediaPlayer;
            if (mp.PlaybackSession.PlaybackState == MediaPlaybackState.Playing)
                mp.Pause();
            else
                mp.Play();
        }

        private void NextBtn_Click(object sender, RoutedEventArgs e) => MediaPlayerService.PlayNextTrack();

        private void PrevBtn_Click(object sender, RoutedEventArgs e) => MediaPlayerService.PlayPreviousTrack();

        private void ShuffleBtn_Click(object sender, RoutedEventArgs e)
        {
            _shuffleEnabled = !_shuffleEnabled;
            ShuffleIcon.Opacity = _shuffleEnabled ? 1.0 : 0.4;
        }

        private void RepeatBtn_Click(object sender, RoutedEventArgs e)
        {
            _repeatEnabled = !_repeatEnabled;
            RepeatIcon.Opacity = _repeatEnabled ? 1.0 : 0.4;
            try
            {
                MediaPlayerService.MediaPlayer.IsLoopingEnabled = _repeatEnabled;
            }
            catch
            {
            }
        }

        private async void LikeBtn_Click(object sender, RoutedEventArgs e)
        {
            var audio = MediaPlayerService.PlayingTrack?.audio;
            if (audio == null)
                return;

            _userToggled = true;
            bool targetLiked = !_liked;
            _liked = targetLiked;
            SetLikeVisual(targetLiked);

            try
            {
                var vkService = VK.vkService;
                if (targetLiked)
                    await vkService.AudioAddAsync((long)audio.Id, (long)audio.OwnerId);
                else
                    await vkService.AudioDeleteAsync((long)audio.Id, (long)audio.OwnerId);
            }
            catch
            {
            }
        }

        private void LyricsBtn_Click(object sender, RoutedEventArgs e)
        {
            MainView.mainView?.ToggleLyricsPanel();
        }

        private void QueueBtn_Click(object sender, RoutedEventArgs e)
        {
            MainView.mainView?.TogglePlayNowPanel();
        }

        private void Title_PointerPressed(object sender, PointerPressedEventArgs e)
        {
            var audio = MediaPlayerService.PlayingTrack?.audio;
            if (audio?.Album != null)
                MainView.OpenSection(audio.Album.Id.ToString(), SectionType.None);
        }

        private void Artist_PointerPressed(object sender, PointerPressedEventArgs e)
        {
            var audio = MediaPlayerService.PlayingTrack?.audio;
            if (audio?.MainArtists?.FirstOrDefault() is { } artist)
                MainView.OpenSection(artist.Id.ToString(), SectionType.Artist);
        }

        // XAML handlers kept for markup compile; real logic in PropertyChanged filters below.
        private void ProgressSlider_PropertyChanged(object sender, AvaloniaPropertyChangedEventArgs e) { }
        private void VolumeSlider_PropertyChanged(object sender, AvaloniaPropertyChangedEventArgs e) { }

        private void ProgressSlider_OnPropertyChanged(object sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property != RangeBase.ValueProperty || _suppressEvents)
                return;

            _isSeeking = true;
            try
            {
                var session = MediaPlayerService.MediaPlayer.PlaybackSession;
                if (session != null && session.NaturalDuration > TimeSpan.Zero)
                {
                    double newValue = (double)e.NewValue;
                    session.Position = TimeSpan.FromSeconds(newValue);
                    PositionText.Text = Format(session.Position);
                }
            }
            finally
            {
                _isSeeking = false;
            }
        }

        private void VolumeSlider_OnPropertyChanged(object sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property != RangeBase.ValueProperty || _isUpdatingVolume)
                return;
            MediaPlayerService.Volume = (double)e.NewValue;
        }

        private void FullScreenBtn_Click(object sender, RoutedEventArgs e)
        {
            new FullScreenWindow().ActivateWinUi();
        }

        private void Cover_PointerPressed(object sender, PointerPressedEventArgs e)
        {
            new FullScreenWindow().ActivateWinUi();
        }

        private async void DownloadBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var playingTrack = MediaPlayerService.PlayingTrack;
                if (playingTrack?.audio == null)
                    return;

                var folderPicker = new FolderPicker();
                folderPicker.FileTypeFilter.Add("*");

                WinRT.Interop.InitializeWithWindow.Initialize(folderPicker, (IntPtr)MainWindow.hvn);

                Windows.Storage.StorageFolder folder = await folderPicker.PickSingleFolderAsync();
                if (folder == null)
                    return;

                PathTable.AddPath(folder.Path);

                IVKGetAudio iVKGetAudio = new SimpleAudio(_dispatcherQueue)
                {
                    name = playingTrack.audio.Title,
                    itsAll = true,
                    countTracks = 1
                };
                iVKGetAudio.listAudio.Add(playingTrack);

                _ = Task.Run(() =>
                {
                    new PlayListDownload(iVKGetAudio, folder.Path, _dispatcherQueue, true);
                });
            }
            catch
            {
            }
        }

        private static string Format(TimeSpan? ts)
        {
            if (ts == null || ts.Value <= TimeSpan.Zero)
                return "0:00";
            var t = ts.Value;
            return t.Hours > 0
                ? $"{t.Hours}:{t.Minutes:00}:{t.Seconds:00}"
                : $"{t.Minutes}:{t.Seconds:00}";
        }
    }
}
