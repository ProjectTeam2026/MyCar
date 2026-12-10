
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

        if (string.IsNullOrWhiteSpace(phoneInput))
        {
            ShowError("Введите номер телефона."); 
            return;
        }

        if (phoneInput.Length != 12 || !phoneInput.StartsWith("+7"))
        {
            ShowError("Введите номер в формате +7XXXXXXXXXX (12 символов)"); 
            return;
        }

        string digitsAfterPlus7 = phoneInput.Substring(2);
        if (!Regex.IsMatch(digitsAfterPlus7, @"^\d{10}$"))
        {
            ShowError("Номер должен содержать только цифры после +7"); 
            return;
        }

        string phone = phoneInput; 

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
                await DisplayAlert("Готово!", "Регистрация успешно завершена.", "Продолжить");

                if (Application.Current?.Windows.Count > 0)
                    Application.Current.Windows[0].Page = new LoginPage();
            }
            else
            {
                string error = await response.Content.ReadAsStringAsync();
                string serverError = error.ToLowerInvariant();
                int statusCode = (int)response.StatusCode;

                if (statusCode == 409)
                {
                    if (serverError.Contains("phone") || serverError.Contains("телефон"))
                        ShowError("Этот номер телефона уже зарегистрирован.");
                    else if (serverError.Contains("email") || serverError.Contains("почт"))
                        ShowError("Этот email уже используется.");
                    else
                        ShowError("Аккаунт с такими данными уже существует.");
                }
                else if (statusCode == 400)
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
