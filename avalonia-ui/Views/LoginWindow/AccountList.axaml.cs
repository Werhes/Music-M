using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using VK_UI3.DB;

namespace VK_UI3.Views.LoginWindow
{
    public partial class AccountList : UserControl
    {
        public AccountList()
        {
            InitializeComponent();
            Reload();
        }

        private void Reload()
        {
            AccountsList.Items.Clear();
            foreach (var account in AccountsDB.GetAllAccounts())
            {
                AccountsList.Items.Add(new ListBoxItem
                {
                    Content = string.IsNullOrWhiteSpace(account.Name) ? $"id {account.id}" : account.Name,
                    Tag = account
                });
            }
        }

        private void AddAccountButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainWindow.mainWindow != null)
                MainWindow.mainWindow.ContentHost.Content = new Login();
        }

        private void ContinueButton_Click(object sender, RoutedEventArgs e)
        {
            if (AccountsList.SelectedItem is ListBoxItem { Tag: AccountsDB.Accounts account })
                AccountsDB.ActivateAccount(account.id);
            else if (AccountsDB.GetAllAccounts().FirstOrDefault() is { } first)
                AccountsDB.ActivateAccount(first.id);

            if (MainWindow.mainWindow != null)
                MainWindow.mainWindow.ContentHost.Content = new MainView();
        }
    }
}
