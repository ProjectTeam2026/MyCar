
using Newtonsoft.Json;
using System.Text;
using System.Text.RegularExpressions;

namespace MyCar;

public partial class RegisterPage : ContentPage
{
    private const string RegisterUrl =
        "https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Auth/register";

    public RegisterPage()
    {
        InitializeComponent();
    }

    private async void RegisterButton_Clicked(object sender, EventArgs e)
    {
        ErrorLabel.IsVisible = false;

        string name = NameEntry.Text?.Trim() ?? "";
        string phoneInput = PhoneEntry.Text?.Trim() ?? "";
        string email = EmailEntry.Text?.Trim().ToLowerInvariant() ?? "";
        string password = PasswordEntry.Text ?? "";
        string confirmPassword = ConfirmPasswordEntry.Text ?? "";

        // Проверка имени
        if (string.IsNullOrWhiteSpace(name))
        {
            ShowError("Введите ваше имя.");
            return;
        }

        if (!Regex.IsMatch(name, @"^[\p{L}\p{M}]+(?:[ '\-][\p{L}\p{M}]+)*$"))
        {
            ShowError("Имя может содержать только буквы");
            return;
        }

        // Проверка телефона
        if (string.IsNullOrWhiteSpace(phoneInput))
        {
            ShowError("Введите номер телефона.");
            return;
        }

        string phone = Regex.Replace(phoneInput, @"\D", "");

        if (phone.Length != 11)
        {
            ShowError("Номер телефона должен содержать ровно 11 цифр.");
            return;
        }

        if (!phone.StartsWith("7") && !phone.StartsWith("8"))
        {
            ShowError("Номер телефона должен начинаться с 7 или 8.");
            return;
        }

        if (phone.StartsWith("8"))
            phone = "7" + phone.Substring(1);

        phone = "+" + phone;

        phone = "+" + phone;

        // Проверка email
        if (string.IsNullOrWhiteSpace(email))
        {
            ShowError("Введите email.");
            return;
        }

        string emailPattern =
            @"^[A-Z0-9._%+\-]+@[A-Z0-9\-]+(?:\.[A-Z0-9\-]+)*\.(ru|com)$";

        if (!Regex.IsMatch(email, emailPattern, RegexOptions.IgnoreCase))
        {
            ShowError("Введите корректный email");
            return;
        }

        // Проверка пароля
        if (string.IsNullOrWhiteSpace(password))
        {
            ShowError("Введите пароль.");
            return;
        }

        if (password.Length < 6)
        {
            ShowError("Пароль должен содержать минимум 6 символов.");
            return;
        }

        if (password != confirmPassword)
        {
            ShowError("Пароли не совпадают.");
            return;
        }

        var registerButton = (Button)sender;

        try
        {
            registerButton.IsEnabled = false;
            registerButton.Text = "ОТПРАВКА...";

            var request = new RegisterRequest
            {
                Name = name,
                Email = email,
                Password = password,
                Phone = phone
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

            var response = await client.PostAsync(RegisterUrl, content);

            if (response.IsSuccessStatusCode)
            {
                await DisplayAlert(
                    "Готово!",
                    "Регистрация успешно завершена.",
                    "Продолжить");

                if (Application.Current?.Windows.Count > 0)
                    Application.Current.Windows[0].Page = new LoginPage();
            }
            else
            {
                string error = await response.Content.ReadAsStringAsync();
                string serverError = error.ToLowerInvariant();

                if (serverError.Contains("phone") ||
                    serverError.Contains("телефон"))
                {
                    ShowError("Этот номер телефона уже зарегистрирован.");
                }
                else if (serverError.Contains("email") ||
                         serverError.Contains("почт"))
                {
                    ShowError("Этот email уже используется.");
                }
                else if ((int)response.StatusCode == 409)
                {
                    ShowError("Аккаунт с такими данными уже существует.");
                }
                else if ((int)response.StatusCode == 400)
                {
                    ShowError("Проверьте правильность введённых данных.");
                }
                else
                {
                    ShowError("Не удалось зарегистрироваться. Попробуйте позже.");
                }
            }
        }
        catch (Exception)
        {
            ShowError("Не удалось подключиться к серверу. Проверьте интернет.");
        }
        finally
        {
            registerButton.IsEnabled = true;
            registerButton.Text = "ЗАРЕГИСТРИРОВАТЬСЯ";
        }
    }

    private void LoginButton_Clicked(object sender, EventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
            Application.Current.Windows[0].Page = new LoginPage();
    }

    private void ShowError(string message)
    {
        ErrorLabel.Text = message;
        ErrorLabel.IsVisible = true;
    }
}
