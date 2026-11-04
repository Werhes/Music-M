using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using MusicX.Core.Models;
using VK_UI3.Helpers.Animations;

namespace VK_UI3.Controls.Blocks
{
    public sealed partial class OwnerCell : UserControl
    {
        private AnimationsChangeImage animationsChangeImage;
        private Block block;

        public OwnerCell()
        {
            InitializeComponent();
            DataContextChanged += OwnerCell_DataContextChanged;
            animationsChangeImage = new AnimationsChangeImage(PhotoOwner, DispatcherQueue.GetForCurrentThread());
        }

        private void OwnerCell_DataContextChanged(object sender, EventArgs args)
        {
            if (DataContext is not Block data || data.MusicOwners == null || data.MusicOwners.Count == 0)
                return;

            block = data;

            TitleOwner.Text = block.MusicOwners[0].Title;
            SubtitleOwner.Text = block.MusicOwners[0].Subtitle;

            var image = block.MusicOwners[0].Images?.LastOrDefault()?.Url;
            if (!string.IsNullOrEmpty(image))
                animationsChangeImage.ChangeImageWithAnimation(image);
        }

        private async void StackPanel_PointerPressed(object sender, PointerEventArgs e)
        {
            if (block?.MusicOwners == null || block.MusicOwners.Count == 0)
                return;

            var url = block.MusicOwners[0].Url;
            if (url != null)
            {
                try
                {
                    await Windows.System.Launcher.LaunchUriAsync(new Uri(url));
                }
                catch
                {
                }
            }
        }
    }
}
