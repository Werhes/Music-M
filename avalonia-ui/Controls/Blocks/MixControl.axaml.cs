using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using MusicX.Core.Models;
using VK_UI3.Helpers.Animations;
using VK_UI3.Services;
using VK_UI3.VKs.IVK;

namespace VK_UI3.Controls.Blocks
{
    public partial class MixControl : UserControl
    {
        private Block _block;
        private readonly DispatcherQueue _dispatcher = DispatcherQueue.GetForCurrentThread();

        public MixControl()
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
            _block = block;
            TitleText.Text = block?.Layout?.Title ?? "Микс";
            SubtitleText.Text = block?.DataType ?? "Персональный поток";

            var url = block?.Audios?.FirstOrDefault()?.Album?.Thumb?.Photo270
                      ?? block?.Audios?.FirstOrDefault()?.Thumb?.Photo270;
            if (!string.IsNullOrWhiteSpace(url))
                new AnimationsChangeImage(CoverImage, _dispatcher).ChangeImageWithAnimation(url);
        }

        private void Play_Click(object sender, RoutedEventArgs e)
        {
            if (_block == null)
                return;

            try
            {
                var section = new SectionAudio(_block, _dispatcher);
                if (section.listAudio.Count == 0)
                    section.GetTracks();
                MediaPlayerService.PlayList(section);
            }
            catch
            {
            }
        }
    }
}
