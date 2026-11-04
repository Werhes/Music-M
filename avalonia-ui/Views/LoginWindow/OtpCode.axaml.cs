using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using VK_UI3.Helpers.Navigation;
using VK_UI3.VKs;
using VkNet.AudioBypassService.Models.Auth;

namespace VK_UI3.Views.LoginWindow
{
    public partial class OtpCode : UserControl, NavigateArgsSender, IWithParameter
    {
        internal VKAuth vk;
        public int CodeLength { get; set; }
        public string Info { get; set; }
        public LoginWay loginWay { get; set; } = LoginWay.None;
        public bool HasAnotherVerificationMethods { get; set; }

        public OtpCode()
        {
            InitializeComponent();
        }

        public void SetParameter(object parameter)
        {
            if (parameter is not OtpCode source)
                return;

            vk = source.vk;
            CodeLength = source.CodeLength;
            Info = source.Info;
            loginWay = source.loginWay;
            HasAnotherVerificationMethods = source.HasAnotherVerificationMethods;
            Apply();
        }

        private void Apply()
        {
            var txt = "Вам был отправлен код авторизации.";
            if (loginWay == LoginWay.Codegen)
                txt = "Ваш код был сгенерирован приложением для генерации";
            else if (loginWay == LoginWay.CallReset)
                txt = "Вам сейчас позвонят и продиктуют код авторизации";
            else if (loginWay == LoginWay.Email)
                txt = "Ваш код авторизации был отправлен на ваш Mail";
            else if (loginWay == LoginWay.Sms)
                txt = "Ваш код авторизации был отправлен в смс сообщении";
            else if (loginWay == LoginWay.Push)
                txt = "Ваш код авторизации был отправлен в приложение ВК на Вашем мобильном устройстве.";
            else if (loginWay == LoginWay.ReserveCode)
                txt = "Используйте резервный код из сохранённого Вами списка.";

            if (!string.IsNullOrEmpty(Info))
            {
                if (loginWay == LoginWay.Sms)
                    txt += " на номер " + Info;
                else if (loginWay != LoginWay.Push && loginWay != LoginWay.ReserveCode)
                    txt += $" ({Info})";
            }

            InfoText.Text = txt;
            AnotherButton.IsVisible = HasAnotherVerificationMethods;
        }

        private void SubmitButton_Click(object sender, RoutedEventArgs e)
        {
            vk?.Vk2FaCompleteAsync(CodeBox.Text);
        }

        private void CodeBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                SubmitButton_Click(sender, e);
        }

        private void AnotherButton_Click(object sender, RoutedEventArgs e)
        {
            vk?.ShowAnotherVerificationMethodsAsync();
        }

        public void SendArgs(ArgSender argSender)
        {
            errorTextBlock.Text = argSender?.ErrorText ?? "";
            errorTextBlock.IsVisible = !string.IsNullOrEmpty(errorTextBlock.Text);
        }
    }
}
