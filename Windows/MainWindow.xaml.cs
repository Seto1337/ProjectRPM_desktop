using System;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using monopolyDesktop.Api;

namespace monopolyDesktop
{
    public partial class MainWindow : Window
    {
        private readonly ApiClient _api;
        private string _apiBaseUrl = "http://localhost:5000/api";

        public MainWindow()
        {
            InitializeComponent();
            _api = new ApiClient(_apiBaseUrl);
            TextBoxLogin.Focus();
        }

        private void ShowError(string message)
        {
            TextError.Text = message ?? "";
            TextError.Visibility = string.IsNullOrEmpty(TextError.Text) ? Visibility.Collapsed : Visibility.Visible;
        }

        private async void ButtonLogin_Click(object sender, RoutedEventArgs e)
        {
            var login = TextBoxLogin.Text?.Trim();
            var password = PasswordBoxPassword.Password;

            if (string.IsNullOrEmpty(login))
            {
                ShowError("Введите логин");
                return;
            }
            if (string.IsNullOrEmpty(password))
            {
                ShowError("Введите пароль");
                return;
            }

            ShowError("");
            ButtonLogin.IsEnabled = false;

            try
            {
                var loginResponse = await _api.LoginAsync(login, password);
                _api.SetToken(loginResponse.Token);

                var meResponse = await _api.GetMeAsync();
                if (meResponse?.User == null)
                {
                    ShowError("Не удалось получить данные пользователя.");
                    _api.SetToken(null);
                    return;
                }

                if (!meResponse.User.IsAdmin)
                {
                    _api.SetToken(null);
                    ShowError("Доступ только для администратора.");
                    return;
                }

                var dashboard = new DashboardWindow(_api, meResponse.User);
                dashboard.Show();
                Close();
            }
            catch (ApiException ex)
            {
                _api.SetToken(null);
                ShowError(ex.Message);
            }
            catch (HttpRequestException)
            {
                ShowError("Не удалось подключиться к серверу. Проверьте, что my-api запущен (http://localhost:5000).");
            }
            catch (TaskCanceledException)
            {
                ShowError("Превышено время ожидания ответа сервера.");
            }
            catch (Exception ex)
            {
                ShowError(ex.Message);
            }
            finally
            {
                ButtonLogin.IsEnabled = true;
            }
        }

        private void TextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                PasswordBoxPassword.Focus();
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
                ButtonLogin_Click(null, null);
        }
    }
}
