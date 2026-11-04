using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using VK_UI3.Helpers.Animations;
using VK_UI3.VKs.IVK;

namespace VK_UI3.Controls
{
    public sealed partial class ArtistMixButton : UserControl
    {
        private readonly DispatcherQueue _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        private MusicX.Core.Models.Button _button;
        private AnimationsChangeText _titleAnim;
        private AnimationsChangeText _descriptionAnim;
        private AnimationsChangeFontIcon _animationsChangeFontIcon;

        public ArtistMixButton()
        {
            InitializeComponent();
            AttachedToVisualTree += (_, _) => ArtistMixButton_Loaded();
            DetachedFromVisualTree += (_, _) => ArtistMixButton_Unloaded();
            DataContextChanged += ArtistMixButton_DataContextChanged;
        }

        private void ArtistMixButton_Loaded()
        {
            _titleAnim = new AnimationsChangeText(TitleText, _dispatcherQueue);
            _descriptionAnim = new AnimationsChangeText(DescriptionText, _dispatcherQueue);
            _animationsChangeFontIcon = new AnimationsChangeFontIcon(PlayPause, _dispatcherQueue);
            UpdateDisplay();
        }

        private void ArtistMixButton_Unloaded()
        {
        }

        private void ArtistMixButton_DataContextChanged(object sender, EventArgs args)
        {
            UpdateDisplay();
        }

        public MusicX.Core.Models.Button Button
        {
            get => _button;
            set
            {
                _button = value;
                UpdateDisplay();
            }
        }

        private void UpdateDisplay()
        {
            LoadImages();

            if (_button == null) return;

            TitleText.Text = _button.Title ?? string.Empty;
            DescriptionText.Text = _button.Description ?? string.Empty;
        }

        private void LoadImages()
        {
            if (_button?.Images == null || _button.Images.Count == 0)
            {
                fadeOp.Opacity = 0;
                return;
            }

            fadeOp.Opacity = 1;

            GridThumbs.Children.Clear();
            GridThumbsForeground.Children.Clear();

            foreach (var item in _button.Images)
                GridThumbs.AddImagesToGrid(item.Url);

            if (_button.ForegroundImages != null)
            {
                foreach (var item in _button.ForegroundImages)
                    GridThumbsForeground.AddImagesToGrid(item.Url);
            }
        }

        private void UserControl_PointerEntered(object sender, PointerEventArgs e)
        {
            _ = FadeAsync(btnGrid, 1, 250);
        }

        private void UserControl_PointerExited(object sender, PointerEventArgs e)
        {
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
            if (_button == null) return;

            string mixId = _button.MixId;
            if (string.IsNullOrEmpty(mixId))
                mixId = _button.Id.ToString();

            var mixOptions = new MixOptions(mixId, EntityId: _button.EntityId.ToString());
            new MixAudio(mixOptions, _dispatcherQueue);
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
