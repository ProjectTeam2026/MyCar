
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace MyCar;

public partial class LoginPage : ContentPage
{
    private const string LoginUrl =
        "https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Auth/login";

    public LoginPage()
    {
        InitializeComponent();
    }

    private async void LoginButton_Clicked(object sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        string login = LoginEntry.Text?.Trim() ?? "";
        string password = PasswordEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(login))
        {
            ShowLoginError("Введите телефон или email.");
            return;
        }

        string email = "";
        string phone = "";

        // Проверка email
        if (login.Contains("@"))
        {
            email = login.ToLowerInvariant();

            string emailPattern =
                @"^[A-Z0-9._%+\-]+@[A-Z0-9\-]+(?:\.[A-Z0-9\-]+)*\.(ru|com)$";

            if (!Regex.IsMatch(email, emailPattern, RegexOptions.IgnoreCase))
            {
                ShowLoginError("Введите корректный email");
                return;
            }
        }
        else
        {
            // Проверка номера
            phone = Regex.Replace(login, @"\D", "");

            if (phone.Length == 11)
            {
                phone = "7" + phone;
            }
            else if (phone.Length == 11 && phone.StartsWith("8"))
            {
                phone = "7" + phone.Substring(1);
            }

            if (phone.Length != 11 || !phone.StartsWith("7"))
            {
                ShowLoginError("Введите корректный номер телефона.");
                return;
            }

            phone = "+" + phone;
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            ShowLoginError("Введите пароль.");
            return;
        }

        if (password.Length < 6)
        {
            ShowLoginError("Пароль должен содержать минимум 6 символов.");
            return;
        }

        var loginButton = (Button)sender;

        try
        {
            loginButton.IsEnabled = false;
            loginButton.Text = "ВХОД...";

            var request = new
            {
                Email = string.IsNullOrEmpty(email) ? null : email,
                Phone = string.IsNullOrEmpty(phone) ? null : phone,
                Password = password
            };

            using var client = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            string json = JsonConvert.SerializeObject(request);

            using var content = new StringContent(
                json,
                Encoding.UTF8,
                "application/json");

            var response = await client.PostAsync(LoginUrl, content);

            if (response.IsSuccessStatusCode)
            {
                string responseJson =
                    await response.Content.ReadAsStringAsync();

                var result = JObject.Parse(responseJson);

                if (result["userId"] == null ||
                    !int.TryParse(result["userId"]!.ToString(), out int userId))
                {
                    ShowLoginError("Не удалось получить данные аккаунта.");
                    return;
                }

                Preferences.Default.Set("UserId", userId);

                if (Application.Current?.Windows.Count > 0)
                {
                    Application.Current.Windows[0].Page = new MainScreenPage();
                }
            }
            else if ((int)response.StatusCode == 401)
            {
                ShowLoginError("Неверный телефон, email или пароль.");
            }
            else if ((int)response.StatusCode == 404)
            {
                ShowLoginError("Аккаунт не найден. Проверьте введённые данные.");
            }
            else if ((int)response.StatusCode == 400)
            {
                ShowLoginError("Проверьте правильность введённых данных.");
            }
           
        }
        catch (Exception)
        {
            ShowLoginError("Неверный телефон, email или пароль. Попробуйте ещё раз.");
        }
        finally
        {
            loginButton.IsEnabled = true;
            loginButton.Text = "ВОЙТИ";
        }
    }

    private void RegisterButton_Clicked(object sender, EventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new RegisterPage();
        }
    }

    private void ShowLoginError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}

