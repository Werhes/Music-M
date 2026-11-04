using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using VK_UI3.Helpers.Animations;
using VK_UI3.Helpers.Navigation;
using VK_UI3.Views;
using VK_UI3.VKs;
using VkNet.Model;
using VkNet.Utils;
using static VK_UI3.Views.SectionView;

namespace VK_UI3.Views.Share
{
    public partial class FriendsList : UserControl, IWithParameter
    {
        private readonly ObservableCollection<UserListed> friends = new();
        private FriendsListParametrs friendsListParametrs;
        private readonly DispatcherQueue _dispatcher = DispatcherQueue.GetForCurrentThread();
        private bool itsAll;
        private bool loadingNow;
        private bool isDisableded;

        public FriendsList()
        {
            InitializeComponent();
        }

        public void SetParameter(object parameter)
        {
            if (parameter is FriendsListParametrs p)
                SetFriends(p);
        }

        public void SetFriends(FriendsListParametrs parameters)
        {
            friendsListParametrs = parameters ?? new FriendsListParametrs();
            itsAll = friendsListParametrs.itsAll;
            isDisableded = friendsListParametrs.audio != null || friendsListParametrs.PlayList != null;
            FriendsItems.Items.Clear();
            friends.Clear();

            if (friendsListParametrs.friends != null)
            {
                foreach (var item in friendsListParametrs.friends)
                    AddFriend(item);
            }

            if (!itsAll)
                _ = LoadMoreFriendsAsync();
        }

        private void AddFriend(User user)
        {
            var listed = new UserListed { user = user, isDisabled = isDisableded };
            friends.Add(listed);
            FriendsItems.Items.Add(CreateRow(listed));
        }

        private Control CreateRow(UserListed listed)
        {
            var user = listed.user;
            var avatar = new Avalonia.Controls.Image
            {
                Width = 44,
                Height = 44
            };
            var photo = user.Photo200Orig ?? user.Photo100 ?? user.Photo50;
            if (photo != null)
            {
                var anim = new AnimationsChangeImage(avatar, _dispatcher);
                anim.ChangeImageWithAnimation(photo);
            }

            var name = $"{user.FirstName} {user.LastName}".Trim();
            var panel = new Grid
            {
                ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                ColumnSpacing = 12,
                Margin = new Avalonia.Thickness(0, 0, 0, 8)
            };

            panel.Children.Add(new Border
            {
                Width = 44,
                Height = 44,
                CornerRadius = new Avalonia.CornerRadius(22),
                ClipToBounds = true,
                Child = avatar,
                Background = new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF))
            });

            var texts = new StackPanel { Spacing = 2, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
            texts.Children.Add(new TextBlock { Text = name, FontWeight = FontWeight.SemiBold });
            if (!string.IsNullOrWhiteSpace(user.Status))
                texts.Children.Add(new TextBlock { Text = user.Status, Opacity = 0.6, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis });
            Grid.SetColumn(texts, 1);
            panel.Children.Add(texts);

            var border = new Border
            {
                Child = panel,
                Padding = new Avalonia.Thickness(10),
                CornerRadius = new Avalonia.CornerRadius(8),
                Background = new SolidColorBrush(Color.FromArgb(0x12, 0xFF, 0xFF, 0xFF)),
                Cursor = new Cursor(StandardCursorType.Hand),
                Tag = listed
            };
            border.PointerPressed += Friend_PointerPressed;
            return border;
        }

        private void Friend_PointerPressed(object sender, PointerPressedEventArgs e)
        {
            if (sender is not Border { Tag: UserListed listed })
                return;
            if (!e.GetCurrentPoint(sender as Control).Properties.IsLeftButtonPressed)
                return;

            if (friendsListParametrs?.selectedFriend != null)
            {
                friendsListParametrs.selectedFriend.Invoke(listed.user, EventArgs.Empty);
                return;
            }

            MainView.OpenSection(listed.user.Id.ToString(), SectionType.UserSection);
        }

        private async Task LoadMoreFriendsAsync()
        {
            if (itsAll || loadingNow)
                return;

            loadingNow = true;
            LoadingIndicator.IsVisible = true;
            try
            {
                const int off = 25;
                var parameters = new VkParameters
                {
                    { "count", off },
                    { "fields", "can_see_audio,photo_50,online,photo_100,photo_200_orig,status,nickname,can_write_private_message" },
                    { "offset", friends.Count },
                    { "order", "name" }
                };

                var result = (await VK.api.CallAsync("friends.get", parameters)).ToVkCollectionOf<User>(
                    x => parameters["fields"] != null ? x : new User { Id = x });

                if (result.Count < off)
                    itsAll = true;

                _dispatcher.TryEnqueue(() =>
                {
                    foreach (var item in result)
                        AddFriend(item);
                });
            }
            catch
            {
                itsAll = true;
            }
            finally
            {
                loadingNow = false;
                _dispatcher.TryEnqueue(() => LoadingIndicator.IsVisible = !itsAll && loadingNow);
                LoadingIndicator.IsVisible = false;
            }
        }

        private void scrollView_ScrollChanged(object sender, ScrollChangedEventArgs e)
        {
            if (itsAll || loadingNow)
                return;
            var remaining = scrollView.Extent.Height - scrollView.Offset.Y - scrollView.Viewport.Height;
            if (remaining <= 80)
                _ = LoadMoreFriendsAsync();
        }
    }
}
