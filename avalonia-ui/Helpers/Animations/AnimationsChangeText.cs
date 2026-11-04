using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Styling;
using System;
using System.Threading.Tasks;

namespace VK_UI3.Helpers.Animations
{
    public class AnimationsChangeText
    {
        private string _textNow;
        private readonly TextBlock _textBlockControl;
        private readonly double _opac;
        private readonly DispatcherQueue _dispatcherQueue;

        public AnimationsChangeText(TextBlock textBlockControl, DispatcherQueue dispatcherQueue)
        {
            _textBlockControl = textBlockControl;
            _dispatcherQueue = dispatcherQueue;
            _opac = textBlockControl?.Opacity ?? 1.0;
        }

        public void ChangeTextWithAnimation(string newText)
        {
            if (_textNow != null && _textNow == newText)
                return;
            _textNow = newText;

            _dispatcherQueue.TryEnqueue(async () =>
            {
                if (_textBlockControl == null)
                    return;

                await AnimateOpacityAsync(_textBlockControl, _textBlockControl.Opacity, 0.0, 250);
                if (_textNow == null || _textNow == "null")
                    return;
                _textBlockControl.Text = _textNow;
                await AnimateOpacityAsync(_textBlockControl, 0.0, _opac, 250);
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
