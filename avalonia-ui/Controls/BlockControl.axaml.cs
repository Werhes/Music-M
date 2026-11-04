using Avalonia.Controls;
using VK_UI3.Controls.Blocks;

namespace VK_UI3.Controls
{
    public partial class BlockControl : UserControl
    {
        public BlockControl()
        {
            InitializeComponent();
        }

        public BlockControl(string title, Control content = null) : this()
        {
            SetBlock(title, content);
        }

        public void SetBlock(string title, Control content = null)
        {
            BlockTitle.Text = title ?? "";
            BlockTitle.IsVisible = !string.IsNullOrWhiteSpace(title);
            BlockContent.Content = content ?? new TextBlock
            {
                Text = "Блок",
                Opacity = 0.5
            };
        }

        public void SetTracksBlock(string title)
        {
            var list = new ListTracks();
            list.SetHeader(null);
            SetBlock(title, list);
        }

        public ListTracks FindListTracks() => BlockContent.Content as ListTracks;
    }
}
