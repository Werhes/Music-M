using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace VK_UI3.Compat
{
    /// <summary>
    /// Минимальная замена Microsoft.UI.Xaml.Controls.Symbol (WinUI).
    /// Содержит только те значения, которые используются в проекте.
    /// </summary>
    public enum Symbol
    {
        Accept,
        Add,
        AddFriend,
        BlockContact,
        ContactInfo,
        Delete,
        DisconnectDrive,
        Download,
        Edit,
        Favorite,
        List,
        OpenFile,
        Pause,
        Play,
        Refresh,
        SolidStar,
        UnFavorite,
        Upload,
        Volume,
    }

    /// <summary>
    /// Минимальная замена Microsoft.UI.Xaml.Controls.SymbolIcon (WinUI).
    /// Реализован как TextBlock с глифами Segoe Fluent Icons (см. PORTING.md, FontIcon → TextBlock).
    /// </summary>
    public class SymbolIcon : TextBlock
    {
        public static readonly StyledProperty<Symbol> SymbolProperty =
            AvaloniaProperty.Register<SymbolIcon, Symbol>(nameof(Symbol), Symbol.Accept);

        private static readonly Dictionary<Symbol, string> Glyphs = new Dictionary<Symbol, string>
        {
            // Приближенные глифы MDL2/Segoe Fluent Icons (WinUI-кодировка).
            { Symbol.Accept, "" },
            { Symbol.Add, "" },
            { Symbol.AddFriend, "" },
            { Symbol.BlockContact, "" },
            { Symbol.ContactInfo, "" },
            { Symbol.Delete, "" },
            { Symbol.DisconnectDrive, "" },
            { Symbol.Download, "" },
            { Symbol.Edit, "" },
            { Symbol.Favorite, "" },
            { Symbol.List, "" },
            { Symbol.OpenFile, "" },
            { Symbol.Pause, "" },
            { Symbol.Play, "" },
            { Symbol.Refresh, "" },
            { Symbol.SolidStar, "" },
            { Symbol.UnFavorite, "" },
            { Symbol.Upload, "" },
            { Symbol.Volume, "" },
        };

        public SymbolIcon() : this(Symbol.Accept)
        {
        }

        public SymbolIcon(Symbol symbol)
        {
            Symbol = symbol;
        }

        private void UnusedSymbolIcon()
        {
            FontFamily = new FontFamily("Segoe Fluent Icons");
            Text = GetGlyph(Symbol);
        }

        public Symbol Symbol
        {
            get { return GetValue(SymbolProperty); }
            set { SetValue(SymbolProperty, value); }
        }

        public static string GetGlyph(Symbol symbol)
        {
            return Glyphs.TryGetValue(symbol, out var glyph) ? glyph : "";
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == SymbolProperty)
            {
                Text = GetGlyph(change.GetNewValue<Symbol>());
            }
        }
    }
}
