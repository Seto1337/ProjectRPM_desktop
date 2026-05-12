using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using monopolyDesktop.Api;

namespace monopolyDesktop
{
    public partial class GameCardEditWindow : Window
    {
        private readonly GameCardDto _dto;
        private List<string> _actionTypes = new List<string>();

        public string Description => TbDescription?.Text?.Trim() ?? "";
        public string ActionType
        {
            get
            {
                var sel = CbActionType?.SelectedItem;
                if (sel != null) return sel.ToString();
                var t = CbActionType?.Text?.Trim();
                return !string.IsNullOrEmpty(t) ? t : "receive_money";
            }
        }
        public int? Value
        {
            get
            {
                if (string.IsNullOrWhiteSpace(TbValue?.Text)) return null;
                return int.TryParse(TbValue.Text.Trim(), out var n) ? n : (int?)null;
            }
        }
        public bool IsActive => ChkActive?.IsChecked == true;

        public GameCardEditWindow(GameCardDto dto, List<string> actionTypes)
        {
            InitializeComponent();
            _dto = dto;
            _actionTypes = actionTypes ?? new List<string>();
            foreach (var t in _actionTypes)
                CbActionType.Items.Add(t);
            if (CbActionType.Items.Count > 0) CbActionType.SelectedIndex = 0;
            if (dto != null && dto.id > 0)
            {
                TbDescription.Text = dto.description ?? "";
                TbValue.Text = dto.value?.ToString() ?? "";
                ChkActive.IsChecked = dto.is_active;
                var idx = _actionTypes.IndexOf(dto.action_type ?? "");
                if (idx >= 0) CbActionType.SelectedIndex = idx;
                else CbActionType.Text = dto.action_type ?? "";
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TbDescription.Text))
            {
                MessageBox.Show(this, "Введите описание карточки.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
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
