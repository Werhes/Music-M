using Avalonia.Controls;

namespace VK_UI3.Views
{
    /// <summary>
    /// Stub полноэкранного плеера до полного порта.
    /// </summary>
    public partial class FullScreenWindow : Window
    {
        public FullScreenWindow()
        {
            InitializeComponent();
        }

        /// <summary>Совместимость с WinUI Window.Activate().</summary>
        public void ActivateWinUi()
        {
            Show();
        }
    }
}
