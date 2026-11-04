using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace VK_UI3.Compat
{
    /// <summary>
    /// Замена Microsoft.UI.Xaml.Controls.FontIcon (WinUI) → TextBlock с Segoe Fluent Icons.
    /// </summary>
    public class FontIcon : TextBlock
    {
        public static readonly StyledProperty<string> GlyphProperty =
            AvaloniaProperty.Register<FontIcon, string>(nameof(Glyph), string.Empty);

        public FontIcon()
        {
            FontFamily = new FontFamily("Segoe Fluent Icons");
            Text = Glyph;
        }

        public string Glyph
        {
            get { return GetValue(GlyphProperty); }
            set { SetValue(GlyphProperty, value); }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == GlyphProperty)
            {
                Text = change.GetNewValue<string>() ?? string.Empty;
            }
        }
    }
}
