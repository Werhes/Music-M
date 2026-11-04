using Avalonia.Controls;
using VK_UI3.Helpers;
using VK_UI3.Helpers.Navigation;
using VK_UI3.VKs;
using VkNet.AudioBypassService.Models.Ecosystem;

namespace VK_UI3.Views.LoginWindow
{
    public partial class ChooseVerMethods : UserControl, IWithParameter
    {
        internal VKAuth vk;
        public ObservableRangeCollection<EcosystemVerificationMethod> VerificationMethods { get; set; }

        private bool _loading;

        public ChooseVerMethods()
        {
            InitializeComponent();
        }

        public void SetParameter(object parameter)
        {
            if (parameter is not ChooseVerMethods source)
                return;

            vk = source.vk;
            VerificationMethods = source.VerificationMethods;
            _loading = true;
            MethodsList.ItemsSource = VerificationMethods;
            _loading = false;
        }

        private void MethodsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_loading || vk == null)
                return;
            if (MethodsList.SelectedItem is not EcosystemVerificationMethod method)
                return;

            _ = vk.NextStepAsync(method.Name, method.Info);
        }
    }
}
