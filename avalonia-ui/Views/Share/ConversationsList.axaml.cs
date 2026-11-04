using System;
using Avalonia.Controls;
using VkNet.Model.Attachments;
using Avalonia.Input;
using Avalonia.Media;
using VK_UI3.Helpers.Navigation;
using VK_UI3.Views;
using VkNet.Enums.SafetyEnums;
using VkNet.Model;
using static VK_UI3.Views.SectionView;

namespace VK_UI3.Views.Share
{
    public class ConversationsListParams
    {
        public GetConversationsResult result;
        public bool itsAll;
        public AudioPlaylist PlayList { get; internal set; }
        internal EventHandler selectedDialog;
    }

    public partial class ConversationsList : UserControl, IWithParameter
    {
        public ConversationsList()
        {
            InitializeComponent();
        }

        public void SetParameter(object parameter)
        {
            if (parameter is ConversationsListParams p)
                SetConversations(p);
        }

        public void SetConversations(ConversationsListParams parameters)
        {
            ConversationsItems.Items.Clear();
            if (parameters?.result?.Items == null)
                return;

            foreach (var item in parameters.result.Items)
            {
                var peer = item.Conversation?.Peer;
                if (peer == null)
                    continue;

                var title = ResolveTitle(item, parameters.result);
                var row = new Border
                {
                    Padding = new Avalonia.Thickness(12),
                    Margin = new Avalonia.Thickness(0, 0, 0, 6),
                    CornerRadius = new Avalonia.CornerRadius(8),
                    Background = new SolidColorBrush(Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF)),
                    Cursor = new Cursor(StandardCursorType.Hand),
                    Child = new TextBlock
                    {
                        Text = title,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    },
                    Tag = peer.Id
                };
                row.PointerPressed += (_, e) =>
                {
                    if (!e.GetCurrentPoint(row).Properties.IsLeftButtonPressed)
                        return;
                    if (row.Tag is long id)
                        MainView.OpenSection(id.ToString(), SectionType.UserSection);
                };
                ConversationsItems.Items.Add(row);
            }
        }

        private static string ResolveTitle(ConversationAndLastMessage item, GetConversationsResult result)
        {
            var peer = item.Conversation?.Peer;
            if (peer == null)
                return "Диалог";

            if (peer.Type == ConversationPeerType.User && result.Profiles != null)
            {
                foreach (var profile in result.Profiles)
                {
                    if (profile.Id == peer.Id)
                        return $"{profile.FirstName} {profile.LastName}".Trim();
                }
            }

            if (peer.Type == ConversationPeerType.Group && result.Groups != null)
            {
                foreach (var group in result.Groups)
                {
                    if (group.Id == System.Math.Abs(peer.Id))
                        return group.Name ?? $"Группа {group.Id}";
                }
            }

            if (!string.IsNullOrWhiteSpace(item.Conversation?.ChatSettings?.Title))
                return item.Conversation.ChatSettings.Title;

            return $"Диалог {peer.Id}";
        }
    }
}
