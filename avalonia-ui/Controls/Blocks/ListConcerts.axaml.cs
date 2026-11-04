using System;
using System.Collections.ObjectModel;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Controls.Primitives;
using MusicX.Core.Models;
using MusicX.Core.Models.General;
using VK_UI3.VKs;

namespace VK_UI3.Controls.Blocks
{
    public sealed partial class ListConcerts : UserControl, IBlockAdder
    {
        private readonly ObservableCollection<Concert> concerts = new();
        private readonly SemaphoreSlim semaphore = new(1, 1);
        private Block localBlock;

        public ListConcerts()
        {
            InitializeComponent();

            AttachedToVisualTree += (_, _) => ListConcerts_Loaded();
            DetachedFromVisualTree += (_, _) => ListConcerts_Unloaded();
            DataContextChanged += ListConcerts_Loading;

            myControl.ItemsSource = concerts;
        }

        private void ListConcerts_Loaded()
        {
            if (myControl.CheckIfAllContentIsVisible())
                load();
        }

        private void ListConcerts_Unloaded()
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
                if (a.Concerts == null) return;

                DispatcherQueue.GetForCurrentThread().TryEnqueue(() =>
                {
                    foreach (var item in a.Concerts)
                    {
                        concerts.Add(item);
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

        private void ListConcerts_Loading(object sender, EventArgs args)
        {
            try
            {
                if (DataContext is not Block block)
                    return;

                concerts.Clear();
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

                if (block.Concerts != null)
                {
                    foreach (var item in block.Concerts)
                        concerts.Add(item);
                }

                myControl.itsAll = itsAll;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ListConcerts loading error: {ex.Message}");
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
                if (block.Concerts != null)
                {
                    foreach (var item in block.Concerts)
                        concerts.Add(item);
                }

                myControl.itsAll = itsAll;
            });
        }
    }
}
