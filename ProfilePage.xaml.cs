using Microsoft.Maui.Controls.Internals;
using Newtonsoft.Json;
using System.Text;

namespace MyCar;

public partial class ProfilePage : ContentPage
{
    private int _userId;

    public ProfilePage()
    {
        InitializeComponent();
        _userId = Preferences.Default.Get("UserId", 0);
        LoadProfile();
    }

    private async void LoadProfile()
    {
        if (_userId == 0) return;

        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync($"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Auth/profile/{_userId}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var profile = JsonConvert.DeserializeObject<ProfileData>(json);

                if (profile != null)
                {
                    UserNameLabel.Text = profile.Name;
                    UserEmailLabel.Text = profile.Email;
                    UserPhoneLabel.Text = string.IsNullOrEmpty(profile.Phone) ? "Не указан" : profile.Phone;
                }
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Не удалось загрузить профиль: {ex.Message}", "ОК");
        }
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Выход", "Вы уверены, что хотите выйти?", "Да", "Нет");
        if (!confirm) return;

        Preferences.Default.Remove("UserId");

        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new MainPage();
        }
    }

    private void Home_Tapped(object sender, TappedEventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new MainScreenPage();
        }  
    }

    private void Garage_Tapped(object sender, TappedEventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new GaragePage();
        }
    }

    private void Service_Tapped(object sender, TappedEventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new ServicePage();
        }
    }

    private void News_Tapped(object sender, TappedEventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new NewsPage();
        }
    }

    private void Profile_Tapped(object sender, TappedEventArgs e)
    {
        
    }
}

public class ProfileData
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}