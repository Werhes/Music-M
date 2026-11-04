using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Styling;
using System;
using System.Threading.Tasks;

namespace VK_UI3.Helpers.Animations
{
    public class AnimationsChangeFontIcon
    {
        private string _fontIconNow;
        private readonly FontIcon _iconControl;
        private readonly DispatcherQueue _dispatcherQueue;

        public AnimationsChangeFontIcon(FontIcon iconControl, DispatcherQueue dispatcher)
        {
            _fontIconNow = iconControl?.Glyph;
            _iconControl = iconControl;
            _dispatcherQueue = dispatcher;
        }

        public void ChangeFontIconWithAnimation(string newFontIcon)
        {
            _dispatcherQueue.TryEnqueue(async () =>
            {
                if (_iconControl == null)
                    return;
                if (_fontIconNow != null && _fontIconNow == newFontIcon)
                    return;

                _fontIconNow = newFontIcon;
                await AnimateOpacityAsync(_iconControl, _iconControl.Opacity, 0.0, 50);
                _iconControl.Glyph = newFontIcon;
                await AnimateOpacityAsync(_iconControl, 0.0, 1.0, 50);
            });
        }

        private static async Task AnimateOpacityAsync(Control control, double from, double to, double durationMs)
        {
            var animation = new Animation
            {
                Duration = TimeSpan.FromMilliseconds(durationMs),
                Easing = new LinearEasing(),
                Children =
                {
                    new KeyFrame
                    {
                        Cue = new Cue(0d),
                        Setters = { new Setter(Visual.OpacityProperty, from) }
                    },
                    new KeyFrame
                    {
                        Cue = new Cue(1d),
                        Setters = { new Setter(Visual.OpacityProperty, to) }
                    }
                }
            };
            await animation.RunAsync(control);
            control.Opacity = to;
        }
    }
}
