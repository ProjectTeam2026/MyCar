using Newtonsoft.Json;

namespace MyCar;

public partial class CarPage : ContentPage
{
    private int _carId;

    public CarPage(int carId)
    {
        InitializeComponent();
        _carId = carId;
        LoadCarDetails();
    }

    private async void LoadCarDetails()
    {
        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync($"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Cars/details/{_carId}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var car = JsonConvert.DeserializeObject<CarDetails>(json);

                if (car != null)
                {
                    NumberLabel.Text = car.Number;
                    MarkLabel.Text = $"{car.Brand} {car.Model}";
                    YearLabel.Text = $"Год выпуска: {car.Year}";
                    FuelLabel.Text = $"Топливо: {car.FuelType}";
                    ColorLabel.Text = $"Цвет: {car.Color}";
                    VinLabel.Text = $"VIN: {car.Vin}";

                    if (!string.IsNullOrEmpty(car.PhotoPath))
                    {
                        CarPhoto.Source = ImageSource.FromUri(new Uri($"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/uploads/{car.PhotoPath}"));
                    }
                    else
                    {
                        CarPhoto.Source = "placeholder.png";
                    }
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                await DisplayAlert("Ошибка", $"Не удалось загрузить данные: {error}", "ОК");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Ошибка подключения: {ex.Message}", "ОК");
        }
    }

    private async void OnDeleteCarClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Удаление", "Вы уверены, что хотите удалить этот автомобиль?", "Да", "Нет");
        if (!confirm) return;

        try
        {
            using var client = new HttpClient();
            var response = await client.DeleteAsync($"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Cars/{_carId}");

            if (response.IsSuccessStatusCode)
            {
                await DisplayAlert("Успех", "Автомобиль удалён.", "ОК");
                if (Application.Current?.Windows.Count > 0)
                {
                    Application.Current.Windows[0].Page = new GaragePage();
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                await DisplayAlert("Ошибка", $"Не удалось удалить: {error}", "ОК");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Ошибка подключения: {ex.Message}", "ОК");
        }
    }

    private void BackButton_Clicked(object sender, EventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new GaragePage();
        }
    }

    private void OnDocuments_Clicked(object sender, EventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new DocumentsPage(_carId);
        }
    }

    private void OnFuelClicked(object sender, EventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new FuelPage(_carId);
        }
    }
}

public class CarDetails
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string FuelType { get; set; } = string.Empty;
    public string Year { get; set; } = string.Empty;
    public string Vin { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public string PhotoPath { get; set; } = string.Empty;
}