using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using MusicX.Core.Models;
using VK_UI3.Helpers;
using VK_UI3.Views;
using VK_UI3.VKs.IVK;

namespace VK_UI3.Controls.Blocks
{
    public partial class ListTracks : UserControl, IBlockAdder
    {
        private SectionAudio sectionAudio;
        private bool connected;

        public ListTracks()
        {
            InitializeComponent();

            DataContextChanged += ListTracks_DataContextChanged;
            AttachedToVisualTree += (_, _) => ListTracks_Loaded();
            DetachedFromVisualTree += (_, _) => ListTracks_Unloaded();
        }

        private void ListTracks_Unloaded()
        {
            VK_UI3.Services.MediaPlayerService.onClickonTrack -= AudioPlayer_onClickonTrack;

            if (connected && sectionAudio != null)
            {
                sectionAudio.onListUpdate -= SectionAudio_onListUpdate;
                connected = false;
            }

            myControl.loadMore = null;
        }

        private void ListTracks_Loaded()
        {
            VK_UI3.Services.MediaPlayerService.onClickonTrack += AudioPlayer_onClickonTrack;

            try
            {
                sectionAudio?.NotifyOnListUpdate();
            }
            catch
            {
            }

            if (sectionAudio == null)
                return;

            myControl.loadMore = sectionAudio.GetTracks;
            if (myControl.CheckIfAllContentIsVisible())
                sectionAudio.GetTracks();
        }

        private void AudioPlayer_onClickonTrack(object sender, EventArgs e)
        {
            if (sender is not ExtendedAudio audio || sectionAudio == null)
                return;

            var ins = sectionAudio.listAudio.IndexOf(audio);

            if (ins < 0)
            {
                audio = sectionAudio.listAudio.FirstOrDefault(a =>
                    a.audio.Id == audio.audio.Id && a.audio.OwnerId == audio.audio.OwnerId);
                ins = sectionAudio.listAudio.IndexOf(audio);
            }

            if (ins >= 0 && ins < myControl.gridView.ItemCount)
            {
                var container = myControl.gridView.ContainerFromIndex(ins) as Control;
                if (container != null)
                {
                    var position = container.TranslatePoint(new Point(0, 0), myControl);
                    if (position == null)
                        return;

                    double itemHeight = position.Value.Y;
                    double itemWidth = position.Value.X;

                    (FindAncestorSectionView() as SectionView)?.ScrollToElement(DataContext as Block, itemHeight);

                    if (myControl.scrollVi != null)
                        myControl.scrollVi.Offset = myControl.scrollVi.Offset
                            .WithX(myControl.scrollVi.Offset.X + itemWidth - 20);
                }
            }
        }

        private SectionView FindAncestorSectionView()
            => this.GetVisualAncestors().OfType<SectionView>().FirstOrDefault();

        public void SetFromBlock(Block block)
        {
            if (block == null)
                return;

            DataContext = block;
        }

        public void SetHeader(string header)
        {
        }

        private void ListTracks_DataContextChanged(object sender, EventArgs args)
        {
            try
            {
                if (DataContext is not Block block)
                    return;

                sectionAudio = new SectionAudio(block, DispatcherQueue.GetForCurrentThread());
                sectionAudio.countTracks = block.Audios.Count;

                myControl.ItemsSource = sectionAudio.listAudio;
                myControl.itsAll = sectionAudio.itsAll;

                if (!connected)
                {
                    sectionAudio.onListUpdate += SectionAudio_onListUpdate;
                    connected = true;
                }
            }
            catch
            {
            }
        }

        private void SectionAudio_onListUpdate(object sender, EventArgs e)
        {
            if (sectionAudio == null)
                return;

            myControl.itsAll = sectionAudio.itsAll;

            if (myControl.CheckIfAllContentIsVisible())
                sectionAudio.GetTracks();
        }

        public void AddBlock(Block block)
        {
            if (sectionAudio == null)
                return;

            foreach (var item in block.Audios)
            {
                sectionAudio.listAudio.Add(new ExtendedAudio(item, sectionAudio));
            }

            sectionAudio.countTracks = sectionAudio.listAudio.Count;
            sectionAudio.Next = block.NextFrom;
            myControl.itsAll = sectionAudio.itsAll;
        }
    }
}
