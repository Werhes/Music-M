using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using VK_UI3.Compat;
using VK_UI3.DB;
using VK_UI3.Helpers;
using VK_UI3.Helpers.Animations;
using VK_UI3.Helpers.Navigation;
using VK_UI3.Views;
using VK_UI3.Views.ModalsPages;
using VK_UI3.Views.Share;
using VK_UI3.Views.Controls;
using VK_UI3.VKs;
using VK_UI3.VKs.IVK;
using VkNet.Model.Attachments;
using static VK_UI3.Views.SectionView;

namespace VK_UI3.Controls
{
    public sealed partial class PlaylistControl : UserControl
    {
        private readonly DispatcherQueue _dispatcherQueue = DispatcherQueue.GetForCurrentThread();

        public PlaylistControl()
        {
            InitializeComponent();

            AnimationsChangeFontIcon = new AnimationsChangeFontIcon(PlayPause, this._dispatcherQueue);
            titleAnim = new AnimationsChangeText(Title, this._dispatcherQueue);
            descrAnim = new AnimationsChangeText(Subtitle, this._dispatcherQueue);

            AttachedToVisualTree += (_, _) => PlaylistControl_Loaded();
            DetachedFromVisualTree += (_, _) => PlaylistControl_Unloaded();

            DataContextChanged += RecommsPlaylist_DataContextChanged;

            EnsureFlyout();
        }

        private CustomFlyout flyOutm;
        private bool _flyoutHooked;

        private void EnsureFlyout()
        {
            if (_flyoutHooked)
                return;

            flyOutm = ContextFlyout as CustomFlyout;
            if (flyOutm == null)
                return;

            _flyoutHooked = true;
            flyOutm.Opening += FlyOutm_Opening;
            flyOutm.Closed += FlyOutm_Closing;
        }

        private void FlyOutm_Closing(object sender, EventArgs args)
        {
            CreatePostItem.Items.Clear();
        }

        private void FlyOutm_Opening(object sender, EventArgs args)
        {
            _ = createShareGoupsMenu();
        }

        private async Task createShareGoupsMenu()
        {
            _dispatcherQueue.TryEnqueue(() =>
            {
                var item = new MenuItem { Header = "У себя", Icon = new FontIcon { Glyph = "\uE902" } };

                item.Click += (_, _) =>
                {
                    var dialog = new CustomDialog();
                    var a = new CreatePost(_PlayList, AccountsDB.activeAccount.id);
                    dialog.Content = a;
                    dialog.Background = Brushes.Transparent;

                    a.cancelPressed += (s, _) =>
                    {
                        dialog.Close();

                        if (s is AudioPlaylist)
                        {
                            TempPlayLists.TempPlayLists.updateNextRequest = true;
                        }
                    };

                    dialog.Show();
                };

                CreatePostItem.Items.Add(item);
            });

            var groups = await GroupsGet.getGroups();
            _dispatcherQueue.TryEnqueue(() =>
            {
                foreach (var group in groups)
                {
                    var item = new MenuItem { Header = group.Name, Icon = new FontIcon { Glyph = "\uE902" } };

                    item.Click += (_, _) =>
                    {
                        var dialog = new CustomDialog();
                        var a = new CreatePost(_PlayList, group);
                        dialog.Content = a;
                        dialog.Background = Brushes.Transparent;

                        a.cancelPressed += (s, _) =>
                        {
                            dialog.Close();

                            if (s is AudioPlaylist)
                            {
                                TempPlayLists.TempPlayLists.updateNextRequest = true;
                            }
                        };

                        dialog.Show();
                    };

                    CreatePostItem.Items.Add(item);
                }
            });
        }

        private void PlaylistControl_Loaded()
        {
            EnsureFlyout();
            VK_UI3.Services.MediaPlayerService.oniVKUpdate += AudioPlayer_oniVKUpdate;
        }

        private void PlaylistControl_Unloaded()
        {
            VK_UI3.Services.MediaPlayerService.oniVKUpdate -= AudioPlayer_oniVKUpdate;
            DataContextChanged -= RecommsPlaylist_DataContextChanged;
        }

        private void AudioPlayer_oniVKUpdate(object sender, EventArgs e)
        {
            updatePlayState();
        }

        private void updatePlayState(bool prin = false, bool pause = false)
        {
            _dispatcherQueue.TryEnqueue(() =>
            {
                string icon = "\uE768";

                if (prin)
                {
                    icon = pause ? "\uE768" : "\uE769";
                }
                else if (isThisPlayList_Now_Play &&
                         VK_UI3.Services.MediaPlayerService.MediaPlayer.PlaybackSession.PlaybackState !=
                         Windows.Media.Playback.MediaPlaybackState.Paused)
                {
                    icon = "\uE769";
                }

                if (!isThisPlayList_Now_Play)
                {
                    if (!entered)
                        _ = FadeAsync(btnGrid, 0, 100);
                }
                else
                {
                    _ = FadeAsync(btnGrid, 1, 100);
                }

                AnimationsChangeFontIcon.ChangeFontIconWithAnimation(icon);
            });
        }

        public bool isThisPlayList_Now_Play
        {
            get
            {
                if (_PlayList == null || VK_UI3.Services.MediaPlayerService.iVKGetAudio == null)
                    return false;

                if (VK_UI3.Services.MediaPlayerService.iVKGetAudio is not PlayListVK playlistVk)
                    return false;

                var playlist = playlistVk.playlist;

                if (playlist == _PlayList)
                    return true;

                if (playlist.Id == _PlayList.Id && playlist.OwnerId == _PlayList.OwnerId &&
                    playlist.AccessKey == _PlayList.AccessKey)
                    return true;

                if (playlist.Original != null)
                {
                    if (playlist.Id == playlist.Original.PlaylistId &&
                        playlist.OwnerId == playlist.Original.OwnerId &&
                        playlist.AccessKey == playlist.Original.AccessKey)
                        return true;
                }

                return false;
            }
        }

        private AnimationsChangeText titleAnim { get; set; }
        private AnimationsChangeText descrAnim { get; set; }

        public static readonly StyledProperty<ObservableRangeCollection<AudioPlaylist>> PlaylistItemsProperty =
            AvaloniaProperty.Register<PlaylistControl, ObservableRangeCollection<AudioPlaylist>>(nameof(_PlaylistItems));

        public StyledProperty<ObservableRangeCollection<AudioPlaylist>> PlaylistItems => PlaylistItemsProperty;

        public ObservableRangeCollection<AudioPlaylist> _PlaylistItems
        {
            get => GetValue(PlaylistItemsProperty);
            set => SetValue(PlaylistItemsProperty, value);
        }

        public async void AddRemove_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!_PlayList.IsFollowing)
                {
                    if (_PlayList.Original != null)
                    {
                        await VK.vkService.AddPlaylistAsync(_PlayList.Original.PlaylistId,
                            _PlayList.Original.OwnerId, _PlayList.Original.AccessKey);
                        var js = await VK.vkService.AddPlaylistAsync(_PlayList.Original.PlaylistId,
                            _PlayList.Original.OwnerId, _PlayList.Original.AccessKey);
                        _PlayList = await VK.api.Audio.GetPlaylistByIdAsync((long)js["owner_id"],
                            (long)js["playlist_id"]);
                    }
                    else
                    {
                        await VK.vkService.AddPlaylistAsync(_PlayList.Id, _PlayList.OwnerId, _PlayList.AccessKey);
                        var js = await VK.vkService.AddPlaylistAsync(_PlayList.Id, _PlayList.OwnerId,
                            _PlayList.AccessKey);
                        _PlayList = await VK.api.Audio.GetPlaylistByIdAsync((long)js["owner_id"],
                            (long)js["playlist_id"]);
                    }
                }
                else
                {
                    if (_PlayList.Follower != null)
                    {
                        await VK.vkService.DeletePlaylistAsync(_PlayList.Follower.PlaylistId,
                            _PlayList.Follower.OwnerId);
                    }
                    else
                    {
                        await VK.vkService.DeletePlaylistAsync(_PlayList.Id, _PlayList.OwnerId);
                    }

                    if (_PlayList.Original != null)
                        _PlayList = await VK.api.Audio.GetPlaylistByIdAsync(_PlayList.Original.OwnerId,
                            _PlayList.Original.PlaylistId);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            updateAddedBTN();
        }

        private AnimationsChangeFontIcon AnimationsChangeFontIcon;
        private AnimationsChangeImage animationsChangeImage;

        private AudioPlaylist _PlayList { get; set; }

        private void RecommsPlaylist_DataContextChanged(object sender, EventArgs args)
        {
            if (DataContext == null) return;
            _PlayList = DataContext as AudioPlaylist;

            update();
        }

        public void update()
        {
            AnimationsChangeFontIcon.ChangeFontIconWithAnimation("\uF5B0");
            if (_PlayList == null) return;

            if (_PlayList.Description != null)
            {
                descrAnim.ChangeTextWithAnimation(_PlayList.Description);
            }
            else if (_PlayList.MainArtists != null && _PlayList.MainArtists.Count != 0)
            {
                descrAnim.ChangeTextWithAnimation(_PlayList.MainArtists[0].Name);
            }

            titleAnim.ChangeTextWithAnimation(_PlayList.Title);

            if (_PlayList.Year != null)
            {
                TextYear.IsVisible = true;
                gridTextYear.IsVisible = true;
                TextYear.Text = _PlayList.Year.ToString();
            }
            else
            {
                TextYear.IsVisible = false;
                gridTextYear.IsVisible = false;
            }

            if (_PlayList.Thumbs != null)
            {
                List<string> list = new List<string>();
                foreach (var item in _PlayList.Thumbs)
                {
                    string photo = item.Photo600 ?? item.Photo1200 ?? item.Photo300 ?? item.Photo34 ??
                        item.Photo270 ?? item.Photo135 ?? item.Photo68;
                    list.Add(photo);
                }

                GridThumbs.AddImagesToGrid(list);
            }
            else if (_PlayList.Cover != null)
            {
                GridThumbs.AddImagesToGrid(_PlayList.Cover);
            }

            updateAddedBTN();
            updatePlayState();

            _ = FadeAsync(fadeOp, 1, 200);
        }

        private void updateAddedBTN()
        {
            _dispatcherQueue.TryEnqueue(() =>
            {
                bool canEdit = _PlayList.Permissions.Edit;
                bool canDelete = _PlayList.Permissions.Delete;

                editAlbum.IsVisible = canEdit;
                DeleteAlbum.IsVisible = canDelete;

                AddRemove.IsVisible = true;

                if (_PlayList.Permissions.Edit)
                    AddRemove.IsVisible = false;

                if (!_PlayList.IsFollowing && !_PlayList.Permissions.Follow)
                    AddRemove.IsVisible = false;

                if (AddRemove.IsVisible)
                {
                    if (!_PlayList.IsFollowing && _PlayList.OwnerId != AccountsDB.activeAccount.id)
                    {
                        AddRemove.Header = "Добавить к себе";
                        AddRemove.Icon = new SymbolIcon(Symbol.Add);
                    }
                    else
                    {
                        AddRemove.Header = "Отписаться";
                        AddRemove.Icon = new SymbolIcon(Symbol.Delete);
                    }
                }
            });
        }

        private bool entered;

        private void UserControl_PointerEntered(object sender, PointerEventArgs e)
        {
            entered = true;
            _ = FadeAsync(btnGrid, 1, 100);
        }

        private void UserControl_PointerExited(object sender, PointerEventArgs e)
        {
            entered = false;
            if (!isThisPlayList_Now_Play)
            {
                _ = FadeAsync(btnGrid, 0, 100);
            }
        }

        private void UserControl_PointerPressed(object sender, PointerEventArgs e)
        {
            if (e.GetCurrentPoint(sender as Visual).Properties.IsLeftButtonPressed)
            {
                if (iVKGetAudio == null)
                    MainView.OpenPlayList(_PlayList);
                else
                    MainView.OpenPlayList(iVKGetAudio);
            }
        }

        private IVKGetAudio iVKGetAudio = null;

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            if (isThisPlayList_Now_Play)
            {
                if (VK_UI3.Services.MediaPlayerService.MediaPlayer.PlaybackSession.PlaybackState !=
                    Windows.Media.Playback.MediaPlaybackState.Paused)
                {
                    VK_UI3.Services.MediaPlayerService.MediaPlayer.Pause();
                    updatePlayState(true, true);
                }
                else
                {
                    VK_UI3.Services.MediaPlayerService.MediaPlayer.Play();
                    updatePlayState(true, false);
                }
            }
            else
            {
                AnimationsChangeFontIcon.ChangeFontIconWithAnimation("\uE916");
                Task.Run(async () =>
                {
                    iVKGetAudio = new PlayListVK(_PlayList, _dispatcherQueue);
                    iVKGetAudio.PlayThis();
                });
            }
        }

        private void editAlbum_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new CustomDialog();

            var a = new CreatePlayList(_PlayList);

            dialog.Content = a;
            dialog.Background = Brushes.Transparent;

            a.cancelPressed += (s, args) =>
            {
                if (s is AudioPlaylist playlist)
                {
                    _PlayList = playlist;
                    _ = FadeAsync(fadeOp, 0, 150);
                }

                try
                {
                    dialog.Close();
                }
                catch
                {
                }
            };

            dialog.Show();
        }

        private async void DeleteAlbum_Click(object sender, RoutedEventArgs e)
        {
            _dispatcherQueue.TryEnqueue(async () =>
            {
                TempPlayLists.TempPlayLists.updateNextRequest = true;
                await VK.api.Audio.DeletePlaylistAsync(_PlayList.OwnerId, _PlayList.Id);
                var index = _PlaylistItems.IndexOf(_PlayList);
                if (index != -1)
                    _PlaylistItems.RemoveAt(index);
            });
        }

        private void GenerateAlbum_Click(object sender, RoutedEventArgs e)
        {
            MainView.mainView.openGenerator(_PlayList,
                unicID: $"playlist_{_PlayList.OwnerId}_{_PlayList.Id}", genBy: $"genBy {_PlayList.Title}");
        }

        private void ShareFriendsList_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new CustomDialog();

            var frame = new NavFrame { Padding = new Thickness(0, 30, 0, 30) };
            dialog.Content = frame;
            dialog.Background = Brushes.Transparent;

            var waitParameters = new WaitParameters
            {
                sectionType = SectionType.LoadFriends,
                moreParams = new FriendsListParametrs { PlayList = _PlayList }
            };

            if (waitParameters.moreParams is FriendsListParametrs paramsFr)
            {
                paramsFr.selectedFriend += (_, _) =>
                {
                    dialog.Close();
                };
            }

            dialog.Show();

            frame.Navigate(typeof(WaitView), waitParameters);
        }

        private void ShareDialogsList_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new CustomDialog();

            var frame = new NavFrame { Padding = new Thickness(0, 30, 0, 30) };
            dialog.Content = frame;
            dialog.Background = Brushes.Transparent;

            var waitParameters = new WaitParameters
            {
                sectionType = SectionType.ConversDialogs,
                moreParams = new ConversationsListParams { PlayList = _PlayList }
            };

            if (waitParameters.moreParams is ConversationsListParams paramsFr)
            {
                paramsFr.selectedDialog += (_, _) =>
                {
                    dialog.Close();
                };
            }

            dialog.Show();

            frame.Navigate(typeof(WaitView), waitParameters);
        }

        private static async Task FadeAsync(Control control, double to, double durationMs)
        {
            var animation = new Animation
            {
                Duration = TimeSpan.FromMilliseconds(durationMs),
                Easing = new LinearEasing(),
                FillMode = FillMode.Forward,
                Children =
                {
                    new KeyFrame { Cue = new Cue(0d), Setters = { new Setter(Visual.OpacityProperty, control.Opacity) } },
                    new KeyFrame { Cue = new Cue(1d), Setters = { new Setter(Visual.OpacityProperty, to) } },
                },
            };

            try
            {
                await animation.RunAsync(control);
            }
            catch
            {
                control.Opacity = to;
            }
        }
    }
}
