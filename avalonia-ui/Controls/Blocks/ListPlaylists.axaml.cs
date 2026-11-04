using System;
using System.Collections.ObjectModel;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using MusicX.Core.Models;
using VK_UI3.VKs;

namespace VK_UI3.Controls.Blocks
{
    public sealed partial class ListPlaylists : UserControl, IBlockAdder
    {
        private readonly ObservableCollection<Playlist> playlists = new();
        private readonly SemaphoreSlim semaphore = new(1, 1);
        private Block localBlock;

        public ListPlaylists()
        {
            InitializeComponent();

            AttachedToVisualTree += (_, _) => ListPlaylists_Loaded();
            DetachedFromVisualTree += (_, _) => ListPlaylists_Unloaded();
            DataContextChanged += ListPlaylists_DataContextChanged;

            myControl.ItemsSource = playlists;
        }

        private void ListPlaylists_Loaded()
        {
            if (localBlock?.Layout?.Name == "categories_list" && myControl.scrollVi != null)
            {
                myControl.scrollVi.HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
                myControl.scrollVi.VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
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
                if (a.Playlists == null) return;

                DispatcherQueue.GetForCurrentThread().TryEnqueue(() =>
                {
                    foreach (var item in a.Playlists)
                    {
                        playlists.Add(item);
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

        public void SetFromBlock(Block block)
        {
            if (block == null)
                return;

            DataContext = block;
        }

        private void ListPlaylists_DataContextChanged(object sender, EventArgs args)
        {
            try
            {
                if (DataContext is not Block block)
                    return;

                playlists.Clear();
                localBlock = block;

                switch (localBlock.Layout.Name)
                {
                    case "list":
                        myControl.disableLoadMode = true;
                        break;
                    default:
                        myControl.loadMore = load;
                        myControl.ItemsPanelTemplate =
                            Application.Current?.FindResource("GlobalItemsPanelTemplate") as ITemplate<Panel>;
                        break;
                }

                if (block.Meta != null && (block.Meta.anchor == "vibes" || block.Meta.anchor == "genres"))
                {
                    myControl.ItemTemplate = this.Resources["compact"] as IDataTemplate;
                }
                else
                {
                    myControl.ItemTemplate = this.Resources["default"] as IDataTemplate;
                }

                foreach (var item in block.Playlists)
                {
                    playlists.Add(item);
                }

                myControl.itsAll = itsAll;
            }
            catch
            {
            }
        }

        public void AddBlock(Block block)
        {
            localBlock.NextFrom = block.NextFrom;
            DispatcherQueue.GetForCurrentThread().TryEnqueue(() =>
            {
                foreach (var item in block.Playlists)
                {
                    playlists.Add(item);
                }

                myControl.itsAll = itsAll;
            });
        }
    }
}
