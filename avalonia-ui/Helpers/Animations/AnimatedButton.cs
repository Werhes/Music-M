using Avalonia;
using Avalonia.Controls;
using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace VK_UI3.Helpers.Animations
{
    public class AnimatedButton : Button
    {
        private CancellationTokenSource cts;

        public static readonly StyledProperty<double?> OriginalWidthProperty =
            AvaloniaProperty.Register<AnimatedButton, double?>(nameof(OriginalWidth));

        public double? OriginalWidth
        {
            get { return GetValue(OriginalWidthProperty); }
            set { SetValue(OriginalWidthProperty, value); }
        }

        public static readonly StyledProperty<double?> OriginalHeightProperty =
            AvaloniaProperty.Register<AnimatedButton, double?>(nameof(OriginalHeight));

        public double? OriginalHeight
        {
            get { return GetValue(OriginalHeightProperty); }
            set { SetValue(OriginalHeightProperty, value); }
        }

        public static readonly StyledProperty<Thickness?> OriginalMarginProperty =
            AvaloniaProperty.Register<AnimatedButton, Thickness?>(nameof(OriginalMargin));

        public Thickness? OriginalMargin
        {
            get { return GetValue(OriginalMarginProperty); }
            set { SetValue(OriginalMarginProperty, value); }
        }

        public event Action AnimationCompleted;

        public async Task AnimateSize(double? newWidth, double? newHeight, TimeSpan duration)
        {
            if (Math.Abs(Bounds.Height - (newHeight ?? Bounds.Height)) < 0.5 && Math.Abs(Bounds.Width - (newWidth ?? Bounds.Width)) < 0.5) return;

            var tempW = Bounds.Width;
            var tempH = Bounds.Height;

            cts?.Cancel();
            cts = new CancellationTokenSource();

            double widthStep = ((newWidth ?? tempW) - tempW) / duration.TotalMilliseconds;
            double heightStep = ((newHeight ?? tempH) - tempH) / duration.TotalMilliseconds;

            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();

            while (stopwatch.Elapsed < duration)
            {
                if (cts.Token.IsCancellationRequested)
                {
                    stopwatch.Stop();
                    return;
                }

                double elapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
                this.Width = tempW + widthStep * elapsedMilliseconds;
                this.Height = tempH + heightStep * elapsedMilliseconds;

                await Task.Delay(1);
            }

            this.Width = newWidth ?? this.Width;
            this.Height = newHeight ?? this.Height;

            stopwatch.Stop();
        }

        public async Task AnimateMargin(Thickness newMargin, TimeSpan duration)
        {
            if (Margin == newMargin) return;

            cts?.Cancel();
            cts = new CancellationTokenSource();

            double leftStep = (newMargin.Left - Margin.Left) / duration.TotalMilliseconds;
            double topStep = (newMargin.Top - Margin.Top) / duration.TotalMilliseconds;
            double rightStep = (newMargin.Right - Margin.Right) / duration.TotalMilliseconds;
            double bottomStep = (newMargin.Bottom - Margin.Bottom) / duration.TotalMilliseconds;

            var left = Margin.Left;
            var top = Margin.Top;
            var right = Margin.Right;
            var bottom = Margin.Bottom;

            Stopwatch stopwatch = new Stopwatch();
            stopwatch.Start();

            while (stopwatch.Elapsed < duration)
            {
                if (cts.Token.IsCancellationRequested)
                {
                    stopwatch.Stop();
                    return;
                }

                double elapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
                this.Margin = new Thickness(
                    left + leftStep * elapsedMilliseconds,
                    top + topStep * elapsedMilliseconds,
                    right + rightStep * elapsedMilliseconds,
                    bottom + bottomStep * elapsedMilliseconds
                );

                await Task.Delay(1);
            }

            this.Margin = newMargin;

            stopwatch.Stop();
        }

        public async Task HideButton()
        {
            if (OriginalHeight == null && OriginalWidth == null && OriginalMargin == null)
            {
                OriginalWidth = this.Width;
                OriginalHeight = this.Height;
                OriginalMargin = this.Margin;
            }
            await AnimateSize(0, 0, TimeSpan.FromSeconds(0.25));
            await AnimateMargin(new Thickness(0), TimeSpan.FromSeconds(0.25));
            AnimationCompleted?.Invoke();
            this.IsEnabled = false;
        }

        public async Task ShowButton()
        {
            this.IsEnabled = true;
            await AnimateSize(OriginalWidth, OriginalHeight, TimeSpan.FromSeconds(0.25));
            await AnimateMargin(OriginalMargin.Value, TimeSpan.FromSeconds(0.25));
            AnimationCompleted?.Invoke();
            this.IsEnabled = true;
        }
    }
}
