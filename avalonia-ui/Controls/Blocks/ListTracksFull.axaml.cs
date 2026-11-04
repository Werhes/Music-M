using System;
using System.Collections.Generic;
using System.ComponentModel;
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
    public partial class ListTracksFull : UserControl, IBlockAdder, INotifyPropertyChanged
    {
        public SectionAudio sectionAudio;
        private bool connected;

        public static readonly StyledProperty<List<VkNet.Model.Attachments.Audio>> TracksProperty =
            AvaloniaProperty.Register<ListTracksFull, List<VkNet.Model.Attachments.Audio>>(nameof(Tracks), new List<VkNet.Model.Attachments.Audio>());

        public List<VkNet.Model.Attachments.Audio> Tracks
        {
            get => GetValue(TracksProperty);
            set => SetValue(TracksProperty, value);
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public ListTracksFull()
        {
            InitializeComponent();

            DataContextChanged += ListTracks_DataContextChanged;
            AttachedToVisualTree += (_, _) => ListTracksFull_Loaded();
            DetachedFromVisualTree += (_, _) => ListTracksFull_Unloaded();
        }

        private void ListTracksFull_Loaded()
        {
            VK_UI3.Services.MediaPlayerService.onClickonTrack += AudioPlayer_onClickonTrack;
        }

        private void AudioPlayer_onClickonTrack(object sender, EventArgs e)
        {
            if (sectionAudio == null || sender is not ExtendedAudio audio)
                return;

            var ins = sectionAudio.listAudio.IndexOf(audio);

            if (ins < 0)
            {
                audio = sectionAudio.listAudio.FirstOrDefault(a =>
                    a.audio.Id == audio.audio.Id && a.audio.OwnerId == audio.audio.OwnerId);
                ins = sectionAudio.listAudio.IndexOf(audio);
            }

            if (ins >= 0 && ins < TrackListView.ItemCount)
            {
                var container = TrackListView.ContainerFromIndex(ins) as Control;
                if (container != null)
                {
                    var position = container.TranslatePoint(new Point(0, 0), TrackListView);
                    if (position == null)
                        return;

                    double itemHeight = position.Value.Y;

                    var sectionPage = this.GetVisualAncestors().OfType<SectionView>().FirstOrDefault();
                    sectionPage?.ScrollToElement(DataContext as Block, itemHeight);
                }
            }
        }

        private void ListTracksFull_Unloaded()
        {
            VK_UI3.Services.MediaPlayerService.onClickonTrack -= AudioPlayer_onClickonTrack;

            try
            {
                if (sectionAudio != null)
                    sectionAudio.onListUpdate -= SectionAudio_onListUpdate;
            }
            catch
            {
            }

            connected = false;
        }

        private void ListTracks_DataContextChanged(object sender, EventArgs args)
        {
            try
            {
                if (DataContext is not Block block)
                    return;

                sectionAudio = new SectionAudio(block, DispatcherQueue.GetForCurrentThread());
                sectionAudio.countTracks = block.Audios.Count;
                TrackListView.ItemsSource = sectionAudio.listAudio;
                OnPropertyChanged(nameof(sectionAudio));

                if (!connected)
                {
                    connected = true;
                    sectionAudio.onListUpdate += SectionAudio_onListUpdate;
                }
            }
            catch
            {
            }
        }

        protected void OnPropertyChanged(string propertyName)
        {
            DispatcherQueue.GetForCurrentThread().TryEnqueue(() =>
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            });
        }

        private void SectionAudio_onListUpdate(object sender, EventArgs e)
        {
            OnPropertyChanged(nameof(sectionAudio));
        }

        public void SetFromBlock(Block block)
        {
            if (block == null)
                return;

            DataContext = block;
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
        }
    }
}
