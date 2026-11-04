using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Newtonsoft.Json;
using VK_UI3.Helpers.Animations;
using VK_UI3.VKs.IVK;

namespace VK_UI3.Controls
{
    public sealed partial class MixCropButton : UserControl
    {
        private readonly DispatcherQueue _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        public MixCropButton()
        {
            InitializeComponent();

            _animationsChangeFontIcon = new AnimationsChangeFontIcon(PlayPause, _dispatcherQueue);
            _titleAnim = new AnimationsChangeText(Title, _dispatcherQueue);

            AttachedToVisualTree += (_, _) => MixCropButton_Loaded();
            DetachedFromVisualTree += (_, _) => MixCropButton_Unloaded();
            DataContextChanged += MixCropButton_DataContextChanged;
        }

        private void MixCropButton_Loaded()
        {
            VK_UI3.Services.MediaPlayerService.oniVKUpdate += AudioPlayer_oniVKUpdate;
        }

        private void MixCropButton_Unloaded()
        {
            VK_UI3.Services.MediaPlayerService.oniVKUpdate -= AudioPlayer_oniVKUpdate;
        }

        private void AudioPlayer_oniVKUpdate(object sender, EventArgs e)
        {
            UpdatePlayState();
        }

        private void UpdatePlayState(bool prin = false, bool pause = false)
        {
            _dispatcherQueue.TryEnqueue(() =>
            {
                string icon = "\uE768";

                if (prin)
                {
                    icon = pause ? "\uE768" : "\uE769";
                }
                else if (IsThisMixNowPlaying &&
                         VK_UI3.Services.MediaPlayerService.MediaPlayer.PlaybackSession.PlaybackState !=
                         Windows.Media.Playback.MediaPlaybackState.Paused)
                {
                    icon = "\uE769";
                }

                if (!IsThisMixNowPlaying)
                {
                    if (!_entered)
                        _ = FadeAsync(btnGrid, 0, 250);
                }
                else
                {
                    _ = FadeAsync(btnGrid, 1, 250);
                }

                _animationsChangeFontIcon.ChangeFontIconWithAnimation(icon);
            });
        }

        public bool IsThisMixNowPlaying
        {
            get
            {
                if (Button == null || VK_UI3.Services.MediaPlayerService.iVKGetAudio == null)
                    return false;

                return VK_UI3.Services.MediaPlayerService.iVKGetAudio is MixAudio;
            }
        }

        private AnimationsChangeText _titleAnim { get; set; }
        private AnimationsChangeFontIcon _animationsChangeFontIcon { get; set; }

        public MusicX.Core.Models.Button Button { get; set; }

        private bool _entered;

        private void MixCropButton_DataContextChanged(object sender, EventArgs args)
        {
            if (DataContext == null) return;
            Button = DataContext as MusicX.Core.Models.Button;
            UpdateDisplay();
        }

        public void UpdateDisplay()
        {
            if (Button == null) return;

            _animationsChangeFontIcon.ChangeFontIconWithAnimation("\uF5B0");
            _titleAnim.ChangeTextWithAnimation(Button.Title ?? string.Empty);

            if (Button.Images != null && Button.Images.Any())
            {
                GridThumbs.Children.Clear();
                var imageUrls = Button.Images.Select(img => img.Url).ToList();
                GridThumbs.AddImagesToGrid(imageUrls);
            }

            UpdatePlayState();
            _ = FadeAsync(fadeOp, 1, 250);
        }

        private void UserControl_PointerEntered(object sender, PointerEventArgs e)
        {
            _entered = true;
            _ = FadeAsync(btnGrid, 1, 250);
        }

        private void UserControl_PointerExited(object sender, PointerEventArgs e)
        {
            _entered = false;
            if (!IsThisMixNowPlaying)
                _ = FadeAsync(btnGrid, 0, 250);
        }

        private void UserControl_PointerPressed(object sender, PointerEventArgs e)
        {
            if (e.GetCurrentPoint(sender as Visual).Properties.IsLeftButtonPressed)
                PlayMix();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            PlayMix();
        }

        private void PlayMix()
        {
            if (Button == null) return;

            if (IsThisMixNowPlaying)
            {
                if (VK_UI3.Services.MediaPlayerService.MediaPlayer.PlaybackSession.PlaybackState !=
                    Windows.Media.Playback.MediaPlaybackState.Paused)
                {
                    VK_UI3.Services.MediaPlayerService.MediaPlayer.Pause();
                    UpdatePlayState(true, true);
                }
                else
                {
                    VK_UI3.Services.MediaPlayerService.MediaPlayer.Play();
                    UpdatePlayState(true, false);
                }
            }
            else
            {
                _animationsChangeFontIcon.ChangeFontIconWithAnimation("\uE916");
                Task.Run(() =>
                {
                    string mixId = Button.MixId;
                    ImmutableDictionary<string, ImmutableArray<string>> options = null;

                    var mixOptionsData =
                        JsonConvert.DeserializeObject<Dictionary<string, List<string>>>(Button.MixOptions);

                    if (mixOptionsData != null)
                    {
                        var optionsBuilder = ImmutableDictionary.CreateBuilder<string, ImmutableArray<string>>();

                        foreach (var kvp in mixOptionsData)
                            optionsBuilder.Add(kvp.Key, kvp.Value.ToImmutableArray());

                        options = optionsBuilder.ToImmutable();
                    }

                    var mixOptions = new MixOptions(
                        Id: mixId,
                        Append: 0,
                        Options: options,
                        PromptEvents: null,
                        Ref: null,
                        EntityId: null
                    );

                    new MixAudio(mixOptions, _dispatcherQueue);
                });
            }
        }

        private static async Task FadeAsync(Control control, double to, double durationMs)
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
