using System;
using System.Collections.ObjectModel;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Controls.Primitives;
using MusicX.Core.Models;
using VK_UI3.VKs;

namespace VK_UI3.Controls.Blocks
{
    public sealed partial class ListVideo : UserControl, IBlockAdder
    {
        private readonly ObservableCollection<Video> video = new();
        private readonly SemaphoreSlim semaphore = new(1, 1);
        private Block localBlock;

        public ListVideo()
        {
            InitializeComponent();

            AttachedToVisualTree += (_, _) => ListPlaylists_Loaded();
            DetachedFromVisualTree += (_, _) => ListPlaylists_Unloaded();
            DataContextChanged += ListPlaylists_Loading;

            myControl.ItemsSource = video;
        }

        private void ListPlaylists_Loaded()
        {
            if (localBlock?.Layout?.Name == "categories_list" && myControl.scrollVi != null)
            {
                myControl.scrollVi.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
                myControl.scrollVi.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            }

            if (myControl.CheckIfAllContentIsVisible())
                load();
        }

        private void ListPlaylists_Unloaded()
        {
            myControl.loadMore = null;
        }

        public bool itsAll => localBlock?.NextFrom == null;

        private async void load()
        {
            await semaphore.WaitAsync();
            try
            {
                if (localBlock?.NextFrom == null) return;
                var a = await VK.vkService.GetSectionAsync(localBlock.Id, localBlock.NextFrom);
                localBlock.NextFrom = a.Section.NextFrom;

                DispatcherQueue.GetForCurrentThread().TryEnqueue(() =>
                {
                    if (a.Videos == null) return;
                    foreach (var item in a.Videos)
                    {
                        video.Add(item);
                    }

                    myControl.itsAll = itsAll;

                    if (myControl.CheckIfAllContentIsVisible())
                        load();
                });
            }
            finally
            {
                semaphore.Release();
            }
        }

        private void ListPlaylists_Loading(object sender, EventArgs args)
        {
            try
            {
                if (DataContext is not Block block)
                    return;

                video.Clear();
                localBlock = block;

                switch (localBlock.Layout?.Name)
                {
                    case "list":
                        myControl.disableLoadMode = true;
                        break;
                    default:
                        myControl.loadMore = load;
                        myControl.ItemsPanelTemplate =
                            Application.Current?.FindResource("GlobalItemsPanelTemplate") as ITemplate<Panel>;
                        myControl.disableLoadMode = false;
                        break;
                }

                if (block.Videos != null)
                {
                    foreach (var item in block.Videos)
                        video.Add(item);
                }

                if (block.ArtistVideos != null)
                {
                    foreach (var item in block.ArtistVideos)
                        video.Add(item);
                }

                myControl.itsAll = itsAll;
            }
            catch
            {
            }
        }

        public void SetFromBlock(Block block)
        {
            if (block == null)
                return;

            DataContext = block;
        }

        public void AddBlock(Block block)
        {
            if (localBlock != null)
                localBlock.NextFrom = block.NextFrom;

            DispatcherQueue.GetForCurrentThread().TryEnqueue(() =>
            {
                if (block.Videos != null)
                {
                    foreach (var item in block.Videos)
                        video.Add(item);
                }

                if (block.ArtistVideos != null)
                {
                    foreach (var item in block.ArtistVideos)
                        video.Add(item);
                }

                myControl.itsAll = itsAll;
            });
        }
    }
}
