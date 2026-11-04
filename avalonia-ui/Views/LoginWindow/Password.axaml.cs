using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using VK_UI3.Helpers.Animations;
using VK_UI3.Helpers.Navigation;
using VK_UI3.VKs;

namespace VK_UI3.Views.LoginWindow
{
    public partial class Password : UserControl, NavigateArgsSender, IWithParameter
    {
        internal VKAuth vk;
        public string FirstName { get; set; } = "Незнакомец";
        public string Photo200 { get; set; } = "null";
        public string Phone { get; set; } = "***********";

        private AnimationsChangeImage _avatar;

        public Password()
        {
            InitializeComponent();
        }

        public void SetParameter(object parameter)
        {
            if (parameter is not Password source)
                return;

            vk = source.vk;
            FirstName = source.FirstName;
            Photo200 = source.Photo200;
            Phone = source.Phone;
            Apply();
        }

        private void Apply()
        {
            var named = !string.IsNullOrEmpty(FirstName) && FirstName != "Незнакомец";
            NameText.Text = FirstName ?? "";
            NameText.IsVisible = named;

            var hasPhone = !string.IsNullOrEmpty(Phone) && Phone != "***********";
            PhoneText.Text = Phone ?? "";
            PhoneText.IsVisible = hasPhone;

            if (!string.IsNullOrEmpty(Photo200) && Photo200 != "null")
            {
                Avatar.IsVisible = true;
                _avatar ??= new AnimationsChangeImage(Avatar, DispatcherQueue.GetForCurrentThread());
                _avatar.ChangeImageWithAnimation(Photo200);
            }
            else
            {
                Avatar.IsVisible = false;
            }
        }

        private void SubmitButton_Click(object sender, RoutedEventArgs e)
        {
            vk?.AuthAsync(PasswordBox.Text);
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                SubmitButton_Click(sender, e);
        }

        public void SendArgs(ArgSender argSender)
        {
            errorTextBlock.Text = argSender?.ErrorText ?? "";
            errorTextBlock.IsVisible = !string.IsNullOrEmpty(errorTextBlock.Text);
        }
    }
}
