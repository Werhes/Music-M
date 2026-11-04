using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;

namespace VK_UI3.Compat
{
    /// <summary>
    /// Замена Microsoft.UI.Xaml.Controls.PathIcon (WinUI).
    /// </summary>
    public class PathIcon : Panel
    {
        private readonly Path _path;

        public static readonly StyledProperty<Geometry> DataProperty =
            AvaloniaProperty.Register<PathIcon, Geometry>(nameof(Data));

        public static readonly StyledProperty<IBrush> ForegroundProperty =
            AvaloniaProperty.Register<PathIcon, IBrush>(nameof(Foreground), Brushes.White);

        public PathIcon()
        {
            _path = new Path
            {
                Stretch = Stretch.Uniform,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
            };
            Children.Add(_path);
        }

        public Geometry Data
        {
            get { return GetValue(DataProperty); }
            set { SetValue(DataProperty, value); }
        }

        public IBrush Foreground
        {
            get { return GetValue(ForegroundProperty); }
            set { SetValue(ForegroundProperty, value); }
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == DataProperty)
            {
                _path.Data = change.GetNewValue<Geometry>();
            }
            else if (change.Property == ForegroundProperty)
            {
                _path.Fill = change.GetNewValue<IBrush>();
            }
            else if (change.Property == WidthProperty || change.Property == HeightProperty)
            {
                _path.Width = Width;
                _path.Height = Height;
            }
        }
    }
}
