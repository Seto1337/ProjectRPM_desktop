using System.Windows;
using Microsoft.Win32;
using monopolyDesktop.Api;

namespace monopolyDesktop
{
    public partial class ShopItemEditWindow : Window
    {
        private readonly bool _isNew;

        public string ItemName => TbName.Text?.Trim() ?? "";
        public string ItemType => (CbType.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content?.ToString()?.ToLower() ?? "theme";
        public int Price => int.TryParse(TbPrice.Text?.Trim(), out var p) && p >= 0 ? p : 0;
        public string ImagePath => string.IsNullOrWhiteSpace(TbImagePath.Text) ? null : TbImagePath.Text.Trim();

        public ShopItemEditWindow(ShopItemDto existing)
        {
            InitializeComponent();
            _isNew = existing == null;
            if (existing != null)
            {
                Title = "Изменить предмет";
                TbName.Text = existing.name ?? "";
                TbPrice.Text = (existing.price).ToString();
                if ((existing.type ?? "").ToLower() == "skin") CbType.SelectedIndex = 1;
                else if ((existing.type ?? "").ToLower() == "avatar") CbType.SelectedIndex = 2;
                else CbType.SelectedIndex = 0;
                TbImagePath.Text = existing.asset_path ?? "";
            }
            else
            {
                Title = "Добавить предмет";
            }
        }

        private void BtnBrowse_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Изображения|*.png;*.jpg;*.jpeg;*.gif;*.webp|Все файлы|*.*"
            };
            if (dlg.ShowDialog() == true)
                TbImagePath.Text = dlg.FileName;
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TbName.Text)) { MessageBox.Show(this, "Введите название."); return; }
            if (Price < 0) { MessageBox.Show(this, "Цена должна быть ≥ 0."); return; }
            if (_isNew && string.IsNullOrWhiteSpace(TbImagePath.Text)) { MessageBox.Show(this, "Выберите картинку для нового предмета."); return; }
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
