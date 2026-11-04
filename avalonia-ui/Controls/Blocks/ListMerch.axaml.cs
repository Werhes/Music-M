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
    public sealed partial class ListMerch : UserControl, IBlockAdder
    {
        private readonly ObservableCollection<MarketItem> merch = new();
        private readonly SemaphoreSlim semaphore = new(1, 1);
        private Block localBlock;

        public ListMerch()
        {
            InitializeComponent();

            AttachedToVisualTree += (_, _) => ListMerch_Loaded();
            DetachedFromVisualTree += (_, _) => ListMerch_Unloaded();
            DataContextChanged += ListMerch_Loading;

            myControl.ItemsSource = merch;
        }

        private void ListMerch_Loaded()
        {
            if (localBlock?.Layout?.Name?.Contains("list") == true && myControl.scrollVi != null)
            {
                myControl.scrollVi.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
                myControl.scrollVi.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            }

            if (myControl.CheckIfAllContentIsVisible())
                load();
        }

        private void ListMerch_Unloaded()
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
                if (a?.Section == null) return;

                localBlock.NextFrom = a.Section.NextFrom;

                Block merchBlock = null;
                foreach (var block in a.Section.Blocks)
                {
                    if (block.MarketItems != null && block.MarketItems.Count > 0)
                    {
                        merchBlock = block;
                        break;
                    }
                }

                if (merchBlock?.MarketItems == null) return;

                DispatcherQueue.GetForCurrentThread().TryEnqueue(() =>
                {
                    foreach (var item in merchBlock.MarketItems)
                    {
                        merch.Add(item);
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

        private void ListMerch_Loading(object sender, EventArgs args)
        {
            try
            {
                if (DataContext is not Block block)
                    return;

                merch.Clear();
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
                        break;
                }

                myControl.ItemTemplate = this.Resources["default"] as IDataTemplate;

                if (block.MarketItems != null)
                {
                    foreach (var item in block.MarketItems)
                        merch.Add(item);
                }

                myControl.itsAll = itsAll;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in ListMerch_Loading: {ex.Message}");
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
                if (block.MarketItems != null)
                {
                    foreach (var item in block.MarketItems)
                        merch.Add(item);
                }

                myControl.itsAll = itsAll;
            });
        }
    }
}
