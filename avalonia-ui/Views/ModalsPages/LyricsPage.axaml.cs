using Avalonia;
using Avalonia.Controls;
using System.ComponentModel;

namespace VK_UI3.Views.ModalsPages
{
    public partial class LyricsPage : UserControl, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        public LyricsPage()
        {
            InitializeComponent();
            GeniusToggle.Items.Add("Auto");
            GeniusToggle.Items.Add("VK");
            GeniusToggle.Items.Add("Genius");
            GeniusToggle.Items.Add("LRCLib");
            GeniusToggle.SelectedIndex = 0;
        }
    }
}
