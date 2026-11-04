using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using VkNet.Model.Attachments;
using VkNet.Utils;
using static VK_UI3.Views.MainView;

namespace VK_UI3.Views
{
    public partial class UserPlayList : UserControl
    {
        public UserPlayList()
        {
            InitializeComponent();
        }

        public void SetPlaylists(VkCollection<AudioPlaylist> list, long userId, OpenedPlayList opened)
        {
            HeaderText.Text = opened switch
            {
                OpenedPlayList.created => "Созданные плейлисты",
                OpenedPlayList.followed => "Подписки",
                _ => "Плейлисты"
            };

            PlaylistsList.Items.Clear();
            if (list == null)
                return;

            foreach (var pl in list)
            {
                var item = new Border
                {
                    Padding = new Avalonia.Thickness(12),
                    Margin = new Avalonia.Thickness(0, 0, 0, 6),
                    CornerRadius = new Avalonia.CornerRadius(8),
                    Background = new SolidColorBrush(Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF)),
                    Child = new TextBlock
                    {
                        Text = pl.Title ?? $"Плейлист {pl.Id}",
                        TextTrimming = TextTrimming.CharacterEllipsis
                    },
                    Tag = pl
                };
                item.PointerPressed += Playlist_PointerPressed;
                PlaylistsList.Items.Add(item);
            }
        }

        private void Playlist_PointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (sender is Border { Tag: AudioPlaylist pl } && e.ClickCount >= 1)
                OpenPlayList(pl);
        }
    }
}
