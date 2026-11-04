using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using MusicX.Core.Models;
using VK_UI3.Helpers.Animations;
using VK_UI3.Views;

namespace VK_UI3.Controls.Blocks
{
    public partial class ListLinks : UserControl
    {
        private readonly DispatcherQueue _dispatcher = DispatcherQueue.GetForCurrentThread();

        public ListLinks()
        {
            InitializeComponent();
            DataContextChanged += (_, _) =>
            {
                if (DataContext is Block block)
                    SetFromBlock(block);
            };
        }

        public void SetFromBlock(Block block)
        {
            if (block == null)
                return;

            if (!string.IsNullOrWhiteSpace(block.Layout?.Title))
            {
                HeaderText.Text = block.Layout.Title;
                HeaderText.IsVisible = true;
            }

            LinksList.Items.Clear();
            if (block.Links == null)
                return;

            foreach (var link in block.Links)
                LinksList.Items.Add(CreateCard(link));
        }

        private Control CreateCard(Link link)
        {
            var image = new Avalonia.Controls.Image { Width = 120, Height = 120, Stretch = Stretch.UniformToFill };
            var url = link.Image?.OrderByDescending(i => i.Width).Select(i => i.Url).FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(url))
                new AnimationsChangeImage(image, _dispatcher).ChangeImageWithAnimation(url);

            var panel = new StackPanel { Width = 120, Spacing = 6 };
            panel.Children.Add(new Border
            {
                Width = 120,
                Height = 120,
                CornerRadius = new Avalonia.CornerRadius(8),
                ClipToBounds = true,
                Child = image,
                Background = new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF))
            });
            panel.Children.Add(new TextBlock
            {
                Text = link.Title ?? "Ссылка",
                TextTrimming = TextTrimming.CharacterEllipsis,
                FontWeight = FontWeight.SemiBold,
                MaxWidth = 120
            });
            if (!string.IsNullOrWhiteSpace(link.Subtitle))
            {
                panel.Children.Add(new TextBlock
                {
                    Text = link.Subtitle,
                    Opacity = 0.65,
                    FontSize = 12,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    MaxWidth = 120
                });
            }

            var border = new Border
            {
                Child = panel,
                Cursor = new Cursor(StandardCursorType.Hand),
                Tag = link
            };
            border.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(border).Properties.IsLeftButtonPressed)
                    return;
                OpenLink(link);
            };
            return border;
        }

        private static void OpenLink(Link link)
        {
            if (link == null || string.IsNullOrWhiteSpace(link.Url))
                return;

            // Section deep-links often look like vk.com/audio?section=...
            if (link.Url.Contains("section=") || link.Url.Contains("audio_playlist"))
            {
                MainView.OpenSection(link.Url);
                return;
            }

            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = link.Url,
                    UseShellExecute = true
                });
            }
            catch
            {
            }
        }
    }
}
