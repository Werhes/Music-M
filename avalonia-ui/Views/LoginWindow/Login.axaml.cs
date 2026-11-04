using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using VK_UI3.Helpers.Navigation;
using VK_UI3.Views;
using VK_UI3.VKs;

namespace VK_UI3.Views.LoginWindow
{
    public partial class Login : UserControl, NavigateArgsSender
    {
        internal LoginNavFrame Frame { get; private set; }

        public Login()
        {
            InitializeComponent();
            Frame = new LoginNavFrame(this);
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            var login = LoginBox.Text?.Trim();
            if (string.IsNullOrEmpty(login))
            {
                SendArgs(new ArgSender { ErrorText = "Введите логин" });
                return;
            }

            try
            {
                _ = new VKAuth(this).LoginAsync(login);
                Frame.Navigate(typeof(waitPage), this, null);
            }
            catch (Exception ex)
            {
                SendArgs(new ArgSender { ErrorText = ex.Message });
            }
        }

        private void LoginBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                LoginButton_Click(sender, e);
        }

        private void SkipButton_Click(object sender, RoutedEventArgs e)
        {
            OpenMain();
        }

        internal static void OpenMain()
        {
            if (MainWindow.mainWindow != null)
                MainWindow.mainWindow.ContentHost.Content = new MainView();
        }

        public void SendArgs(ArgSender argSender)
        {
            errorTextBlock.Text = argSender?.ErrorText ?? "";
            errorTextBlock.IsVisible = !string.IsNullOrEmpty(errorTextBlock.Text);
        }

        public Task<string> DialogMessageShow(string message)
        {
            var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            Dispatcher.UIThread.Post(async () =>
            {
                try
                {
                    var text = new TextBlock
                    {
                        Text = message ?? "",
                        TextWrapping = TextWrapping.Wrap
                    };
                    var ok = new Button
                    {
                        Content = "Ок",
                        HorizontalAlignment = HorizontalAlignment.Right,
                        MinWidth = 88
                    };
                    var panel = new StackPanel
                    {
                        Margin = new Thickness(20),
                        Spacing = 16
                    };
                    panel.Children.Add(text);
                    panel.Children.Add(ok);

                    var window = new Window
                    {
                        Title = "Music M",
                        Width = 440,
                        SizeToContent = SizeToContent.Height,
                        MinHeight = 160,
                        WindowStartupLocation = WindowStartupLocation.CenterOwner,
                        CanResize = false,
                        Content = panel
                    };
                    ok.Click += (_, _) => window.Close();
                    window.Closed += (_, _) => tcs.TrySetResult(string.Empty);

                    var owner = TopLevel.GetTopLevel(this) as Window ?? MainWindow.mainWindow;
                    if (owner != null)
                        await window.ShowDialog(owner);
                    else
                        window.Show();
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            });
            return tcs.Task;
        }

        public async Task<string> InputTextDialogAsyncCapthca(Uri imageUrl)
        {
            Bitmap bitmap = null;
            MemoryStream stream = null;
            try
            {
                using var http = new HttpClient();
                var bytes = await http.GetByteArrayAsync(imageUrl);
                stream = new MemoryStream(bytes);
                bitmap = new Bitmap(stream);
            }
            catch
            {
                stream?.Dispose();
                bitmap = null;
            }

            var tcs = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
            Dispatcher.UIThread.Post(async () =>
            {
                try
                {
                    var input = new TextBox { Watermark = "Капча", Height = 36 };
                    var image = new Image
                    {
                        Source = bitmap,
                        MaxHeight = 140,
                        Stretch = Stretch.Uniform,
                        IsVisible = bitmap != null
                    };
                    var ok = new Button { Content = "Подтвердить", MinWidth = 120 };
                    var cancel = new Button { Content = "Отмена", MinWidth = 120 };
                    var buttons = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Spacing = 8,
                        HorizontalAlignment = HorizontalAlignment.Right
                    };
                    buttons.Children.Add(ok);
                    buttons.Children.Add(cancel);

                    var panel = new StackPanel { Margin = new Thickness(20), Spacing = 12 };
                    panel.Children.Add(image);
                    panel.Children.Add(input);
                    panel.Children.Add(buttons);

                    var window = new Window
                    {
                        Title = "Введите капчу",
                        Width = 420,
                        SizeToContent = SizeToContent.Height,
                        MinHeight = 180,
                        WindowStartupLocation = WindowStartupLocation.CenterOwner,
                        CanResize = false,
                        Content = panel
                    };

                    void Finish(string value)
                    {
                        tcs.TrySetResult(value ?? "");
                        window.Close();
                    }

                    ok.Click += (_, _) => Finish(input.Text);
                    cancel.Click += (_, _) => Finish(string.Empty);
                    input.KeyDown += (_, e) =>
                    {
                        if (e.Key == Key.Enter)
                            Finish(input.Text);
                    };
                    window.Closed += (_, _) =>
                    {
                        tcs.TrySetResult(string.Empty);
                        stream?.Dispose();
                    };

                    var owner = TopLevel.GetTopLevel(this) as Window ?? MainWindow.mainWindow;
                    if (owner != null)
                        await window.ShowDialog(owner);
                    else
                        window.Show();
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                    stream?.Dispose();
                }
            });
            return await tcs.Task;
        }

        internal sealed class LoginNavFrame
        {
            private readonly Login _login;
            private readonly Stack<Control> _back = new();

            public LoginNavFrame(Login login)
            {
                _login = login;
            }

            public bool Navigate(Type sourcePageType, object parameter, object transition)
            {
                if (sourcePageType == typeof(MainView))
                {
                    OpenMain();
                    return true;
                }

                if (Activator.CreateInstance(sourcePageType) is not Control page)
                    return false;

                if (parameter != null && page is IWithParameter withParameter)
                    withParameter.SetParameter(parameter);

                if (_login.LoginFrame.Content is Control current)
                    _back.Push(current);

                _login.LoginForm.IsVisible = false;
                _login.LoginFrame.IsVisible = true;
                _login.LoginFrame.Content = page;
                return true;
            }

            public void GoBack(ArgSender argSender)
            {
                if (_back.Count > 0)
                {
                    _login.LoginFrame.Content = _back.Pop();
                    if (_login.LoginFrame.Content is NavigateArgsSender sender)
                        sender.SendArgs(argSender);
                    return;
                }

                _login.LoginFrame.Content = null;
                _login.LoginFrame.IsVisible = false;
                _login.LoginForm.IsVisible = true;
                _login.SendArgs(argSender);
            }
        }
    }
}
