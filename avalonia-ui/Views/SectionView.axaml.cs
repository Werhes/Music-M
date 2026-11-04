using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using MusicX.Core.Models;
using VK_UI3.Controls;
using VK_UI3.Controls.Blocks;
using VK_UI3.Helpers.Navigation;
using VK_UI3.VKs;

namespace VK_UI3.Views
{
    public partial class SectionView : UserControl, IWithParameter
    {
        public enum SectionType
        {
            None,
            Artist,
            Search,
            MyListAudio,
            PlayList,
            UserPlayListList,
            UserSection,
            MessConv,
            ConversDialogs,
            LoadFriends,
            CustomIVKGetAudio,
            WhatListening,
        }

        public static SectionView openedSectionView;
        public Section section;
        public SectionType sectionType = SectionType.None;
        public ObservableCollection<Block> blocks = new();

        private string nextLoad;
        private bool loadedAll;
        private bool blockLoad;
        private readonly DispatcherQueue _dispatcher = DispatcherQueue.GetForCurrentThread();

        public SectionView()
        {
            InitializeComponent();
            openedSectionView = this;
        }

        public void SetParameter(object parameter)
        {
            if (parameter is Section s)
                SetSection(s);
            else if (parameter is SectionNavArgs args)
            {
                sectionType = args.Type;
                TitleText.Text = args.Title ?? Describe(args.Type);
                SubtitleText.Text = string.IsNullOrWhiteSpace(args.SectionId)
                    ? "Каталог загружается через WaitView."
                    : $"id: {args.SectionId}";
            }
            else if (parameter is string title)
            {
                TitleText.Text = title;
            }
        }

        public void ScrollToElement(MusicX.Core.Models.Block element, double point)
        {
            var ins = blocks.IndexOf(element);
            if (ins < 0 || ins >= BlocksList.ItemCount)
                return;

            if (BlocksList.ContainerFromIndex(ins) is not Control container)
                return;

            var position = container.TranslatePoint(new Avalonia.Point(0, 0), BlocksList);
            if (position == null)
                return;

            var target = position.Value.Y + point - 5;
            scrollVIew.Offset = scrollVIew.Offset.WithY(Math.Max(0, target));
        }

        public void SetSection(Section sect)
        {
            section = sect;
            nextLoad = sect?.NextFrom;
            loadedAll = string.IsNullOrEmpty(nextLoad);
            TitleText.Text = sect?.Title ?? "Раздел";
            SubtitleText.Text = "";
            BlocksList.Items.Clear();
            blocks.Clear();

            if (sect?.Blocks != null && sect.Blocks.Count > 0)
                loadBlocks(sect.Blocks);
            else if (!string.IsNullOrEmpty(sect?.Id))
                _ = LoadMoreAsync();
        }

        private void loadBlocks(System.Collections.Generic.List<Block> list)
        {
            _dispatcher.TryEnqueue(() =>
            {
                foreach (var item in list)
                {
                    var existingIndex = blocks.ToList().FindIndex(b => b.Id == item.Id);
                    if (existingIndex >= 0 && existingIndex < BlocksList.Items.Count
                        && BlocksList.Items[existingIndex] is BlockControl existing
                        && existing.FindListTracks() is ListTracks tracks)
                    {
                        tracks.AddBlock(item);
                        continue;
                    }

                    if (existingIndex >= 0)
                        continue;

                    blocks.Add(item);
                    BlocksList.Items.Add(CreateBlockControl(item));
                }
                blockLoad = false;
                LoadingIndicator.IsVisible = false;
            });
        }

        private Control CreateBlockControl(Block block)
        {
            string key = string.IsNullOrEmpty(block.Layout?.Name)
                ? block.DataType
                : $"{block.DataType}_{block.Layout.Name}";

            if (key != null && key.Contains("music_audios"))
            {
                var list = new ListTracks();
                list.SetFromBlock(block);
                return new BlockControl(block.Layout?.Title ?? block.DataType ?? "Треки", list);
            }

            if (key != null && (key.Contains("music_playlists") || key.Contains("recommended_playlists")))
            {
                var list = new ListPlaylists();
                list.SetFromBlock(block);
                return new BlockControl(block.Layout?.Title ?? "Плейлисты", list);
            }

            if (key != null && key.Contains("catalog_banners"))
            {
                var banner = new BigBannerControl();
                banner.SetFromBlock(block);
                return banner;
            }

            if (key != null && (key == "links" || key.StartsWith("links_")))
            {
                var links = new ListLinks();
                links.SetFromBlock(block);
                return new BlockControl(block.Layout?.Title ?? "Ссылки", links);
            }

            if (key != null && key.Contains("audio_stream_mix"))
            {
                var mix = new MixControl();
                mix.SetFromBlock(block);
                return mix;
            }

            var title = block.Layout?.Title ?? block.DataType ?? "Блок";
            return new BlockControl(title, new TextBlock
            {
                Text = string.IsNullOrWhiteSpace(title) ? (key ?? "Блок") : title,
                Opacity = 0.65,
                TextWrapping = Avalonia.Media.TextWrapping.Wrap
            });
        }

        private async Task LoadMoreAsync()
        {
            if (blockLoad || loadedAll || section == null || string.IsNullOrEmpty(section.Id))
                return;

            blockLoad = true;
            LoadingIndicator.IsVisible = true;
            try
            {
                var sectin = await VK.vkService.GetSectionAsync(section.Id, nextLoad);
                nextLoad = sectin.Section.NextFrom;
                if (sectin.Section.NextFrom == null)
                    loadedAll = true;
                section = sectin.Section;
                if (sectin.Section.Blocks?.Count > 0)
                    loadBlocks(sectin.Section.Blocks);
                else
                {
                    blockLoad = false;
                    LoadingIndicator.IsVisible = false;
                }
            }
            catch
            {
                blockLoad = false;
                LoadingIndicator.IsVisible = false;
            }
        }

        private void scrollVIew_ViewChanged(object sender, ScrollChangedEventArgs e)
        {
            if (loadedAll || blockLoad)
                return;
            var remaining = scrollVIew.Extent.Height - scrollVIew.Offset.Y - scrollVIew.Viewport.Height;
            if (remaining <= 80)
                _ = LoadMoreAsync();
        }

        private static string Describe(SectionType type) => type switch
        {
            SectionType.MyListAudio => "Моя музыка",
            SectionType.PlayList => "Плейлист",
            SectionType.UserPlayListList => "Плейлисты",
            SectionType.Search => "Поиск",
            SectionType.Artist => "Исполнитель",
            SectionType.LoadFriends => "Друзья",
            SectionType.WhatListening => "Что слушают",
            SectionType.UserSection => "Раздел",
            SectionType.CustomIVKGetAudio => "Аудио",
            SectionType.ConversDialogs => "Вложения",
            _ => "Раздел"
        };
    }

    public sealed class SectionNavArgs
    {
        public string SectionId { get; set; }
        public SectionView.SectionType Type { get; set; }
        public string Title { get; set; }
    }
}
