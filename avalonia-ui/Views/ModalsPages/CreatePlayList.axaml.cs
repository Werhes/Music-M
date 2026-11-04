using System;
using Avalonia.Controls;
using VkNet.Model.Attachments;

namespace VK_UI3.Views.ModalsPages
{
    public partial class CreatePlayList : UserControl
    {
        public EventHandler cancelPressed;

        public CreatePlayList(AudioPlaylist audioPlaylist)
        {
            InitializeComponent();
        }

        public CreatePlayList()
        {
            InitializeComponent();
        }
    }
}