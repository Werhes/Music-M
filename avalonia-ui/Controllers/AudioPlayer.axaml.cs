using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Microsoft.Extensions.DependencyInjection;
using MusicX.Services;
using MusicX.Services.Player.Sources;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using VK_UI3.Controls;
using VK_UI3.DB;
using VK_UI3.DiscordRPC;
using VK_UI3.Helpers;
using VK_UI3.Helpers.Animations;
using VK_UI3.Services;
using VK_UI3.Services.Player;
using VK_UI3.Views;
using VK_UI3.VKs.IVK;
using Windows.Media.Playback;

namespace VK_UI3.Controllers
{
    /// <summary>
    /// Audio player control — порт Avalonia.
    /// </summary>
    public partial class AudioPlayer : UserControl, INotifyPropertyChanged
    {
        private readonly DiscordRichPresenceManager discordRichPresenceManager = new DiscordRichPresenceManager();
        private static readonly WeakEventManager TrackDataThisChanged = new WeakEventManager();
        private ListenTogetherStats _listenTogetherStats;
        private bool _isPlayerVisible;
        private readonly DispatcherQueue _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        private AnimationsChangeFontIcon changeIconPlayBTN;
        private AnimationsChangeFontIcon animateFontIcon;
        private AnimationsChangeImage changeImage;
        private AnimationsChangeText changeText;
        private AnimationsChangeText changeText2;
        private AnimationsChangeFontIcon statusAnimate;

        private long _trackPositionMs;
        private long _trackDurationMs;
        private long _sliderPositionMs;
        private bool isManualChange;
        private bool enablinUI;

        private bool isPointerOver;
        private bool isTitleAnimating;
        private bool isArtistAnimating;
        private double titleMarqueeOffset;
        private double artistMarqueeOffset;

        private TranslateTransform _titleTranslate;
        private TranslateTransform _artistTranslate;
        private TranslateTransform TitleTranslate => _titleTranslate;
        private TranslateTransform ArtistTranslate => _artistTranslate;

        // Stub flyout — полный порт AudioControlFlyOut позже
        private readonly AudioControlFlyOut FlyOutControl = new AudioControlFlyOut();

        public static AudioPlayer Current { get; private set; }

        public MediaPlayer MediaPlayer
        {
            get { return MediaPlayerService.MediaPlayer; }
            set { MediaPlayerService.MediaPlayer = value; }
        }

        public static IVKGetAudio iVKGetAudio
        {
            get { return MediaPlayerService.iVKGetAudio; }
            set
            {
                MediaPlayerService.iVKGetAudio = value;
                MainView.mainView?.setNewPlayingList(value);
                NotifyoniVKUpdate();
            }
        }

        public static AudioEqualizer Equalizer
        {
            get { return MediaPlayerService.Equalizer; }
            set { MediaPlayerService.Equalizer = value; }
        }

        public ExtendedAudio TrackDataThis => _TrackDataThisGet().Result;

        public string Thumbnail
        {
            get
            {
                var trackData = TrackDataThis;
                if (trackData?.audio?.Album?.Thumb == null) return "null";
                return trackData.audio.Album.Thumb.Photo600
                     ?? trackData.audio.Album.Thumb.Photo300
                     ?? trackData.audio.Album.Thumb.Photo270
                     ?? trackData.audio.Album.Thumb.Photo68
                     ?? trackData.audio.Album.Thumb.Photo34
                     ?? "null";
            }
        }

        public long TrackPositionMs
        {
            get => _trackPositionMs;
            set
            {
                if (_trackPositionMs != value)
                {
                    _trackPositionMs = value;
                    OnPropertyChanged(nameof(TrackPositionMs));
                }
            }
        }

        public long TrackDurationMs
        {
            get => _trackDurationMs;
            set
            {
                if (_trackDurationMs != value)
                {
                    _trackDurationMs = value;
                    OnPropertyChanged(nameof(TrackDurationMs));
                    if (VolumeSlider != null)
                        VolumeSlider.Maximum = value > 0 ? value : 1;
                }
            }
        }

        public long SliderPositionMs
        {
            get => _sliderPositionMs;
            set
            {
                if (_sliderPositionMs != value)
                {
                    _sliderPositionMs = value;
                    OnPropertyChanged(nameof(SliderPositionMs));
                    if (!isManualChange && VolumeSlider != null)
                        VolumeSlider.Value = value;
                }
            }
        }

        public double simpleAudioBind
        {
            get => MediaPlayerService.MediaPlayer?.Volume * 100 ?? 100;
            set
            {
                var volume = value / 100;
                SettingsTable.SetSetting("Volume", volume.ToString());
                MediaPlayerService.MediaPlayer.Volume = volume;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public AudioPlayer()
        {
            InitializeComponent();
            DataContext = this;
            Current = this;
            AttachedToVisualTree += AudioPlayer_Attached;
            DetachedFromVisualTree += AudioPlayer_Detached;
        }

        private void AudioPlayer_Attached(object sender, VisualTreeAttachmentEventArgs e)
        {
            _titleTranslate = new TranslateTransform();
            _artistTranslate = new TranslateTransform();
            TitleTextBlock.RenderTransform = _titleTranslate;
            ArtistTextBlock.RenderTransform = _artistTranslate;

            animateFontIcon = new AnimationsChangeFontIcon(repeatBTNIcon, _dispatcherQueue);
            changeIconPlayBTN = new AnimationsChangeFontIcon(PlayBTN, _dispatcherQueue);
            changeImage = new AnimationsChangeImage(ImageThumb, _dispatcherQueue);
            changeText = new AnimationsChangeText(ArtistTextBlock, _dispatcherQueue);
            changeText2 = new AnimationsChangeText(TitleTextBlock, _dispatcherQueue);
            statusAnimate = new AnimationsChangeFontIcon(StatusBTNIcon, _dispatcherQueue);

            MediaPlayerService.oniVKUpdate += AudioPlayer_oniVKUpdate;
            MediaPlayerService.AudioPlayedChangeEvent += AudioPlayer_AudioPlayedChange;
            MediaPlayerService.VolumeChanged += MediaPlayerService_VolumeChanged;
            MediaPlayerService.PositionChanged += MediaPlayerService_PositionChanged;
            MediaPlayerService.MediaPlayer.CurrentStateChanged += MediaPlayer_CurrentStateChanged;
            TrackDataThisChanged.AddHandler(AudioPlayer_PropertyChanged);

            var volumeSetting = SettingsTable.GetSetting("Volume");
            if (volumeSetting != null)
                MediaPlayerService.MediaPlayer.Volume = double.Parse(volumeSetting.settingValue);

            try
            {
                _listenTogetherStats = StaticService.Container.GetRequiredService<ListenTogetherStats>();
                _listenTogetherStats.Subscribe();
            }
            catch { }

            setStatusIcon();
            ApplyHiddenButtons();
            UpdatePlayerVisibility();
        }

        private void AudioPlayer_Detached(object sender, VisualTreeAttachmentEventArgs e)
        {
            MediaPlayerService.AudioPlayedChangeEvent -= AudioPlayer_AudioPlayedChange;
            MediaPlayerService.VolumeChanged -= MediaPlayerService_VolumeChanged;
            MediaPlayerService.PositionChanged -= MediaPlayerService_PositionChanged;
            MediaPlayerService.MediaPlayer.CurrentStateChanged -= MediaPlayer_CurrentStateChanged;
            _listenTogetherStats?.Unsubscribe();
        }

        public void ApplyHiddenButtons()
        {
            var hidden = CacheSettingsManager.GetHiddenPlayerButtons();
            _dispatcherQueue.TryEnqueue(() =>
            {
                SetButtonHidden(openFullScreenBTN, "fullscreen", hidden);
                SetButtonHidden(openLirycBTN, "lyrics", hidden);
                SetButtonHidden(OpenEqalizer, "equalizer", hidden);
                SetButtonHidden(goToPlayListBTN, "playlist", hidden);
                SetButtonHidden(TranslatetoStatus, "status", hidden);
                SetButtonHidden(trackDoingBTN, "trackActions", hidden);
                SetButtonHidden(listenTogetherBTN, "listenTogether", hidden);
                SetButtonHidden(repeatBTN, "repeat", hidden);
            });
        }

        private static void SetButtonHidden(Control button, string id, HashSet<string> hidden)
        {
            if (button == null) return;
            button.IsVisible = !hidden.Contains(id);
        }

        private void UpdatePlayerVisibility()
        {
            var hasTrack = MediaPlayerService.PlayingTrack?.audio != null;
            if (hasTrack == _isPlayerVisible) return;
            _isPlayerVisible = hasTrack;
            IsVisible = hasTrack;
        }

        private void AudioPlayer_oniVKUpdate(object sender, EventArgs e) => setButtonPlayNext();

        private void AudioPlayer_AudioPlayedChange(object sender, EventArgs e)
        {
            UpdateTrackInfoDisplay();
            UpdateDiscordState();
            _dispatcherQueue.TryEnqueue(UpdatePlayerVisibility);
        }

        private void MediaPlayerService_VolumeChanged(object sender, Services.Player.VolumeChangedEventArgs e)
            => OnPropertyChanged(nameof(simpleAudioBind));

        private void MediaPlayerService_PositionChanged(object sender, TimeSpan e)
        {
            TrackPositionMs = (long)e.TotalMilliseconds;
            SliderPositionMs = TrackPositionMs;
            _dispatcherQueue.TryEnqueue(UpdateProgressFill);
        }

        private void UpdateProgressFill()
        {
            if (TrackDurationMs > 0 && RootGrid != null)
                RedRectangle.Width = RootGrid.Bounds.Width * TrackPositionMs / TrackDurationMs;
        }

        private void AudioPlayer_PropertyChanged(object sender, EventArgs e)
            => OnPropertyChanged(nameof(TrackDataThis));

        private void Button_Play_Click(object sender, RoutedEventArgs e) => TogglePlayPause();
        private void PreviousBTN_Click(object sender, RoutedEventArgs e) => MediaPlayerService.HandlePreviousTrack();
        private void NextBTN_Click(object sender, RoutedEventArgs e) => PlayNextTrack();
        private void goToPlayList_Click(object sender, RoutedEventArgs e) => MainView.mainView?.TogglePlayNowPanel();
        private void repeatBTN_Click(object sender, RoutedEventArgs e) => CycleRepeatMode();
        private void TranslatetoStatus_Click(object sender, RoutedEventArgs e) => ToggleShareStatus();
        private void openLirycBTN_Click(object sender, RoutedEventArgs e) => MainView.mainView?.ToggleLyricsPanel();
        private void OpenFullScreen_Click(object sender, RoutedEventArgs e) => new FullScreenWindow().ActivateWinUi();
        private void Grid_PointerPressed(object sender, PointerPressedEventArgs e) => MediaPlayerService.NotifyonClickonTrack();

        private void trackDoingBTN_Click(object sender, RoutedEventArgs e)
        {
            if (MediaPlayerService.PlayingTrack == null) return;
            FlyOutControl.dataTrack = TrackDataThis;
            FlyOutControl.ShowAt(sender as Control);
        }

        private void VolumeSlider_PropertyChanged(object sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property != RangeBase.ValueProperty || !isManualChange) return;
            SliderPositionMs = (long)(double)e.NewValue;
            MediaPlayerService.MediaPlayer.PlaybackSession.Position = TimeSpan.FromMilliseconds((double)e.NewValue);
        }

        private async void Page_PointerEntered(object sender, PointerEventArgs e)
        {
            isPointerOver = true;
            isManualChange = true;
            await AnimateSliderTrackAsync(true);
            _ = StartTitleMarqueeIfNeeded();
            _ = StartArtistMarqueeIfNeeded();
        }

        private async void Page_PointerExited(object sender, PointerEventArgs e)
        {
            isPointerOver = false;
            isManualChange = false;
            SliderPositionMs = TrackPositionMs;
            await AnimateSliderTrackAsync(false);
            _ = AnimateTranslate(TitleTranslate, 0, 1);
            _ = AnimateTranslate(ArtistTranslate, 0, 1);
        }

        private async Task AnimateSliderTrackAsync(bool up)
        {
            if (sliderTrackGridUP == null) return;
            Canvas.SetTop(sliderTrackGridUP, up ? -55 : 0);
            sliderTrackGridUP.Opacity = up ? 1 : 0;
            await Task.CompletedTask;
        }

        private void TogglePlayPause()
        {
            switch (MediaPlayerService.MediaPlayer.CurrentState)
            {
                case MediaPlayerState.Playing:
                    MediaPlayerService.MediaPlayer.Pause();
                    break;
                case MediaPlayerState.Paused:
                    MediaPlayerService.MediaPlayer.Play();
                    break;
            }
        }

        private void UpdateTrackInfoDisplay()
        {
            TrackDurationMs = (long)(TrackDataThis?.audio?.Duration * 1000 ?? 0);
            OnPropertyChanged(nameof(TrackDataThis));
            changeImage?.ChangeImageWithAnimation(Thumbnail);
            changeText?.ChangeTextWithAnimation(TrackDataThis?.audio?.Artist ?? string.Empty);
            changeText2?.ChangeTextWithAnimation(TrackDataThis?.audio?.Title ?? string.Empty);
            FlyOutControl.dataTrack = TrackDataThis;
            _dispatcherQueue.TryEnqueue(() => RedRectangle.Width = 0);
        }

        private void CycleRepeatMode()
        {
            try
            {
                var currentSetting = SettingsTable.GetSetting("playNext").settingValue;
                string newSetting = currentSetting switch
                {
                    "RepeatOne" => "RepeatAll",
                    "RepeatAll" => "Shuffle",
                    "Shuffle" => "RepeatOne",
                    _ => "RepeatOne"
                };
                SettingsTable.SetSetting("playNext", newSetting);
                setButtonPlayNext();
            }
            catch { }
        }

        private void ToggleShareStatus()
        {
            var share = SettingsTable.GetSetting("shareFriend");
            SettingsTable.SetSetting("shareFriend", share.settingValue == "false" ? "true" : "false");
            if (SettingsTable.GetSetting("shareFriend").settingValue == "true")
                iVKGetAudio?.shareToVK();
            setStatusIcon();
        }

        private void setButtonPlayNext()
        {
            try
            {
                if (SettingsTable.GetSetting("playNext") == null)
                    SettingsTable.SetSetting("playNext", "RepeatAll");

                switch (SettingsTable.GetSetting("playNext").settingValue)
                {
                    case "RepeatOne":
                        animateFontIcon?.ChangeFontIconWithAnimation("\uE8ED");
                        iVKGetAudio?.UnShuffleList();
                        break;
                    case "Shuffle":
                        animateFontIcon?.ChangeFontIconWithAnimation("\uE8B1");
                        iVKGetAudio?.setShuffle();
                        break;
                    case "RepeatAll":
                        animateFontIcon?.ChangeFontIconWithAnimation("\uE8EE");
                        iVKGetAudio?.UnShuffleList();
                        break;
                }
            }
            catch { }
        }

        public void setStatusIcon()
        {
            var share = SettingsTable.GetSetting("shareFriend");
            if (share == null)
            {
                share = new SettingsTable { settingName = "shareFriend", settingValue = "false" };
                DatabaseHandler.getConnect().Insert(share);
            }
            statusAnimate?.ChangeFontIconWithAnimation(bool.Parse(share.settingValue) ? "\uE701" : "\uEB5E");
        }

        private void UpdateDiscordState()
        {
            var setting = SettingsTable.GetSetting("DisableDiscordIntegration");
            if (setting != null && setting.settingValue.Equals("1")) return;
            discordRichPresenceManager.SetTrack(TrackDataThis, MediaPlayerService.MediaPlayer);
        }

        private async Task AnimateTranslate(TranslateTransform transform, double to, double durationSeconds)
        {
            if (transform == null) return;
            transform.X = to;
            await Task.Delay((int)(durationSeconds * 1000));
        }

        private async Task StartTitleMarqueeIfNeeded()
        {
            if (isTitleAnimating || TitleClipGrid?.Parent is not Control outer) return;
            isTitleAnimating = true;
            await Task.Delay(100);
            double containerWidth = outer.Bounds.Width;
            double textWidth = TitleTextBlock.Bounds.Width;
            if (textWidth > containerWidth && isPointerOver)
            {
                titleMarqueeOffset = containerWidth - textWidth - 15;
                while (isPointerOver)
                {
                    await AnimateTranslate(TitleTranslate, titleMarqueeOffset, 3);
                    await AnimateTranslate(TitleTranslate, 0, 1);
                    await Task.Delay(2000);
                }
            }
            isTitleAnimating = false;
        }

        private async Task StartArtistMarqueeIfNeeded()
        {
            if (isArtistAnimating || ArtistClipGrid?.Parent is not Control outer) return;
            isArtistAnimating = true;
            await Task.Delay(100);
            double containerWidth = outer.Bounds.Width;
            double textWidth = ArtistTextBlock.Bounds.Width;
            if (textWidth > containerWidth && isPointerOver)
            {
                artistMarqueeOffset = containerWidth - textWidth - 15;
                while (isPointerOver)
                {
                    await AnimateTranslate(ArtistTranslate, artistMarqueeOffset, 3);
                    await AnimateTranslate(ArtistTranslate, 0, 1);
                    await Task.Delay(2000);
                }
            }
            isArtistAnimating = false;
        }

        public static void NotifyoniVKUpdate() => MediaPlayerService.NotifyoniVKUpdate();
        public static void NotifyonClickonTrack() => MediaPlayerService.NotifyonClickonTrack();
        internal static void PlayNextTrack() => MediaPlayerService.PlayNextTrack();
        internal static void PlayList(IVKGetAudio userAudio) => MediaPlayerService.PlayList(userAudio);

        public static async Task<ExtendedAudio> _TrackDataThisGet(bool forced = false)
        {
            if (iVKGetAudio != null && iVKGetAudio.countTracks != 0)
                return await iVKGetAudio.GetTrackPlay(forced);
            return MediaPlayerService._trackDataThis;
        }

        protected void OnPropertyChanged(string propertyName)
        {
            try
            {
                _dispatcherQueue.TryEnqueue(() =>
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName)));
            }
            catch { }
        }

        private void MediaPlayer_CurrentStateChanged(MediaPlayer sender, object args)
        {
            _dispatcherQueue.TryEnqueue(() =>
            {
                if (changeIconPlayBTN == null) return;
                switch (sender.CurrentState)
                {
                    case MediaPlayerState.Playing:
                        changeIconPlayBTN.ChangeFontIconWithAnimation("\uE769");
                        break;
                    default:
                        changeIconPlayBTN.ChangeFontIconWithAnimation("\uE768");
                        break;
                }
            });
        }
    }
}
