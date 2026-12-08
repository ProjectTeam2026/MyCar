using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.Text.Json;

namespace MyCar;

public partial class GaragePage : ContentPage
{
    public ObservableCollection<Car> Cars { get; set; } = new();

    public GaragePage()
    {
        InitializeComponent();
        CarsCollectionView.ItemsSource = Cars;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadCarsFromApi();
    }

    private async void LoadCarsFromApi()
    {
        int userId = Preferences.Default.Get("UserId", 0);
        if (userId == 0)
        {
            await DisplayAlert("Ошибка", "Пользователь не авторизован.", "ОК");
            return;
        }

        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync($"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Cars/{userId}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var carsList = JsonConvert.DeserializeObject<List<Car>>(json);

                Cars.Clear();
                if (carsList != null)
                {
                    foreach (var car in carsList)
                    {
                        Cars.Add(car);
                    }
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                await DisplayAlert("Ошибка", $"Не удалось загрузить машины: {error}", "ОК");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Ошибка подключения: {ex.Message}", "ОК");
        }
    }

    private void OnAddCarClicked(object sender, EventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new AddCarPage();
        }
    }

    private void Home_Tapped(object sender, TappedEventArgs e)
    {
        if (Application.Current?.Windows.Count > 0) Application.Current.Windows[0].Page = new MainScreenPage();
    }

    private void Garage_Tapped(object sender, TappedEventArgs e)
    {
        
    }

    private void Service_Tapped(object sender, TappedEventArgs e)
    {
        if (Application.Current?.Windows.Count > 0) Application.Current.Windows[0].Page = new ServicePage();
    }

    private void News_Tapped(object sender, TappedEventArgs e)
    {
        if (Application.Current?.Windows.Count > 0) Application.Current.Windows[0].Page = new NewsPage();
    }

    private void Profile_Tapped(object sender, TappedEventArgs e)
    {
        if (Application.Current?.Windows.Count > 0) Application.Current.Windows[0].Page = new ProfilePage();
    }

    private void OnCar_Tapped(object sender, TappedEventArgs e)
    {
        if (sender is Border border && border.BindingContext is Car selectedCar)
        {
            if (Application.Current?.Windows.Count > 0)
            {
                Application.Current.Windows[0].Page = new CarPage(selectedCar.Id);
            }
        }
    }
}

public class Car
{
    public int Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string FuelType { get; set; } = string.Empty;
    public string Year { get; set; } = string.Empty;
    public string Vin { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string PhotoPath { get; set; } = string.Empty;

    public string Mark => $"{Brand} {Model}";

    public string PhotoUrl => string.IsNullOrEmpty(PhotoPath)
        ? "placeholder.png" 
        : $"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/uploads/{PhotoPath}";
}