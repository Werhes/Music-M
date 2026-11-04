using VK_UI3.VKs.IVK;
using VkNet.Model.Attachments;
using static VK_UI3.Views.MainView;
using static VK_UI3.Views.SectionView;
using MusicX.Core.Models;

namespace VK_UI3.Views
{
    public class WaitParameters
    {
        public SectionType sectionType;
        public string SectionID;
        public Section section;
        public IVKGetAudio iVKGetAudio;
        public OpenedPlayList openedPlayList;
        public AudioPlaylist Playlist;
        public object moreParams;
        public MainView mainView;
        public string searchText;
    }
}
