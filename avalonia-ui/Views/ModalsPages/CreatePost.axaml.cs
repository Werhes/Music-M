using System;
using Avalonia.Controls;
using VkNet.Model;
using VkNet.Model.Attachments;

namespace VK_UI3.Views.ModalsPages
{
    public partial class CreatePost : UserControl
    {
        public EventHandler cancelPressed;

        public CreatePost(AudioPlaylist audioPlaylist, Group group)
        {
            InitializeComponent();
        }

        public CreatePost(AudioPlaylist audioPlaylist, long userID)
        {
            InitializeComponent();
        }

        public CreatePost()
        {
            InitializeComponent();
        }
    }
}