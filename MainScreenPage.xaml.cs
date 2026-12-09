namespace MyCar;

public partial class MainScreenPage : ContentPage
{
	public MainScreenPage()
	{
		InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadCarsCount();
    }

    private async void LoadCarsCount()
    {
        int userId = Preferences.Default.Get("UserId", 0);
        if (userId == 0)
        {
            CarsCountLabel.Text = "У вас 0 автомобилей";
            return;
        }

        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync($"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Cars/{userId}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var cars = Newtonsoft.Json.JsonConvert.DeserializeObject<List<Car>>(json);

                int count = cars?.Count ?? 0;

                string word = "автомобилей";
                if (count % 10 == 1 && count % 100 != 11) word = "автомобиль";
                else if (count % 10 >= 2 && count % 10 <= 4 && (count % 100 < 10 || count % 100 >= 20)) word = "автомобиля";

                CarsCountLabel.Text = $"У вас {count} {word}";
            }
            else
            {
                CarsCountLabel.Text = "Не удалось загрузить";
            }
        }
        catch
        {
            CarsCountLabel.Text = "Ошибка загрузки";
        }
    }

    private void ServiceAppointment_Tapped(object sender, TappedEventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page =
                new ServicePage("workshop");
        }
    }

    private void FuelCalculation_Tapped(object sender, TappedEventArgs e)
    {

    }

    private void UsefulArticles_Tapped(object sender, TappedEventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new NewsPage();
        }
    }

    private async void Exit_Tapped(object sender, TappedEventArgs e)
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
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new ProfilePage();
        }
    }


}