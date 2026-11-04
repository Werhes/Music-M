using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using MusicX.Core.Models;
using VK_UI3.Compat;
using VK_UI3.Helpers.Animations;
using VK_UI3.Views.ModalsPages;
using VK_UI3.VKs;
using VK_UI3.VKs.IVK;
using WinUI3.Common;
using Button = MusicX.Core.Models.Button;

namespace VK_UI3.Views.Controls
{
    public sealed partial class BlockButtonView : UserControl
    {
        private AnimationsChangeIcon changeIcon;
        private AnimationsChangeText changeText;

        public BlockButtonView()
        {
            InitializeComponent();
            InvokeCommand = new RelayCommand(Invoke);
            changeIcon = new AnimationsChangeIcon(symbolIcon);
            changeText = new AnimationsChangeText(text, DispatcherQueue.GetForCurrentThread());

            var brush = Application.Current?.FindResource("AcrylicBackgroundFillColorDefaultBrush") as IBrush;
            if (brush != null)
                rootButton.Background = brush;
        }

        public Button Action
        {
            get => blockBTN?.action;
            set
            {
                if (blockBTN != null)
                    blockBTN.action = value;

                if (value is not null)
                    Refresh();
            }
        }

        public ICommand InvokeCommand { get; }

        public ICommand Command { get; set; }

        public class BlockBTN
        {
            public Artist Artist { get; set; }
            public Block ParentBlock { get; set; }
            public Button action { get; set; }

            public BlockBTN(Button action, Artist artist = null, Block parentBlock = null)
            {
                Artist = artist;
                ParentBlock = parentBlock;
                this.action = action;
            }
        }

        public BlockBTN blockBTN;
        private bool firstRefresh;

        public void Refresh()
        {
            if (Action?.Action == null)
                return;

            string txt = "";
            Symbol icon = Symbol.Accept;

            if (Action.Action.Type == "toggle_artist_subscription" && blockBTN?.Artist != null &&
                blockBTN?.ParentBlock != null)
            {
                txt = blockBTN.Artist.IsFollowed ? "Отписаться" : "Подписаться";
                icon = blockBTN.Artist.IsFollowed ? Symbol.UnFavorite : Symbol.Favorite;
            }
            else if (Action.Action.Type == "play_shuffled_audios_from_block")
            {
                txt = "Перемешать все";
                icon = Symbol.Play;
            }
            else if (Action.Action.Type == "create_playlist")
            {
                txt = "Создать плейлист";
                icon = Symbol.Add;
            }
            else if (Action.Action.Type == "play_audios_from_block")
            {
                txt = "Слушать всё";
                icon = Symbol.Play;
            }
            else if (Action.Action.Type == "open_section")
            {
                txt = Action.Title ?? "Открыть";
                icon = Symbol.OpenFile;
            }
            else if (Action.Action.Type == "music_follow_owner")
            {
                txt = Action.IsFollowing ? "Вы подписаны на музыку" : "Подписаться на музыку";
                icon = Action.IsFollowing ? Symbol.SolidStar : Symbol.Add;
            }
            else if (Action.Action.Type == "open_url")
            {
                txt = Action.Title ?? "";
            }

            if (!firstRefresh)
            {
                text.Text = txt;
                symbolIcon.Symbol = icon;
                firstRefresh = true;
            }
            else
            {
                changeText.ChangeTextWithAnimation(txt);
                changeIcon.ChangeSymbolIconWithAnimation(icon);
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (Command != null)
                Command.Execute(null);
            else
                Invoke();
        }

        private async void Invoke()
        {
            if (Action?.Action == null)
                return;

            try
            {
                switch (Action.Action.Type)
                {
                    case "toggle_artist_subscription"
                        when blockBTN?.Artist is not null && blockBTN?.ParentBlock is not null:
                    {
                        var vkService = VK.vkService;

                        if (blockBTN.Artist.IsFollowed)
                            await vkService.UnfollowArtist(Action.ArtistId, blockBTN.ParentBlock.Id);
                        else
                            await vkService.FollowArtist(Action.ArtistId, blockBTN.ParentBlock.Id);

                        blockBTN.Artist.IsFollowed = !blockBTN.Artist.IsFollowed;
                        Refresh();
                        break;
                    }
                    case "play_shuffled_audios_from_block" or "play_audios_from_block":
                    {
                        Task.Run(() =>
                        {
                            var section = new SectionAudio(Action.BlockId, DispatcherQueue.GetForCurrentThread());
                            VK_UI3.Controllers.AudioPlayer.PlayList(section);
                        });

                        break;
                    }
                    case "create_playlist":
                    {
                        var dialog = new CustomDialog();
                        var a = new CreatePlayList();
                        dialog.Content = a;
                        dialog.Background = Brushes.Transparent;

                        void CancelPressedHandler(object s, EventArgs e)
                        {
                            dialog.Close();
                        }

                        a.cancelPressed += CancelPressedHandler;
                        dialog.Show();
                        break;
                    }
                    case "open_section":
                    {
                        VK_UI3.Views.MainView.OpenSection(Action.SectionId);
                        break;
                    }
                    case "music_follow_owner":
                    {
                        var vkService = VK.vkService;

                        if (Action.IsFollowing)
                            await vkService.UnfollowOwner(Action.OwnerId);
                        else
                            await vkService.FollowOwner(Action.OwnerId);

                        Action.IsFollowing = !Action.IsFollowing;
                        Refresh();
                        break;
                    }
                    case "open_url":
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            UseShellExecute = true,
                            FileName = Action.Action.Url
                        });
                        break;
                    }
                }

                Refresh();
            }
            catch (Exception e)
            {
                System.Diagnostics.Debug.WriteLine(e);
            }
        }
    }
}
