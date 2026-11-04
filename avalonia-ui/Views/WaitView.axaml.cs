using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using MusicX.Core.Models;
using MusicX.Core.Models.General;
using VK_UI3.DB;
using VK_UI3.Helpers.Navigation;
using VK_UI3.Views.Share;
using VK_UI3.VKs;
using VK_UI3.VKs.IVK;
using VkNet.Utils;
using static VK_UI3.Views.SectionView;

namespace VK_UI3.Views
{
    public partial class WaitView : UserControl, IWithParameter
    {
        private WaitParameters waitParameters;
        private readonly DispatcherQueue _dispatcher = DispatcherQueue.GetForCurrentThread();
        private HandlerContainer handlerContainer = new();
        private bool _loading;

        public class HandlerContainer
        {
            public EventHandler Handler { get; set; }
            public EventHandler HandlerException { get; set; }
        }

        public WaitView()
        {
            InitializeComponent();
            AttachedToVisualTree += WaitView_AttachedToVisualTree;
            DetachedFromVisualTree += WaitView_DetachedFromVisualTree;
        }

        public void SetParameter(object parameter)
        {
            waitParameters = parameter as WaitParameters;
        }

        private void WaitView_AttachedToVisualTree(object sender, VisualTreeAttachmentEventArgs e)
        {
            MainWindow.onRefreshClicked += MainWindow_onRefreshClicked;
            _ = LoadAsync();
        }

        private void WaitView_DetachedFromVisualTree(object sender, VisualTreeAttachmentEventArgs e)
        {
            MainWindow.onRefreshClicked -= MainWindow_onRefreshClicked;
            handlerContainer.Handler = null;
            handlerContainer.HandlerException = null;
        }

        private void MainWindow_onRefreshClicked(object sender, EventArgs e)
        {
            if (MainView.mainView?.ContentFramePublic?.Content is not WaitView)
                return;

            ShowLoading();
            _ = LoadAsync();
        }

        private void ShowLoading()
        {
            LoadingOverlay.IsVisible = true;
        }

        private void HideLoading()
        {
            LoadingOverlay.IsVisible = false;
        }

        private void ShowContent(Control page)
        {
            _dispatcher.TryEnqueue(() =>
            {
                frameSection.Content = page;
                HideLoading();
            });
        }

        private void ShowError(Exception ex)
        {
            var page = new ErrorPage();
            page.SetError(ex?.Message ?? "Неизвестная ошибка");
            ShowContent(page);
        }

        public async Task LoadAsync()
        {
            if (_loading)
                return;
            _loading = true;
            ShowLoading();
            DetachHandlers();

            try
            {
                if (waitParameters == null)
                {
                    ShowError(new InvalidOperationException("Нет параметров загрузки"));
                    return;
                }

                await (waitParameters.sectionType switch
                {
                    SectionType.None => loadSection(waitParameters.SectionID),
                    SectionType.Artist => LoadArtistSection(waitParameters.SectionID),
                    SectionType.UserSection => LoadUserSection(waitParameters.SectionID),
                    SectionType.Search => string.IsNullOrEmpty(waitParameters.searchText)
                        ? loadSection(waitParameters.SectionID)
                        : LoadSearchSection(waitParameters.searchText),
                    SectionType.PlayList => LoadPlayList(handlerContainer),
                    SectionType.UserPlayListList => UserPlayListList(),
                    SectionType.MyListAudio => LoadMyAudioList(handlerContainer),
                    SectionType.ConversDialogs => LoadDialogs(),
                    SectionType.LoadFriends => LoadFriends(),
                    SectionType.CustomIVKGetAudio => LoadCustomiVKGetAudio(handlerContainer),
                    SectionType.WhatListening => ShowExistingStub(new WhatListeningPage(), "Страница «Что слушают» подключится после полного порта."),
                    _ => LoadPlaceholder("Раздел")
                });

                if (waitParameters.sectionType == SectionType.Search)
                    MainView.mainView?.showSearch();
                else
                    MainView.mainView?.hideSearch();
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
            finally
            {
                _loading = false;
            }
        }

        private void DetachHandlers()
        {
            var audio = waitParameters?.iVKGetAudio;
            if (audio != null)
            {
                if (handlerContainer.Handler != null)
                    audio.onListUpdate -= handlerContainer.Handler;
                if (handlerContainer.HandlerException != null)
                    audio.onErrorLoad -= handlerContainer.HandlerException;
            }

            handlerContainer.Handler = null;
            handlerContainer.HandlerException = null;
        }

        private Task LoadPlaceholder(string title)
        {
            var page = new SectionView();
            page.SetParameter(new SectionNavArgs { Title = title, Type = waitParameters.sectionType, SectionId = waitParameters.SectionID });
            ShowContent(page);
            return Task.CompletedTask;
        }

        private Task ShowExistingStub(Control stub, string message)
        {
            var note = new TextBlock
            {
                Text = message,
                TextWrapping = TextWrapping.Wrap,
                Opacity = 0.75,
                Margin = new Thickness(0, 0, 0, 12)
            };
            DockPanel.SetDock(note, Dock.Top);
            var panel = new DockPanel { Margin = new Thickness(16) };
            panel.Children.Add(note);
            panel.Children.Add(stub);
            ShowContent(panel);
            return Task.CompletedTask;
        }

        private async Task LoadArtistSection(string artistId)
        {
            var artist = await VK.vkService.GetAudioArtistAsync(artistId);
            await ShowCatalog(artist);
        }

        private async Task LoadUserSection(string ownerID)
        {
            var user = await VK.vkService.GetAudioUser(ownerID);
            await ShowCatalog(user);
        }

        private async Task LoadSearchSection(string query)
        {
            if (string.IsNullOrEmpty(query))
                return;

            var res = await VK.vkService.GetAudioSearchAsync(query);
            await ShowCatalog(res);
        }

        private async Task ShowCatalog(ResponseData data)
        {
            var sectionId = data?.Catalog?.DefaultSection;
            if (string.IsNullOrEmpty(sectionId) && data?.Catalog?.Sections != null && data.Catalog.Sections.Count > 0)
                sectionId = data.Catalog.Sections[0].Id;

            if (!string.IsNullOrEmpty(sectionId))
            {
                await loadSection(sectionId);
                return;
            }

            if (data?.Section != null)
                loadSectionObject(data.Section);
            else
                await LoadPlaceholder("Раздел");
        }

        private async Task UserPlayListList()
        {
            await Task.Run(async () =>
            {
                try
                {
                    if (!long.TryParse(waitParameters.SectionID, out var id))
                        id = AccountsDB.activeAccount.id;
                    var list = await VK.api.Audio.GetPlaylistsAsync(id, 100);
                    _dispatcher.TryEnqueue(() =>
                    {
                        var page = new UserPlayList();
                        page.SetPlaylists(list, id, waitParameters.openedPlayList);
                        ShowContent(page);
                    });
                }
                catch (Exception ex)
                {
                    ShowError(ex);
                }
            });
        }

        private Task LoadPlayList(HandlerContainer hc)
        {
            return Task.Run(() =>
            {
                if (waitParameters.iVKGetAudio == null && waitParameters.Playlist != null)
                    waitParameters.iVKGetAudio = new PlayListVK(waitParameters.Playlist, _dispatcher);

                NavigateToPlayListWhenReady(waitParameters.iVKGetAudio, hc);
            });
        }

        private Task LoadMyAudioList(HandlerContainer hc)
        {
            waitParameters.iVKGetAudio = new UserAudio(AccountsDB.activeAccount.id, _dispatcher);
            NavigateToPlayListWhenReady(waitParameters.iVKGetAudio, hc, startLoad: false);
            return Task.CompletedTask;
        }

        private Task LoadCustomiVKGetAudio(HandlerContainer hc)
        {
            NavigateToPlayListWhenReady(waitParameters.iVKGetAudio, hc, startLoad: waitParameters.iVKGetAudio?.listAudio.Count == 0);
            return Task.CompletedTask;
        }

        private void NavigateToPlayListWhenReady(IVKGetAudio audio, HandlerContainer hc, bool startLoad = false)
        {
            if (audio == null)
            {
                ShowError(new InvalidOperationException("Нет источника аудио"));
                return;
            }

            if (audio.listAudio.Count != 0)
            {
                ShowPlayList(audio);
                return;
            }

            hc.Handler = (sender, e) =>
            {
                audio.onListUpdate -= hc.Handler;
                hc.Handler = null;
                ShowPlayList(audio);
            };
            hc.HandlerException = (sender, e) =>
            {
                audio.onErrorLoad -= hc.HandlerException;
                var msg = (e as ErrorLoad)?.exception?.Message ?? e?.ToString() ?? "Ошибка загрузки";
                ShowError(new Exception(msg));
            };

            audio.onListUpdate += hc.Handler;
            audio.onErrorLoad += hc.HandlerException;

            if (audio.listAudio.Count != 0)
            {
                audio.onListUpdate -= hc.Handler;
                audio.onErrorLoad -= hc.HandlerException;
                hc.Handler = null;
                hc.HandlerException = null;
                ShowPlayList(audio);
                return;
            }

            if (startLoad && !audio.getLoadedTracks)
                audio.GetTracks();
        }

        private void ShowPlayList(IVKGetAudio audio)
        {
            var page = new PlayListPage();
            page.SetAudioSource(audio);
            ShowContent(page);
        }

        private async Task loadSection(string sectionID)
        {
            if (string.IsNullOrWhiteSpace(sectionID))
            {
                await LoadPlaceholder("Раздел");
                return;
            }

            await Task.Run(async () =>
            {
                try
                {
                    var sectin = await VK.vkService.GetSectionAsync(sectionID);
                    waitParameters.section = sectin.Section;
                    loadSectionObject(sectin.Section);
                }
                catch (Exception ex)
                {
                    ShowError(ex);
                }
            });
        }

        private void loadSectionObject(Section section)
        {
            var page = new SectionView();
            page.SetSection(section);
            ShowContent(page);
        }

        private async Task LoadFriends()
        {
            await Task.Run(async () =>
            {
                try
                {
                    var parameters = new VkNet.Utils.VkParameters
                    {
                        { "count", 25 },
                        { "fields", "can_see_audio,photo_50,online,photo_100,photo_200_orig,status,nickname,can_write_private_message" },
                        { "offset", 0 },
                        { "order", "name" }
                    };

                    var result = (await VK.api.CallAsync("friends.get", parameters))
                        .ToVkCollectionOf<VkNet.Model.User>(x => parameters["fields"] != null ? x : new VkNet.Model.User { Id = x });

                    var args = waitParameters.moreParams as FriendsListParametrs ?? new FriendsListParametrs();
                    args.friends = result;
                    args.itsAll = result.Count < 25;

                    _dispatcher.TryEnqueue(() =>
                    {
                        var page = new FriendsList();
                        page.SetFriends(args);
                        ShowContent(page);
                    });
                }
                catch (Exception ex)
                {
                    ShowError(ex);
                }
            });
        }

        private async Task LoadDialogs()
        {
            await Task.Run(async () =>
            {
                try
                {
                    var parameters = new VkNet.Model.RequestParams.GetConversationsParams
                    {
                        Count = 50,
                        Offset = 0,
                        Extended = true,
                        Fields = new[]
                        {
                            "photo_max_orig",
                            "online",
                            "can_write_private_message"
                        }
                    };

                    var result = await VK.api.Messages.GetConversationsAsync(parameters);
                    var args = waitParameters.moreParams as ConversationsListParams ?? new ConversationsListParams();
                    args.result = result;
                    args.itsAll = result.Count < 50;

                    _dispatcher.TryEnqueue(() =>
                    {
                        var page = new ConversationsList();
                        page.SetConversations(args);
                        ShowContent(page);
                    });
                }
                catch (Exception ex)
                {
                    ShowError(ex);
                }
            });
        }
    }
}
