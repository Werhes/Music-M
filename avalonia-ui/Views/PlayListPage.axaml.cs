using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using VK_UI3.Controls;
using VK_UI3.Helpers;
using VK_UI3.Helpers.Animations;
using VK_UI3.Helpers.Navigation;
using VK_UI3.Services;
using VK_UI3.VKs.IVK;

namespace VK_UI3.Views
{
    public partial class PlayListPage : UserControl, IWithParameter
    {
        public IVKGetAudio vkGetAudio { get; private set; }
        private readonly DispatcherQueue _dispatcher = DispatcherQueue.GetForCurrentThread();
        private AnimationsChangeImage _coverAnim;
        private bool _bound;

        public PlayListPage()
        {
            InitializeComponent();
            _coverAnim = new AnimationsChangeImage(CoverImage, _dispatcher);
            DetachedFromVisualTree += (_, _) => Unbind();
        }

        public void SetParameter(object parameter)
        {
            if (parameter is IVKGetAudio audio)
                SetAudioSource(audio);
        }

        public void SetAudioSource(IVKGetAudio audio)
        {
            Unbind();
            vkGetAudio = audio;
            if (vkGetAudio == null)
                return;

            Bind();
            UpdateHeader();
            RebuildTracks();
        }

        private void Bind()
        {
            if (vkGetAudio == null || _bound)
                return;
            vkGetAudio.onListUpdate += VkGetAudio_onListUpdate;
            vkGetAudio.onNameUpdated.AddHandler(VkGetAudio_onNameUpdated);
            vkGetAudio.onPhotoUpdated.AddHandler(VkGetAudio_onPhotoUpdated);
            if (vkGetAudio.listAudio is INotifyCollectionChanged ncc)
                ncc.CollectionChanged += ListAudio_CollectionChanged;
            _bound = true;
        }

        private void Unbind()
        {
            if (!_bound || vkGetAudio == null)
                return;
            vkGetAudio.onListUpdate -= VkGetAudio_onListUpdate;
            vkGetAudio.onNameUpdated.RemoveHandler(VkGetAudio_onNameUpdated);
            vkGetAudio.onPhotoUpdated.RemoveHandler(VkGetAudio_onPhotoUpdated);
            if (vkGetAudio.listAudio is INotifyCollectionChanged ncc)
                ncc.CollectionChanged -= ListAudio_CollectionChanged;
            _bound = false;
        }

        private void VkGetAudio_onListUpdate(object sender, EventArgs e) =>
            _dispatcher.TryEnqueue(() =>
            {
                MoreLoading.IsVisible = false;
                RebuildTracks();
                UpdateHeader();
            });

        private void VkGetAudio_onNameUpdated(object sender, EventArgs e) =>
            _dispatcher.TryEnqueue(UpdateHeader);

        private void VkGetAudio_onPhotoUpdated(object sender, EventArgs e) =>
            _dispatcher.TryEnqueue(UpdateHeader);

        private void ListAudio_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e) =>
            _dispatcher.TryEnqueue(RebuildTracks);

        private void UpdateHeader()
        {
            if (vkGetAudio == null)
                return;

            TitleText.Text = string.IsNullOrWhiteSpace(vkGetAudio.name) ? "Музыка" : vkGetAudio.name;

            string owner = null;
            string description = null;
            if (vkGetAudio is PlayListVK playlist && playlist.playlist != null)
            {
                if (playlist.playlist.MainArtists != null && playlist.playlist.MainArtists.Count > 0)
                    owner = string.Join(", ", playlist.playlist.MainArtists.Select(a => a.Name).Where(n => !string.IsNullOrWhiteSpace(n)));
                if (string.IsNullOrWhiteSpace(owner))
                    owner = playlist.playlist.OwnerName;
                description = playlist.playlist.Description;
            }
            else if (vkGetAudio is UserAudio userAudio && userAudio.user != null)
            {
                owner = $"{userAudio.user.FirstName} {userAudio.user.LastName}".Trim();
                description = userAudio.user.Status;
            }

            OwnerText.Text = owner ?? "";
            OwnerText.IsVisible = !string.IsNullOrWhiteSpace(owner);

            var count = vkGetAudio.countTracks;
            var countText = count is null or < 0
                ? $"{vkGetAudio.listAudio.Count} треков"
                : $"Треков: {count}";
            SubtitleText.Text = string.IsNullOrWhiteSpace(description) ? countText : description + " · " + countText;

            ApplyCovers(vkGetAudio.getPhotosList());
        }

        private void ApplyCovers(List<string> photos)
        {
            for (int i = GridThumbs.Children.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(GridThumbs.Children[i], CoverImage) && !ReferenceEquals(GridThumbs.Children[i], CoverGlyph))
                    GridThumbs.Children.RemoveAt(i);
            }

            var urls = photos?.Where(p => !string.IsNullOrWhiteSpace(p)).Take(4).ToList() ?? new List<string>();
            if (urls.Count <= 1)
            {
                CoverImage.IsVisible = true;
                CoverImage.SetValue(Grid.RowSpanProperty, 2);
                CoverImage.SetValue(Grid.ColumnSpanProperty, 2);
                if (urls.Count == 1)
                    _coverAnim.ChangeImageWithAnimation(urls[0]);
                return;
            }

            CoverImage.IsVisible = false;
            for (int i = 0; i < urls.Count; i++)
            {
                var img = new Image { Stretch = Stretch.UniformToFill };
                Grid.SetColumn(img, i % 2);
                Grid.SetRow(img, i / 2);
                if (urls.Count == 3 && i == 0)
                    Grid.SetRowSpan(img, 2);
                GridThumbs.Children.Add(img);
                new AnimationsChangeImage(img, _dispatcher).ChangeImageWithAnimation(urls[i]);
            }
        }

        private void RebuildTracks()
        {
            TracksList.Items.Clear();
            if (vkGetAudio?.listAudio == null)
                return;

            foreach (var track in vkGetAudio.listAudio.ToList())
                TracksList.Items.Add(new TrackControl(track));
        }

        private void PlayAllButton_Click(object sender, RoutedEventArgs e)
        {
            if (vkGetAudio == null || vkGetAudio.listAudio.Count == 0)
                return;
            vkGetAudio.currentTrack = 0;
            MediaPlayerService.PlayList(vkGetAudio);
        }

        private void ShuffleButton_Click(object sender, RoutedEventArgs e)
        {
            if (vkGetAudio == null)
                return;
            try
            {
                vkGetAudio.setShuffle();
                MediaPlayerService.PlayList(vkGetAudio);
            }
            catch
            {
            }
        }

        private void RootScroll_ViewChanged(object sender, ScrollChangedEventArgs e)
        {
            if (vkGetAudio == null || MoreLoading.IsVisible || vkGetAudio.itsAll)
                return;

            if (RootScroll.Extent.Height <= 0)
                return;

            var remaining = RootScroll.Extent.Height - RootScroll.Offset.Y - RootScroll.Viewport.Height;
            if (remaining > 200)
                return;

            if (vkGetAudio.getLoadedTracks)
                return;

            MoreLoading.IsVisible = true;
            try { vkGetAudio.GetTracks(); }
            catch { MoreLoading.IsVisible = false; }
        }
    }
}
