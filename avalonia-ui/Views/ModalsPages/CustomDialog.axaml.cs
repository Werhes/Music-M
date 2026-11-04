using Avalonia.Controls;

namespace VK_UI3.Views.ModalsPages
{
    public partial class CustomDialog : Window
    {
        public object Content
        {
            get => DialogContent?.Content;
            set
            {
                if (DialogContent != null)
                    DialogContent.Content = value;
            }
        }

        public CustomDialog()
        {
            InitializeComponent();
        }

        public void Hide() => Close();
    }
}
