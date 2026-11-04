using System;
using Avalonia.Controls;
using MusicX.Core.Models;

namespace VK_UI3.Controls.Blocks
{
    public sealed partial class TextsBlockControl : UserControl
    {
        private Block block;

        public TextsBlockControl()
        {
            InitializeComponent();
            DataContextChanged += OwnerCell_DataContextChanged;
        }

        private void OwnerCell_DataContextChanged(object sender, EventArgs args)
        {
            if (DataContext is not Block data)
                return;

            block = data;
            if (block.Texts != null && block.Texts.Count > 0)
                Title.Text = block.Texts[0].Value;
        }

        public void SetFromBlock(Block data)
        {
            if (data == null)
                return;

            DataContext = data;
        }
    }
}
