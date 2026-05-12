using System;
using System.Windows;
using System.Windows.Controls;
using monopolyDesktop.Api;

namespace monopolyDesktop
{
    public partial class BoardCellEditWindow : Window
    {
        private readonly BoardCellDto _dto;
        private readonly bool _isEdit;

        public int Position => int.TryParse(TbPosition?.Text?.Trim(), out var n) ? Math.Max(0, Math.Min(39, n)) : 0;
        public string CellType => (CbType?.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "property";
        public string Name => TbName?.Text?.Trim() ?? "";
        public new int? Price => ParseIntOrNull(TbPrice?.Text);
        public int? TaxAmount => ParseIntOrNull(TbTaxAmount?.Text);
        public int? RentBase => ParseIntOrNull(TbRentBase?.Text);
        public int? Rent1House => ParseIntOrNull(TbRent1House?.Text);
        public int? Rent2House => ParseIntOrNull(TbRent2House?.Text);
        public int? Rent3House => ParseIntOrNull(TbRent3House?.Text);
        public int? Rent4House => ParseIntOrNull(TbRent4House?.Text);
        public int? RentHotel => ParseIntOrNull(TbRentHotel?.Text);
        public int? HousePrice => ParseIntOrNull(TbHousePrice?.Text);
        public string ColorGroup => string.IsNullOrWhiteSpace(TbColorGroup?.Text) ? null : TbColorGroup.Text.Trim();

        public BoardCellDto GetDto()
        {
            return new BoardCellDto
            {
                id = _dto?.id ?? 0,
                position = Position,
                type = CellType,
                name = Name,
                price = Price,
                tax_amount = TaxAmount,
                rent_base = RentBase,
                rent_1_house = Rent1House,
                rent_2_house = Rent2House,
                rent_3_house = Rent3House,
                rent_4_house = Rent4House,
                rent_hotel = RentHotel,
                house_price = HousePrice,
                color_group = ColorGroup
            };
        }

        private static int? ParseIntOrNull(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            return int.TryParse(s.Trim(), out var n) ? n : (int?)null;
        }

        public BoardCellEditWindow(BoardCellDto dto)
        {
            InitializeComponent();
            _dto = dto;
            _isEdit = dto != null && dto.id > 0;
            if (_isEdit)
            {
                TbPosition.Text = dto.position.ToString();
                TbPosition.IsEnabled = false;
                SetCombo(CbType, dto.type);
                TbName.Text = dto.name ?? "";
                TbPrice.Text = dto.price?.ToString() ?? "";
                TbTaxAmount.Text = dto.tax_amount?.ToString() ?? "";
                TbRentBase.Text = dto.rent_base?.ToString() ?? "";
                TbRent1House.Text = dto.rent_1_house?.ToString() ?? "";
                TbRent2House.Text = dto.rent_2_house?.ToString() ?? "";
                TbRent3House.Text = dto.rent_3_house?.ToString() ?? "";
                TbRent4House.Text = dto.rent_4_house?.ToString() ?? "";
                TbRentHotel.Text = dto.rent_hotel?.ToString() ?? "";
                TbHousePrice.Text = dto.house_price?.ToString() ?? "";
                TbColorGroup.Text = dto.color_group ?? "";
            }
        }

        private static void SetCombo(ComboBox cb, string value)
        {
            if (string.IsNullOrEmpty(value)) return;
            for (var i = 0; i < cb.Items.Count; i++)
            {
                if ((cb.Items[i] as ComboBoxItem)?.Content?.ToString() == value)
                {
                    cb.SelectedIndex = i;
                    return;
                }
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TbName.Text))
            {
                MessageBox.Show(this, "Введите название.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(TbPosition?.Text?.Trim(), out var pos) || pos < 0 || pos > 39)
            {
                MessageBox.Show(this, "Позиция должна быть от 0 до 39.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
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
