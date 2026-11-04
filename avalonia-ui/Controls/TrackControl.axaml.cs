using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using VK_UI3.Compat;
using VK_UI3.Converters;
using VK_UI3.DB;
using VK_UI3.Helpers;
using VK_UI3.Helpers.Animations;
using VK_UI3.Views;
using VkNet.Model.Attachments;
using static VK_UI3.Helpers.ExtendedAudio;
using System.Runtime.InteropServices;

namespace VK_UI3.Controls
{
    public sealed partial class TrackControl : UserControl, INotifyPropertyChanged
    {
        private readonly DispatcherQueue _dispatcherQueue = DispatcherQueue.GetForCurrentThread();
        private readonly AudioControlFlyOut FlyOutControl;

        public TrackControl(object dataContext) : this() { DataContext = dataContext; }

        public TrackControl()
        {
            InitializeComponent();

            FlyOutControl = new AudioControlFlyOut();
            ContextFlyout = new Flyout { Content = FlyOutControl };

            AttachedToVisualTree += (_, _) => TrackControl_Loaded();
            DetachedFromVisualTree += (_, _) => TrackControl_Unloaded();

            DataContextChanged += TrackControl_DataContextChanged;
            if (changeImage == null)
                changeImage = new AnimationsChangeImage(ImageThumb, _dispatcherQueue);
            changeIconPlayBTN = new AnimationsChangeIcon(PlayBTN);
        }

        private void TrackControl_Unloaded()
        {
            addedHandler = false;
            if (dataTrack != null)
            {
                VK_UI3.Services.MediaPlayerService.AudioPlayedChangeEvent -= UserAudio_AudioPlayedChangeEvent;
            }
        }

        string berImageLink = "";

        private void TrackControl_DataContextChanged(object sender, EventArgs args)
        {
            if (DataContext is not ExtendedAudio extendedAudio)
                return;

            if (dataTrack != null)
            {
                dataTrack.trackSelectChanged -= trackSelectChanged;
            }

            var track = extendedAudio.audio;
            if (track == null)
                return;

            dataTrack = extendedAudio;
            string newLink = "";
            if (dataTrack.audio.Thumb != null)
            {
                newLink =
                    dataTrack.audio.Thumb.Photo270 ??
                    dataTrack.audio.Thumb.Photo300 ??
                    dataTrack.audio.Thumb.Photo600 ??
                    dataTrack.audio.Thumb.Photo34 ??
                    "";
            }

            dataTrack.trackSelectChanged += trackSelectChanged;

            if (dataTrack.audio.Album != null && dataTrack.audio.Album.Thumb != null && newLink.Equals(""))
                newLink =
                    dataTrack.audio.Album.Thumb.Photo270 ??
                    dataTrack.audio.Album.Thumb.Photo300 ??
                    dataTrack.audio.Album.Thumb.Photo600 ??
                    dataTrack.audio.Album.Thumb.Photo34 ??
                    null;

            if (berImageLink != newLink)
            {
                ImageThumb.Opacity = 0;
            }
            berImageLink = newLink;
            updateUI();

            FlyOutControl.dataTrack = extendedAudio;
        }

        private void trackSelectChanged(object sender, EventArgs e)
        {
            _dispatcherQueue.TryEnqueue(() =>
            {
                if (e is SelectedChange change && change.selected)
                    _ = FadeToAsync(SelectedGrid, 0.3);
                else
                    _ = FadeToAsync(SelectedGrid, 0);
            });
        }

        private void updateUI()
        {
            if (dataTrack?.audio == null)
                return;

            bool isOwner = dataTrack.audio.OwnerId == AccountsDB.activeAccount.id;
            Opacity = dataTrack.audio.Url == null ? 0.3 : 1;

            SelectedGrid.Opacity = dataTrack.iVKGetAudio.AudioIsSelect(dataTrack) ? 0.3 : 0;

            if (dataTrack.audio.AudioChartInfo is not null)
            {
                chartState.Text = dataTrack.audio.AudioChartInfo.State switch
                {
                    ChartState.Crown => "👑",
                    ChartState.New_Release => "🆕",
                    ChartState.Moved_up => "👆",
                    ChartState.Moved_down => "👇",
                    _ => "",
                };
            }
            else
            {
                chartState.Text = "";
            }

            var TitleCol = ((Grid)Title.Parent).ColumnDefinitions[1];
            Title.Text = dataTrack.audio.Title;
            if (string.IsNullOrEmpty(dataTrack.audio.Subtitle))
                TitleCol.Width = new GridLength(0);
            else
                TitleCol.Width = new GridLength(0.8, GridUnitType.Star);

            Subtitle.Text = dataTrack.audio.Subtitle;
            Artists.Text = dataTrack.audio.Artist;

            if (dataTrack.audio.Album != null && dataTrack.audio.Album.Thumb != null)
            {
                if (string.IsNullOrEmpty(berImageLink))
                {
                    ImageThumbGrid.Opacity = 0;
                }
                else
                {
                    ImageThumbGrid.Opacity = 1;
                    changeImage.ChangeImageWithAnimation(berImageLink, true);
                }
            }
            else
            {
                ImageThumbGrid.Opacity = 0;
            }

            if ((dataTrack.audio.MainArtists == null) || (!dataTrack.audio.MainArtists.Any()))
            {
                Artists.Text = dataTrack.audio.Artist;
            }

            Time.Text = SecondsToTimeString(dataTrack.audio.Duration);

            try
            {
                Symbol symbol = dataTrack.PlayThis ? Symbol.Pause : Symbol.Play;
                ChangeSymbolIcon(symbol);
                HandleAnimation(dataTrack.PlayThis);
            }
            catch
            {
            }

            if (dataTrack != null && !addedHandler)
            {
                VK_UI3.Services.MediaPlayerService.AudioPlayedChangeEvent += UserAudio_AudioPlayedChangeEvent;
                addedHandler = true;
            }
        }

        public static string SecondsToTimeString(double totalSeconds)
        {
            var time = TimeSpan.FromSeconds(totalSeconds);

            return time.TotalHours >= 1
                ? time.ToString(@"hh\:mm\:ss")
                : time.ToString(@"mm\:ss");
        }

        protected void OnPropertyChanged(string propertyName)
        {
            _dispatcherQueue.TryEnqueue(() =>
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            });
        }

        public event PropertyChangedEventHandler PropertyChanged;

        ExtendedAudio dataTrack = null;
        bool addedHandler = false;

        AnimationsChangeImage changeImage = null;

        private void TrackControl_Loaded()
        {
        }

        private void UserAudio_AudioPlayedChangeEvent(object sender, EventArgs e)
        {
            try
            {
                if (dataTrack?.audio == null || sender is not ExtendedAudio played)
                    return;

                var a = dataTrack.audio.AccessKey == played.audio.AccessKey;
                Symbol symbol = a ? Symbol.Pause : Symbol.Play;
                _dispatcherQueue.TryEnqueue(() =>
                {
                    ChangeSymbolIcon(symbol);
                    HandleAnimation(a);
                });
            }
            catch
            {
            }
        }

        private void ChangeSymbolIcon(Symbol symbol)
        {
            if (GridPlayIcon.Opacity != 0)
                changeIconPlayBTN.ChangeSymbolIconWithAnimation(symbol);
            else
                PlayBTN.Symbol = symbol;
        }

        private void HandleAnimation(bool playThis)
        {
            if (playThis)
                _ = FadeToAsync(GridPlayIcon, 0.8, 250);
            else if (!entered)
                _ = FadeToAsync(GridPlayIcon, 0, 250);
        }

        AnimationsChangeIcon changeIconPlayBTN = null;
        bool entered = false;
        bool isPointerOver = false;
        Avalonia.Threading.DispatcherTimer modifierCheckTimer;
        bool lastModifierState = false;

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        private const int VK_CONTROL = 0x11;
        private const int VK_SHIFT = 0x10;

        private void UCcontrol_PointerEntered(object sender, PointerEventArgs e)
        {
            if (dataTrack == null) return;
            if (dataTrack.audio.Url == null) return;
            entered = true;
            isPointerOver = true;

            if (modifierCheckTimer == null)
            {
                modifierCheckTimer = new Avalonia.Threading.DispatcherTimer
                {
                    Interval = TimeSpan.FromMilliseconds(50)
                };
                modifierCheckTimer.Tick += ModifierCheckTimer_Tick;
            }
            lastModifierState = false;
            modifierCheckTimer.Start();

            Symbol symbol = dataTrack.PlayThis ? Symbol.Pause : Symbol.Play;
            if (GridPlayIcon.Opacity != 0)
                changeIconPlayBTN.ChangeSymbolIconWithAnimation(symbol);
            else
                PlayBTN.Symbol = symbol;

            _ = FadeToAsync(GridPlayIcon, 0.8, 250);
        }

        private void UCcontrol_PointerExited(object sender, PointerEventArgs e)
        {
            entered = false;
            isPointerOver = false;
            modifierCheckTimer?.Stop();
            _ = FadeToAsync(BorderSelectedGrid, 0);

            var a = DataContext as ExtendedAudio;
            if (a == null) return;
            if (a.PlayThis) return;
            _ = FadeToAsync(GridPlayIcon, 0, 250);
        }

        private void ModifierCheckTimer_Tick(object sender, EventArgs e)
        {
            if (!isPointerOver)
                return;
            bool ctrl = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
            bool shift = (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0;
            bool modifierPressed = ctrl || shift;

            if (modifierPressed != lastModifierState)
            {
                _ = FadeToAsync(BorderSelectedGrid, modifierPressed ? 0.3 : 0);
            }

            lastModifierState = modifierPressed;
        }

        private void UCcontrol_Tapped(object sender, TappedEventArgs e)
        {
            if (dataTrack == null)
                return;

            var isCtrlPressed = e.KeyModifiers.HasFlag(KeyModifiers.Control);
            var isShiftPressed = e.KeyModifiers.HasFlag(KeyModifiers.Shift);

            if (isCtrlPressed || isShiftPressed)
            {
                dataTrack.iVKGetAudio.changeSelect(dataTrack, isShiftPressed);
                return;
            }

            if (dataTrack.PlayThis &&
                VK_UI3.Services.MediaPlayerService.MediaPlayer.CurrentState !=
                Windows.Media.Playback.MediaPlayerState.Paused)
            {
                VK_UI3.Services.MediaPlayerService.MediaPlayer.Pause();
                return;
            }

            dataTrack.iVKGetAudio.playTrack(dataTrack.NumberInList);
        }

        private static async Task FadeToAsync(Control control, double to, double durationMs = 150)
        {
            var animation = new Animation
            {
                Duration = TimeSpan.FromMilliseconds(durationMs),
                Easing = new LinearEasing(),
                FillMode = FillMode.Forward,
                Children =
                {
                    new KeyFrame { Cue = new Cue(0d), Setters = { new Setter(Visual.OpacityProperty, control.Opacity) } },
                    new KeyFrame { Cue = new Cue(1d), Setters = { new Setter(Visual.OpacityProperty, to) } },
                },
            };

            try
            {
                await animation.RunAsync(control);
            }
            catch
            {
                control.Opacity = to;
            }
        }
    }
}
