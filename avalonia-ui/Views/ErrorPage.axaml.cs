using Avalonia.Controls;
using VK_UI3.Helpers.Navigation;

namespace VK_UI3.Views
{
    public partial class ErrorPage : UserControl, IWithParameter
    {
        public ErrorPage()
        {
            InitializeComponent();
        }

        public void SetParameter(object parameter)
        {
            SetError(parameter?.ToString() ?? "Неизвестная ошибка");
        }

        public void SetError(string message)
        {
            ErrorText.Text = message;
        }
    }
}
