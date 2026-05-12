using System.Windows;
using monopolyDesktop.Api;

namespace monopolyDesktop
{
    public partial class UserEditWindow : Window
    {
        private readonly bool _isNew;

        public string Username => TbUsername.Text?.Trim() ?? "";
        public string Email => TbEmail.Text?.Trim() ?? "";
        public string Password => TbPassword.Password;
        public string Role => (CbRole.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString() ?? "USER";

        public UserEditWindow(AdminUserDto existing)
        {
            InitializeComponent();
            _isNew = existing == null;
            if (existing != null)
            {
                Title = "Изменить пользователя";
                TbUsername.Text = existing.username ?? "";
                TbEmail.Text = existing.email ?? "";
                TbPasswordLabel.Visibility = Visibility.Collapsed;
                TbPassword.Visibility = Visibility.Collapsed;
                if ((existing.role_name ?? "").ToUpper() == "ADMIN") CbRole.SelectedIndex = 1;
            }
            else
            {
                Title = "Добавить пользователя";
                TbPasswordLabel.Visibility = Visibility.Visible;
                TbPassword.Visibility = Visibility.Visible;
                TbPasswordLabel.Text = "Пароль";
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Username)) { MessageBox.Show(this, "Введите имя пользователя."); return; }
            if (string.IsNullOrWhiteSpace(Email)) { MessageBox.Show(this, "Введите email."); return; }
            if (_isNew && string.IsNullOrEmpty(Password)) { MessageBox.Show(this, "Введите пароль."); return; }
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
