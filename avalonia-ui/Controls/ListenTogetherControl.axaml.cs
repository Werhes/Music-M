using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using MusicX.Core.Services;
using MusicX.Services;
using System;
using System.Text;
using System.Threading.Tasks;
using VK_UI3.ViewModels.Controls;

namespace VK_UI3.Controls
{
    public sealed partial class ListenTogetherControl : UserControl
    {
        public ListenTogetherControlViewModel ViewModel { get; }

        public ListenTogetherControl()
        {
            InitializeComponent();
            ViewModel = StaticService.Container.GetRequiredService<ListenTogetherControlViewModel>();
            DataContext = ViewModel;

            ViewModel.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName is nameof(ListenTogetherControlViewModel.IsConnected)
                    or nameof(ListenTogetherControlViewModel.IsSessionHost)
                    or nameof(ListenTogetherControlViewModel.IsLoading))
                {
                    UpdateVisibility();
                }
            };

            UpdateVisibility();
        }

        private void UpdateVisibility()
        {
            ConnectedPanel.IsVisible = ViewModel.IsConnected;
            DisconnectedPanel.IsVisible = !ViewModel.IsConnected;
            HostSessionsPanel.IsVisible = ViewModel.IsSessionHost;
            OpenLinkButton.IsVisible = ViewModel.IsSessionHost;
            LoadingRing.IsVisible = ViewModel.IsLoading;
            ConnectPanel.IsVisible = !ViewModel.IsLoading;
            StopButton.Content = ViewModel.IsSessionHost ? "Завершить сессию" : "Отключиться";
        }

        private async void StartSessionButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await ViewModel.StartSessionAsync();
                ShowNotification($"Сессия создана! ID: {ViewModel.Service.SessionId}\nID скопирован в буфер обмена.");
                TryCopySessionId();
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("Ошибка создания сессии", ex);
            }
        }

        private async void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await ViewModel.ConnectToSessionAsync(SessionIdBox.Text);
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("Ошибка подключения к сессии", ex);
            }
        }

        private async void StopButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await ViewModel.StopAsync();
            }
            catch (Exception ex)
            {
                await ShowErrorAsync("Ошибка", ex);
            }
        }

        private void OpenLinkButton_Click(object sender, RoutedEventArgs e)
        {
            ShowNotification($"ID сессии: {ViewModel.Service.SessionId}\nID скопирован в буфер обмена.");
            TryCopySessionId();
        }

        private void TryCopySessionId()
        {
            try
            {
                var dataPackage = new Windows.ApplicationModel.DataTransfer.DataPackage();
                dataPackage.SetText(ViewModel.Service.SessionId);
                Windows.ApplicationModel.DataTransfer.Clipboard.SetContent(dataPackage);
            }
            catch { }
        }

        private Task ShowErrorAsync(string title, Exception ex)
        {
            var detailsBuilder = new StringBuilder();
            detailsBuilder.AppendLine($"Тип: {ex.GetType().FullName}");
            detailsBuilder.AppendLine($"Сообщение: {ex.Message}");
            if (ex.InnerException != null)
                detailsBuilder.AppendLine($"Inner: {ex.InnerException.Message}");

            ShowNotification($"{title}\n{detailsBuilder}", isError: true);
            return Task.CompletedTask;
        }

        private async void ShowNotification(string message, bool isError = false)
        {
            NotificationText.Text = message;
            NotificationBorder.IsVisible = true;
            NotificationBorder.Background = isError
                ? new SolidColorBrush(Colors.DarkRed)
                : (Application.Current?.Resources.TryGetValue("SystemAccentColor", out var brush) == true && brush is IBrush b
                    ? b
                    : new SolidColorBrush(Colors.DodgerBlue));

            await Task.Delay(3000);
            NotificationBorder.IsVisible = false;
        }
    }
}
