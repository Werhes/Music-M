using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace VK_UI3.Helpers.Animations
{
    public class GridImagesCustom : Grid
    {
        private List<string> _photos;
        private string _photo;

        public static readonly StyledProperty<Stretch> StretchProperty =
            AvaloniaProperty.Register<GridImagesCustom, Stretch>(nameof(Stretch), Stretch.UniformToFill);

        public Stretch Stretch
        {
            get => GetValue(StretchProperty);
            set => SetValue(StretchProperty, value);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == StretchProperty)
                UpdateImagesStretch();
        }

        private void UpdateImagesStretch()
        {
            Dispatcher.UIThread.Post(() =>
            {
                foreach (var child in Children)
                {
                    if (child is Image image)
                        image.Stretch = Stretch;
                }
            });
        }

        public void AddImagesToGrid(List<string> photos)
        {
            if (ReferenceEquals(_photos, photos)) return;
            _photos = photos;

            Dispatcher.UIThread.Post(() =>
            {
                Children.Clear();

                for (int i = 0; i < photos.Count; i++)
                {
                    int b = i;
                    var image = new Image
                    {
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Stretch = Stretch,
                    };

                    Children.Add(image);

                    int col = b % 2;
                    int row = b / 2;
                    int colspan = (photos.Count == 1) ? 2 : 1;
                    int rowspan = (photos.Count == 1 || (photos.Count == 2 && b < 2) || (photos.Count == 3 && b == 0)) ? 2 : 1;
                    if (b == 2 && photos.Count == 3)
                        col = 2;

                    Grid.SetColumnSpan(image, colspan);
                    Grid.SetRowSpan(image, rowspan);
                    Grid.SetColumn(image, col);
                    Grid.SetRow(image, row);

                    new AnimationsChangeImage(image, DispatcherQueue.GetForCurrentThread())
                        .ChangeImageWithAnimation(photos[b]);
                }
            });
        }

        public void AddImagesToGrid(string photo)
        {
            if (_photo == photo) return;
            _photo = photo;

            Dispatcher.UIThread.Post(() =>
            {
                Children.Clear();

                var image = new Image
                {
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Stretch = Stretch,
                };

                Grid.SetColumnSpan(image, 2);
                Grid.SetRowSpan(image, 2);

                Children.Add(image);
                new AnimationsChangeImage(image, DispatcherQueue.GetForCurrentThread())
                    .ChangeImageWithAnimation(photo);
            });
        }
    }
}
