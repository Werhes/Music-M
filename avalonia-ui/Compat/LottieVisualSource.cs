using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;

namespace VK_UI3.Compat
{
    /// <summary>
    /// Минимальная заглушка LottieVisualSource (CommunityToolkit.WinUI.Lottie).
    /// Lottie в Avalonia отсутствует — источник ничего не проигрывает.
    /// </summary>
    public class LottieVisualSource : AvaloniaObject
    {
        /// <summary>Последний установленный источник (ничего не проигрывается).</summary>
        public Uri Source { get; private set; }

        /// <summary>Lottie stub: имитация асинхронной установки источника.</summary>
        public Task SetSourceAsync(Uri source)
        {
            Source = source;
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Минимальная заглушка Lottie-контрола для разметки
    /// (в WinUI использовался LottieVisualSource/LottiePlayer).
    /// </summary>
    public class LottieView : Control
    {
        public static readonly StyledProperty<Uri> SourceProperty =
            AvaloniaProperty.Register<LottieView, Uri>(nameof(Source));

        public Uri Source
        {
            get { return GetValue(SourceProperty); }
            set { SetValue(SourceProperty, value); }
        }
    }
}
