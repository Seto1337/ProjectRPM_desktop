using System;
using System.Windows;

namespace monopolyDesktop
{
    public partial class UserBalanceWindow : Window
    {
        public int ShopBalance { get; private set; }

        public UserBalanceWindow(string username, int currentBalance)
        {
            InitializeComponent();
            TbUser.Text = "Пользователь: " + (username ?? "");
            TbBalance.Text = currentBalance.ToString();
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TbBalance.Text?.Trim(), out var val) || val < 0)
            {
                MessageBox.Show(this, "Введите целое число ≥ 0.");
                return;
            }
            ShopBalance = val;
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
