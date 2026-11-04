using System;
using VkNet.Model;
using VkNet.Model.Attachments;
using VkNet.Utils;

namespace VK_UI3.Views.Share
{
    public class FriendsListParametrs
    {
        internal bool itsAll;
        internal VkCollection<User> friends;
        internal Audio audio;
        internal EventHandler selectedFriend;
        public AudioPlaylist PlayList { get; internal set; }
    }

    public class UserListed
    {
        public User user { get; set; }
        public bool isDisabled { get; set; }
    }
}
