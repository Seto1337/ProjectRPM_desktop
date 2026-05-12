using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using monopolyDesktop.Api;

namespace monopolyDesktop
{
    public partial class DashboardWindow : Window
    {
        private readonly ApiClient _api;
        private readonly UserInfo _user;
        private List<AdminUserDto> _users;
        private List<ShopItemDto> _shopItems;
        private List<BoardCellDto> _boardCells;
        private List<GameCardDto> _chanceCards;
        private List<GameCardDto> _chestCards;
        private List<string> _cardActionTypes;
        private Point _boardDragStart;
        private bool _boardDragStarted;
        private int _boardDragSourceIndex;

        public DashboardWindow(ApiClient api, UserInfo user)
        {
            InitializeComponent();
            _api = api;
            _user = user;
            _users = new List<AdminUserDto>();
            _shopItems = new List<ShopItemDto>();
            _boardCells = new List<BoardCellDto>();
            _chanceCards = new List<GameCardDto>();
            _chestCards = new List<GameCardDto>();
            _cardActionTypes = new List<string>();
            TextAdminName.Text = user != null ? $"Админ: {user.Username}" : "";
            Loaded += async (s, e) =>
            {
                await LoadUsersAsync();
                await LoadShopAsync();
                await LoadBoardAsync();
                await LoadChanceAsync();
                await LoadChestAsync();
                try { _cardActionTypes = await _api.GetCardActionTypesAsync() ?? new List<string>(); } catch { _cardActionTypes = new List<string> { "receive_money", "pay_money", "move_to_start", "go_to_jail" }; }
            };
        }

        private async System.Threading.Tasks.Task LoadUsersAsync()
        {
            try
            {
                _users = await _api.GetAdminUsersAsync() ?? new List<AdminUserDto>();
                UsersGrid.ItemsSource = null;
                UsersGrid.ItemsSource = _users;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка загрузки пользователей", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async System.Threading.Tasks.Task LoadShopAsync()
        {
            try
            {
                _shopItems = await _api.GetAdminShopItemsAsync() ?? new List<ShopItemDto>();
                ShopGrid.ItemsSource = null;
                ShopGrid.ItemsSource = _shopItems;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка загрузки магазина", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ButtonLogout_Click(object sender, RoutedEventArgs e)
        {
            _api?.SetToken(null);
            var main = new MainWindow();
            main.Show();
            Close();
        }

        private async void BtnRefreshUsers_Click(object sender, RoutedEventArgs e) => await LoadUsersAsync();
        private async void BtnRefreshShop_Click(object sender, RoutedEventArgs e) => await LoadShopAsync();

        private async void BtnAddUser_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new UserEditWindow(null) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            try
            {
                await _api.CreateUserAsync(dlg.Username, dlg.Email, dlg.Password, dlg.Role);
                MessageBox.Show(this, "Пользователь добавлен.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadUsersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnEditUser_Click(object sender, RoutedEventArgs e)
        {
            var u = UsersGrid.SelectedItem as AdminUserDto;
            if (u == null) { MessageBox.Show(this, "Выберите пользователя.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            var dlg = new UserEditWindow(u) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            try
            {
                await _api.UpdateUserAsync(u.id, dlg.Username, dlg.Email, dlg.Role);
                MessageBox.Show(this, "Данные сохранены.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadUsersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnDeleteUser_Click(object sender, RoutedEventArgs e)
        {
            var u = UsersGrid.SelectedItem as AdminUserDto;
            if (u == null) { MessageBox.Show(this, "Выберите пользователя.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            if (u.id == _user?.Id) { MessageBox.Show(this, "Нельзя удалить самого себя.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (MessageBox.Show(this, $"Удалить пользователя {u.username}?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                await _api.DeleteUserAsync(u.id);
                MessageBox.Show(this, "Пользователь удалён.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadUsersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnUserBalance_Click(object sender, RoutedEventArgs e)
        {
            var u = UsersGrid.SelectedItem as AdminUserDto;
            if (u == null) { MessageBox.Show(this, "Выберите пользователя.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            var dlg = new UserBalanceWindow(u.username, u.shop_balance ?? 500) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            try
            {
                await _api.SetUserBalanceAsync(u.id, dlg.ShopBalance);
                MessageBox.Show(this, "Баланс обновлён.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadUsersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnAddItem_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new ShopItemEditWindow(null) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            try
            {
                await _api.CreateShopItemAsync(dlg.ItemName, dlg.ItemType, dlg.Price, dlg.ImagePath);
                MessageBox.Show(this, "Предмет добавлен.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadShopAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnEditItem_Click(object sender, RoutedEventArgs e)
        {
            var item = ShopGrid.SelectedItem as ShopItemDto;
            if (item == null) { MessageBox.Show(this, "Выберите предмет.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            var dlg = new ShopItemEditWindow(item) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            try
            {
                await _api.UpdateShopItemAsync(item.id, dlg.ItemName, dlg.ItemType, dlg.Price, dlg.ImagePath);
                MessageBox.Show(this, "Предмет обновлён.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadShopAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnDeleteItem_Click(object sender, RoutedEventArgs e)
        {
            var item = ShopGrid.SelectedItem as ShopItemDto;
            if (item == null) { MessageBox.Show(this, "Выберите предмет.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            if (MessageBox.Show(this, $"Удалить предмет «{item.name}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                await _api.DeleteShopItemAsync(item.id);
                MessageBox.Show(this, "Предмет удалён.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadShopAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // ---------- Игровое поле: клетки ----------
        private async System.Threading.Tasks.Task LoadBoardAsync()
        {
            try
            {
                _boardCells = await _api.GetAdminBoardCellsAsync() ?? new List<BoardCellDto>();
                _boardCells = _boardCells.OrderBy(c => c.position).ToList();
                BoardCellsList.ItemsSource = null;
                BoardCellsList.ItemsSource = _boardCells;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка загрузки клеток", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnRefreshBoard_Click(object sender, RoutedEventArgs e) { await LoadBoardAsync(); }
        private async void BtnAddCell_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new BoardCellEditWindow(null) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            try
            {
                var dto = dlg.GetDto();
                await _api.CreateBoardCellAsync(dto);
                MessageBox.Show(this, "Клетка добавлена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadBoardAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnEditCell_Click(object sender, RoutedEventArgs e)
        {
            var cell = BoardCellsList.SelectedItem as BoardCellDto;
            if (cell == null) { MessageBox.Show(this, "Выберите клетку.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            var dlg = new BoardCellEditWindow(cell) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            try
            {
                var dto = dlg.GetDto();
                dto.id = cell.id;
                await _api.UpdateBoardCellAsync(cell.id, dto);
                MessageBox.Show(this, "Клетка обновлена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadBoardAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnDeleteCell_Click(object sender, RoutedEventArgs e)
        {
            var cell = BoardCellsList.SelectedItem as BoardCellDto;
            if (cell == null) { MessageBox.Show(this, "Выберите клетку.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            if (MessageBox.Show(this, $"Удалить клетку «{cell.name}»?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                await _api.DeleteBoardCellAsync(cell.id);
                MessageBox.Show(this, "Клетка удалена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadBoardAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnSaveBoardOrder_Click(object sender, RoutedEventArgs e)
        {
            if (_boardCells == null || _boardCells.Count == 0) return;
            try
            {
                var order = _boardCells.Select(c => c.id).ToList();
                await _api.ReorderBoardCellsAsync(order);
                MessageBox.Show(this, "Порядок сохранён.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadBoardAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка сохранения порядка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BoardCellsList_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _boardDragStart = e.GetPosition(null);
            _boardDragStarted = false;
            var item = FindListItemAt(BoardCellsList, e.GetPosition(BoardCellsList));
            if (item != null)
                _boardDragSourceIndex = BoardCellsList.ItemContainerGenerator.IndexFromContainer(item);
            else
                _boardDragSourceIndex = -1;
        }

        private void BoardCellsList_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed || _boardDragSourceIndex < 0) return;
            if (!_boardDragStarted)
            {
                var pos = e.GetPosition(null);
                if (Math.Abs(pos.X - _boardDragStart.X) < 4 && Math.Abs(pos.Y - _boardDragStart.Y) < 4) return;
                _boardDragStarted = true;
                DragDrop.DoDragDrop(BoardCellsList, _boardDragSourceIndex, DragDropEffects.Move);
            }
        }

        private void BoardCellsList_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _boardDragStarted = false;
        }

        private void BoardCellsList_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        private void BoardCellsList_Drop(object sender, DragEventArgs e)
        {
            var sourceIndex = e.Data.GetData(typeof(int)) as int?;
            if (sourceIndex == null || sourceIndex.Value < 0 || sourceIndex.Value >= _boardCells.Count) return;
            var targetItem = FindListItemAt(BoardCellsList, e.GetPosition(BoardCellsList));
            if (targetItem == null) return;
            var targetIndex = BoardCellsList.ItemContainerGenerator.IndexFromContainer(targetItem);
            if (targetIndex < 0 || targetIndex == sourceIndex.Value) return;
            var cell = _boardCells[sourceIndex.Value];
            _boardCells.RemoveAt(sourceIndex.Value);
            _boardCells.Insert(targetIndex, cell);
            BoardCellsList.ItemsSource = null;
            BoardCellsList.ItemsSource = _boardCells;
            e.Handled = true;
        }

        private static ListBoxItem FindListItemAt(ListBox listBox, Point point)
        {
            var element = listBox.InputHitTest(point) as DependencyObject;
            while (element != null)
            {
                if (element is ListBoxItem) return (ListBoxItem)element;
                element = VisualTreeHelper.GetParent(element);
            }
            return null;
        }

        // ---------- Карточки шанса ----------
        private async System.Threading.Tasks.Task LoadChanceAsync()
        {
            try
            {
                _chanceCards = await _api.GetAdminChanceCardsAsync() ?? new List<GameCardDto>();
                ChanceGrid.ItemsSource = null;
                ChanceGrid.ItemsSource = _chanceCards;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка загрузки карточек шанса", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnRefreshChance_Click(object sender, RoutedEventArgs e) { await LoadChanceAsync(); }

        private async void BtnAddChance_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new GameCardEditWindow(null, _cardActionTypes) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            try
            {
                await _api.CreateChanceCardAsync(dlg.Description, dlg.ActionType, dlg.Value, dlg.IsActive);
                MessageBox.Show(this, "Карточка добавлена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadChanceAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnEditChance_Click(object sender, RoutedEventArgs e)
        {
            var card = ChanceGrid.SelectedItem as GameCardDto;
            if (card == null) { MessageBox.Show(this, "Выберите карточку.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            var dlg = new GameCardEditWindow(card, _cardActionTypes) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            try
            {
                await _api.UpdateChanceCardAsync(card.id, dlg.Description, dlg.ActionType, dlg.Value, dlg.IsActive);
                MessageBox.Show(this, "Карточка обновлена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadChanceAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnDeleteChance_Click(object sender, RoutedEventArgs e)
        {
            var card = ChanceGrid.SelectedItem as GameCardDto;
            if (card == null) { MessageBox.Show(this, "Выберите карточку.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            if (MessageBox.Show(this, "Удалить эту карточку шанса?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                await _api.DeleteChanceCardAsync(card.id);
                MessageBox.Show(this, "Карточка удалена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadChanceAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // ---------- Карточки казны ----------
        private async System.Threading.Tasks.Task LoadChestAsync()
        {
            try
            {
                _chestCards = await _api.GetAdminChestCardsAsync() ?? new List<GameCardDto>();
                ChestGrid.ItemsSource = null;
                ChestGrid.ItemsSource = _chestCards;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка загрузки карточек казны", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnRefreshChest_Click(object sender, RoutedEventArgs e) { await LoadChestAsync(); }

        private async void BtnAddChest_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new GameCardEditWindow(null, _cardActionTypes) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            try
            {
                await _api.CreateChestCardAsync(dlg.Description, dlg.ActionType, dlg.Value, dlg.IsActive);
                MessageBox.Show(this, "Карточка добавлена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadChestAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnEditChest_Click(object sender, RoutedEventArgs e)
        {
            var card = ChestGrid.SelectedItem as GameCardDto;
            if (card == null) { MessageBox.Show(this, "Выберите карточку.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            var dlg = new GameCardEditWindow(card, _cardActionTypes) { Owner = this };
            if (dlg.ShowDialog() != true) return;
            try
            {
                await _api.UpdateChestCardAsync(card.id, dlg.Description, dlg.ActionType, dlg.Value, dlg.IsActive);
                MessageBox.Show(this, "Карточка обновлена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadChestAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void BtnDeleteChest_Click(object sender, RoutedEventArgs e)
        {
            var card = ChestGrid.SelectedItem as GameCardDto;
            if (card == null) { MessageBox.Show(this, "Выберите карточку.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            if (MessageBox.Show(this, "Удалить эту карточку казны?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            try
            {
                await _api.DeleteChestCardAsync(card.id);
                MessageBox.Show(this, "Карточка удалена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                await LoadChestAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}
