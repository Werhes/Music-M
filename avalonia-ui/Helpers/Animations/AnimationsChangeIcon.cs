using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace VK_UI3.Helpers.Animations
{
    public class AnimationsChangeIcon
    {
        private Symbol? symbolNow = null;
        private SymbolIcon iconControl = null;
        private bool isAnimating = false;

        public AnimationsChangeIcon(SymbolIcon iconControl)
        {
            symbolNow = iconControl.Symbol;
            this.iconControl = iconControl;
        }

        public async void ChangeSymbolIconWithAnimation(Symbol newSymbol)
        {
            if (symbolNow != null && (symbolNow == newSymbol && iconControl.Symbol == newSymbol)) return;

            symbolNow = newSymbol;

            if (isAnimating) return;
            isAnimating = true;

            try
            {
                // Плавно скрываем иконку
                await AnimateOpacity(iconControl, iconControl.Opacity, 0.0, 100);

                // Меняем глиф
                iconControl.Symbol = newSymbol;

                // Плавно показываем иконку
                await AnimateOpacity(iconControl, iconControl.Opacity, 1, 50);
            }
            finally
            {
                isAnimating = false;
            }
        }

        private static async Task AnimateOpacity(Animatable control, double from, double to, double durationMs)
        {
            var animation = new Animation
            {
                Duration = TimeSpan.FromMilliseconds(durationMs),
                FillMode = FillMode.Forward,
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
        }
    }
}
