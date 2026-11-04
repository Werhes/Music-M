using Avalonia.Controls;
using MusicX.Core.Models;

namespace VK_UI3.Controllers
{
    public class NavSettings
    {
        public string MyMusicItem { get; set; }
        public string Icon { get; set; }
        public Section section { get; set; }
    }

    public partial class NavMenuController : UserControl
    {
        public NavSettings navSettings { get; set; }

        public NavMenuController()
        {
            InitializeComponent();
            DataContext = this;
        }
    }
}
