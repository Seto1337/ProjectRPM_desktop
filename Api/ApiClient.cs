using System;
using System.Collections.Generic;
using System.Collections;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace monopolyDesktop.Api
{
    /// <summary>
    /// Клиент для подключения к API Monopoly (my-api).
    /// </summary>
    public class ApiClient
    {
        private readonly string _baseUrl;
        private readonly HttpClient _httpClient;
        private readonly JavaScriptSerializer _json;
        private string _token;

        public ApiClient(string baseUrl = "http://localhost:5000/api")
        {
            _baseUrl = baseUrl.TrimEnd('/');
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(_baseUrl + "/"),
                Timeout = TimeSpan.FromSeconds(15)
            };
            _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Content-Type", "application/json");
            _json = new JavaScriptSerializer();
        }

        public bool IsAuthenticated => !string.IsNullOrEmpty(_token);

        public void SetToken(string token)
        {
            _token = token;
            _httpClient.DefaultRequestHeaders.Remove("Authorization");
            if (!string.IsNullOrEmpty(_token))
                _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer " + _token);
        }

        /// <summary>
        /// Вход: логин (email или username) и пароль.
        /// </summary>
        public async Task<LoginResponse> LoginAsync(string login, string password)
        {
            var body = new Dictionary<string, string>
            {
                { "login", login ?? "" },
                { "password", password ?? "" }
            };
            var content = new StringContent(_json.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("login", content);
            var jsonStr = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                var err = _json.Deserialize<Dictionary<string, object>>(jsonStr);
                throw new ApiException(
                    err != null && err.ContainsKey("error") ? err["error"].ToString() : response.ReasonPhrase,
                    (int)response.StatusCode);
            }

            var data = _json.Deserialize<Dictionary<string, object>>(jsonStr);
            var token = data["token"]?.ToString();
            var userObj = data["user"] as Dictionary<string, object>;
            return new LoginResponse
            {
                Token = token,
                User = userObj != null ? new UserInfo
                {
                    Id = userObj["id"]?.ToString(),
                    Username = userObj["username"]?.ToString(),
                    Email = userObj["email"]?.ToString()
                } : null
            };
        }

        /// <summary>
        /// Текущий пользователь (требует токен). Возвращает user с role_name.
        /// </summary>
        public async Task<MeResponse> GetMeAsync()
        {
            if (string.IsNullOrEmpty(_token))
                throw new ApiException("Требуется авторизация", 401);

            var response = await _httpClient.GetAsync("me");
            var jsonStr = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);

            var data = _json.Deserialize<Dictionary<string, object>>(jsonStr);
            var userObj = data["user"] as Dictionary<string, object>;
            var user = userObj != null ? new UserInfo
            {
                Id = userObj["id"]?.ToString(),
                Username = userObj["username"]?.ToString(),
                Email = userObj["email"]?.ToString(),
                RoleId = userObj["role_id"] != null ? Convert.ToInt32(userObj["role_id"]) : 0,
                RoleName = userObj["role_name"]?.ToString()
            } : null;

            return new MeResponse { User = user };
        }

        private static string ParseError(string jsonStr)
        {
            try
            {
                var js = new JavaScriptSerializer();
                var d = js.Deserialize<Dictionary<string, object>>(jsonStr);
                return d != null && d.ContainsKey("error") ? d["error"].ToString() : null;
            }
            catch { return null; }
        }

        private void EnsureToken()
        {
            if (string.IsNullOrEmpty(_token))
                throw new ApiException("Требуется авторизация", 401);
        }

        /// <summary>Список пользователей (админ).</summary>
        public async Task<List<AdminUserDto>> GetAdminUsersAsync()
        {
            EnsureToken();
            var response = await _httpClient.GetAsync("admin/users");
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            var list = _json.Deserialize<List<AdminUserDto>>(jsonStr);
            return list ?? new List<AdminUserDto>();
        }

        /// <summary>Добавить пользователя (админ).</summary>
        public async Task<AdminUserDto> CreateUserAsync(string username, string email, string password, string role = "USER")
        {
            EnsureToken();
            var body = new Dictionary<string, string> { { "username", username }, { "email", email }, { "password", password }, { "role", role ?? "USER" } };
            var content = new StringContent(_json.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("admin/users", content);
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            return _json.Deserialize<AdminUserDto>(jsonStr);
        }

        /// <summary>Изменить пользователя (админ).</summary>
        public async Task<AdminUserDto> UpdateUserAsync(string id, string username, string email, string role)
        {
            EnsureToken();
            var body = new Dictionary<string, object> { { "username", username }, { "email", email }, { "role", role ?? "USER" } };
            var content = new StringContent(_json.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync("admin/users/" + id, content);
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            return _json.Deserialize<AdminUserDto>(jsonStr);
        }

        /// <summary>Удалить пользователя (админ).</summary>
        public async Task DeleteUserAsync(string id)
        {
            EnsureToken();
            var response = await _httpClient.DeleteAsync("admin/users/" + id);
            if (!response.IsSuccessStatusCode)
            {
                var jsonStr = await response.Content.ReadAsStringAsync();
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            }
        }

        /// <summary>Изменить баланс магазина пользователя (админ).</summary>
        public async Task<int> SetUserBalanceAsync(string userId, int shopBalance)
        {
            EnsureToken();
            var body = new Dictionary<string, int> { { "shop_balance", shopBalance } };
            var content = new StringContent(_json.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync("admin/users/" + userId + "/balance", content);
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            var d = _json.Deserialize<Dictionary<string, object>>(jsonStr);
            return d != null && d.ContainsKey("shop_balance") ? Convert.ToInt32(d["shop_balance"]) : 0;
        }

        /// <summary>Список товаров магазина (админ).</summary>
        public async Task<List<ShopItemDto>> GetAdminShopItemsAsync()
        {
            EnsureToken();
            var response = await _httpClient.GetAsync("admin/shop-items");
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            var list = _json.Deserialize<List<ShopItemDto>>(jsonStr);
            return list ?? new List<ShopItemDto>();
        }

        /// <summary>Добавить товар (админ). type: theme, skin, avatar. imagePath — путь к файлу или null.</summary>
        public async Task<ShopItemDto> CreateShopItemAsync(string name, string type, int price, string imagePath)
        {
            EnsureToken();
            using (var form = new MultipartFormDataContent())
            {
                form.Add(new StringContent(name ?? ""), "name");
                form.Add(new StringContent((type ?? "theme").ToLower()), "type");
                form.Add(new StringContent(price.ToString()), "price");
                if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
                {
                    var bytes = File.ReadAllBytes(imagePath);
                    var fileName = Path.GetFileName(imagePath);
                    var fileContent = new ByteArrayContent(bytes);
                    fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    form.Add(fileContent, "image", fileName);
                }
                var response = await _httpClient.PostAsync("admin/shop-items", form);
                var jsonStr = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                    throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
                return _json.Deserialize<ShopItemDto>(jsonStr);
            }
        }

        /// <summary>Изменить товар (админ). imagePath — опционально новый файл.</summary>
        public async Task<ShopItemDto> UpdateShopItemAsync(int id, string name, string type, int price, string imagePath)
        {
            EnsureToken();
            using (var form = new MultipartFormDataContent())
            {
                form.Add(new StringContent(name ?? ""), "name");
                form.Add(new StringContent((type ?? "theme").ToLower()), "type");
                form.Add(new StringContent(price.ToString()), "price");
                if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
                {
                    var bytes = File.ReadAllBytes(imagePath);
                    var fileName = Path.GetFileName(imagePath);
                    var fileContent = new ByteArrayContent(bytes);
                    fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    form.Add(fileContent, "image", fileName);
                }
                var response = await _httpClient.PutAsync("admin/shop-items/" + id, form);
                var jsonStr = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                    throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
                return _json.Deserialize<ShopItemDto>(jsonStr);
            }
        }

        /// <summary>Удалить товар (админ).</summary>
        public async Task DeleteShopItemAsync(int id)
        {
            EnsureToken();
            var response = await _httpClient.DeleteAsync("admin/shop-items/" + id);
            if (!response.IsSuccessStatusCode)
            {
                var jsonStr = await response.Content.ReadAsStringAsync();
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            }
        }

        // ---------- Игровое поле: клетки ----------
        public async Task<List<BoardCellDto>> GetAdminBoardCellsAsync()
        {
            EnsureToken();
            var response = await _httpClient.GetAsync("admin/board-cells");
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            var list = _json.Deserialize<List<BoardCellDto>>(jsonStr);
            return list ?? new List<BoardCellDto>();
        }

        public async Task<BoardCellDto> CreateBoardCellAsync(BoardCellDto dto)
        {
            EnsureToken();
            var body = new Dictionary<string, object>
            {
                { "position", dto.position }, { "type", dto.type ?? "property" }, { "name", dto.name ?? "" },
                { "price", dto.price }, { "rent_base", dto.rent_base }, { "rent_1_house", dto.rent_1_house },
                { "rent_2_house", dto.rent_2_house }, { "rent_3_house", dto.rent_3_house }, { "rent_4_house", dto.rent_4_house },
                { "rent_hotel", dto.rent_hotel }, { "house_price", dto.house_price }, { "color_group", dto.color_group }, { "tax_amount", dto.tax_amount }
            };
            var content = new StringContent(_json.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("admin/board-cells", content);
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            return _json.Deserialize<BoardCellDto>(jsonStr);
        }

        public async Task<BoardCellDto> UpdateBoardCellAsync(int id, BoardCellDto dto)
        {
            EnsureToken();
            var body = new Dictionary<string, object>
            {
                { "position", dto.position }, { "type", dto.type ?? "property" }, { "name", dto.name ?? "" },
                { "price", dto.price }, { "rent_base", dto.rent_base }, { "rent_1_house", dto.rent_1_house },
                { "rent_2_house", dto.rent_2_house }, { "rent_3_house", dto.rent_3_house }, { "rent_4_house", dto.rent_4_house },
                { "rent_hotel", dto.rent_hotel }, { "house_price", dto.house_price }, { "color_group", dto.color_group }, { "tax_amount", dto.tax_amount }
            };
            var content = new StringContent(_json.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync("admin/board-cells/" + id, content);
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            return _json.Deserialize<BoardCellDto>(jsonStr);
        }

        public async Task DeleteBoardCellAsync(int id)
        {
            EnsureToken();
            var response = await _httpClient.DeleteAsync("admin/board-cells/" + id);
            if (!response.IsSuccessStatusCode)
            {
                var jsonStr = await response.Content.ReadAsStringAsync();
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            }
        }

        public async Task<List<BoardCellDto>> ReorderBoardCellsAsync(List<int> cellIdsInOrder)
        {
            EnsureToken();
            var body = new Dictionary<string, object> { { "order", cellIdsInOrder } };
            var content = new StringContent(_json.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync("admin/board-cells/reorder", content);
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            var list = _json.Deserialize<List<BoardCellDto>>(jsonStr);
            return list ?? new List<BoardCellDto>();
        }

        // ---------- Карточки шанса ----------
        public async Task<List<GameCardDto>> GetAdminChanceCardsAsync()
        {
            EnsureToken();
            var response = await _httpClient.GetAsync("admin/chance-cards");
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            var list = _json.Deserialize<List<GameCardDto>>(jsonStr);
            return list ?? new List<GameCardDto>();
        }

        public async Task<GameCardDto> CreateChanceCardAsync(string description, string actionType, int? value, bool isActive = true)
        {
            EnsureToken();
            var body = new Dictionary<string, object> { { "description", description ?? "" }, { "action_type", actionType ?? "receive_money" }, { "value", value }, { "is_active", isActive } };
            var content = new StringContent(_json.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("admin/chance-cards", content);
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            return _json.Deserialize<GameCardDto>(jsonStr);
        }

        public async Task<GameCardDto> UpdateChanceCardAsync(int id, string description, string actionType, int? value, bool isActive)
        {
            EnsureToken();
            var body = new Dictionary<string, object> { { "description", description ?? "" }, { "action_type", actionType ?? "receive_money" }, { "value", value }, { "is_active", isActive } };
            var content = new StringContent(_json.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync("admin/chance-cards/" + id, content);
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            return _json.Deserialize<GameCardDto>(jsonStr);
        }

        public async Task DeleteChanceCardAsync(int id)
        {
            EnsureToken();
            var response = await _httpClient.DeleteAsync("admin/chance-cards/" + id);
            if (!response.IsSuccessStatusCode)
            {
                var jsonStr = await response.Content.ReadAsStringAsync();
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            }
        }

        // ---------- Карточки казны ----------
        public async Task<List<GameCardDto>> GetAdminChestCardsAsync()
        {
            EnsureToken();
            var response = await _httpClient.GetAsync("admin/chest-cards");
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            var list = _json.Deserialize<List<GameCardDto>>(jsonStr);
            return list ?? new List<GameCardDto>();
        }

        public async Task<GameCardDto> CreateChestCardAsync(string description, string actionType, int? value, bool isActive = true)
        {
            EnsureToken();
            var body = new Dictionary<string, object> { { "description", description ?? "" }, { "action_type", actionType ?? "receive_money" }, { "value", value }, { "is_active", isActive } };
            var content = new StringContent(_json.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("admin/chest-cards", content);
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            return _json.Deserialize<GameCardDto>(jsonStr);
        }

        public async Task<GameCardDto> UpdateChestCardAsync(int id, string description, string actionType, int? value, bool isActive)
        {
            EnsureToken();
            var body = new Dictionary<string, object> { { "description", description ?? "" }, { "action_type", actionType ?? "receive_money" }, { "value", value }, { "is_active", isActive } };
            var content = new StringContent(_json.Serialize(body), Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync("admin/chest-cards/" + id, content);
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            return _json.Deserialize<GameCardDto>(jsonStr);
        }

        public async Task DeleteChestCardAsync(int id)
        {
            EnsureToken();
            var response = await _httpClient.DeleteAsync("admin/chest-cards/" + id);
            if (!response.IsSuccessStatusCode)
            {
                var jsonStr = await response.Content.ReadAsStringAsync();
                throw new ApiException(ParseError(jsonStr) ?? response.ReasonPhrase, (int)response.StatusCode);
            }
        }

        public async Task<List<string>> GetCardActionTypesAsync()
        {
            var response = await _httpClient.GetAsync("admin/card-action-types");
            var jsonStr = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode) return new List<string> { "receive_money", "pay_money", "move_to_start", "go_to_jail" };
            var d = _json.Deserialize<Dictionary<string, object>>(jsonStr);
            var raw = d != null && d.ContainsKey("chance") ? d["chance"] : null;
            if (raw == null) return new List<string> { "receive_money", "pay_money", "move_to_start", "go_to_jail" };
            var list = new List<string>();
            foreach (var x in (raw as IEnumerable) ?? new object[0])
                if (x != null) list.Add(x.ToString());
            return list.Any() ? list : new List<string> { "receive_money", "pay_money", "move_to_start", "go_to_jail" };
        }

        public string ApiOrigin => _baseUrl.Replace("/api", "");
    }

    public class BoardCellDto
    {
        public int id { get; set; }
        public int position { get; set; }
        public string type { get; set; }
        public string name { get; set; }
        public int? price { get; set; }
        public int? rent_base { get; set; }
        public int? rent_1_house { get; set; }
        public int? rent_2_house { get; set; }
        public int? rent_3_house { get; set; }
        public int? rent_4_house { get; set; }
        public int? rent_hotel { get; set; }
        public int? house_price { get; set; }
        public string color_group { get; set; }
        public int? tax_amount { get; set; }
    }

    public class GameCardDto
    {
        public int id { get; set; }
        public string description { get; set; }
        public string action_type { get; set; }
        public int? value { get; set; }
        public bool is_active { get; set; }
    }

    public class AdminUserDto
    {
        public string id { get; set; }
        public string username { get; set; }
        public string email { get; set; }
        public int? role_id { get; set; }
        public string role_name { get; set; }
        public bool? is_blocked { get; set; }
        public string created_at { get; set; }
        public int? shop_balance { get; set; }
        public int? games_played { get; set; }
        public int? games_won { get; set; }
    }

    public class ShopItemDto
    {
        public int id { get; set; }
        public string name { get; set; }
        public string type { get; set; }
        public int price { get; set; }
        public string asset_path { get; set; }
        public bool? is_active { get; set; }
    }

    public class ApiException : Exception
    {
        public int StatusCode { get; }

        public ApiException(string message, int statusCode) : base(message)
        {
            StatusCode = statusCode;
        }
    }

    public class LoginResponse
    {
        public string Token { get; set; }
        public UserInfo User { get; set; }
    }

    public class MeResponse
    {
        public UserInfo User { get; set; }
    }

    public class UserInfo
    {
        public string Id { get; set; }
        public string Username { get; set; }
        public string Email { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }

        public bool IsAdmin => string.Equals(RoleName, "ADMIN", StringComparison.OrdinalIgnoreCase);
    }
}
