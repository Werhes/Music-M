using System.Linq;
using Avalonia.Controls;
using MusicX.Core.Models;
using VK_UI3.Helpers.Animations;

namespace VK_UI3.Controls.Blocks
{
    public partial class BigBannerControl : UserControl
    {
        private readonly DispatcherQueue _dispatcher = DispatcherQueue.GetForCurrentThread();

        public BigBannerControl()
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
            var banner = block?.Banners?.FirstOrDefault();
            if (banner == null)
            {
                TitleText.Text = block?.Layout?.Title ?? "Баннер";
                SubText.Text = "";
                return;
            }

            TitleText.Text = banner.Title ?? "";
            SubText.Text = banner.SubText ?? banner.Text ?? "";

            var url = banner.Images?
                .OrderByDescending(i => i.Width)
                .Select(i => i.Url)
                .FirstOrDefault(u => !string.IsNullOrWhiteSpace(u));

            if (!string.IsNullOrWhiteSpace(url))
                new AnimationsChangeImage(BannerImage, _dispatcher).ChangeImageWithAnimation(url);
        }
    }
}
