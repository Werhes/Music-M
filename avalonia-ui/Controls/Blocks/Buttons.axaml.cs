using System;
using Avalonia;
using Avalonia.Controls;
using MusicX.Core.Models;
using VK_UI3.Views.Controls;
using static VK_UI3.Views.Controls.BlockButtonView;

namespace VK_UI3.Controls.Blocks
{
    public sealed partial class Buttons : UserControl
    {
        private Block block => DataContext as Block;

        public Buttons()
        {
            InitializeComponent();
            DataContextChanged += Buttons_DataContextChanged;
        }

        private void Buttons_DataContextChanged(object sender, EventArgs args)
        {
            if (DataContext is not Block bloc)
                return;

            gridV.Items.Clear();

            if (bloc.Actions == null)
                return;

            foreach (var action in bloc.Actions)
            {
                Control buttonElement = null;

                if (bloc.Layout?.Name == "crop_slider")
                {
                    buttonElement = new MixCropButton
                    {
                        Margin = new Thickness(0, 10, 15, 10),
                        DataContext = action,
                    };
                }
                else if (bloc.Layout?.Name == "large_slider" && bloc.Layout.Style == "artist_mix")
                {
                    buttonElement = new ArtistMixButton
                    {
                        Margin = new Thickness(0, 10, 15, 10),
                        DataContext = action,
                    };
                }
                else if (bloc.Layout?.Name == "horizontal_buttons")
                {
                    var viewModel = new BlockBTN(action, parentBlock: block);
                    var button = new BlockButtonView
                    {
                        Margin = new Thickness(0, 10, 15, 10),
                        DataContext = viewModel,
                        blockBTN = viewModel,
                        Height = 45,
                        MinWidth = 170
                    };

                    button.Command = button.InvokeCommand;

                    button.Refresh();
                    buttonElement = button;
                }

                if (buttonElement != null)
                    gridV.Items.Add(buttonElement);
            }
        }
    }
}
