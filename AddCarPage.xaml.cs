using Newtonsoft.Json;
using System.Text;

namespace MyCar;

public partial class AddCarPage : ContentPage
{
    private string _selectedPhotoPath = "";

    public AddCarPage()
    {
        InitializeComponent();
    }

    private async void OnPickPhotoClicked(object sender, EventArgs e)
    {
        try
        {
            var photo = await MediaPicker.PickPhotoAsync();
            if (photo != null)
            {
                _selectedPhotoPath = photo.FullPath;
                CarPhoto.Source = ImageSource.FromFile(_selectedPhotoPath);
                CarPhoto.IsVisible = true;

                PickPhotoButton.IsVisible = false;
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Не удалось выбрать фото: {ex.Message}", "ОК");
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(EntryPlate.Text))
        {
            await DisplayAlert("Ошибка", "Введите гос. номер", "ОК");
            return;
        }

        if (string.IsNullOrWhiteSpace(EntryBrand.Text))
        {
            await DisplayAlert("Ошибка", "Введите марку", "ОК");
            return;
        }

        if (string.IsNullOrWhiteSpace(EntryModel.Text))
        {
            await DisplayAlert("Ошибка", "Введите модель", "ОК");
            return;
        }

        string vin = EntryVin.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(vin))
        {
            await DisplayAlert("Ошибка", "Введите VIN", "ОК");
            return;
        }
        if (vin.Length != 17)
        {
            await DisplayAlert("Ошибка", "VIN должен содержать ровно 17 символов", "ОК");
            return;
        }

        string year = EntryYear.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(year))
        {
            await DisplayAlert("Ошибка", "Введите год выпуска", "ОК");
            return;
        }

        string color = EntryColor.Text?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(color))
        {
            await DisplayAlert("Ошибка", "Введите цвет", "ОК");
            return;
        }

        int userId = Preferences.Default.Get("UserId", 0);
        if (userId == 0)
        {
            await DisplayAlert("Ошибка", "Пользователь не авторизован. Войдите заново.", "ОК");
            return;
        }

        try
        {
            var saveButton = (Button)sender;
            saveButton.IsEnabled = false;
            saveButton.Text = "СОХРАНЕНИЕ...";

            using var client = new HttpClient();
            using var form = new MultipartFormDataContent();

            form.Add(new StringContent(userId.ToString()), "UserId");
            form.Add(new StringContent(EntryPlate.Text?.Trim() ?? ""), "Number");
            form.Add(new StringContent(EntryBrand.Text?.Trim() ?? ""), "Brand");
            form.Add(new StringContent(EntryModel.Text?.Trim() ?? ""), "Model");
            form.Add(new StringContent(PickerFuel.SelectedItem?.ToString() ?? "Не указан"), "FuelType");
            form.Add(new StringContent(EntryYear.Text?.Trim() ?? ""), "Year");
            form.Add(new StringContent(EntryVin.Text?.Trim() ?? ""), "Vin");
            form.Add(new StringContent(EntryColor.Text?.Trim() ?? "Не указан"), "Color");

            if (!string.IsNullOrEmpty(_selectedPhotoPath) && File.Exists(_selectedPhotoPath))
            {
                var fileBytes = await File.ReadAllBytesAsync(_selectedPhotoPath);
                var fileContent = new ByteArrayContent(fileBytes);
                fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
                form.Add(fileContent, "photo", Path.GetFileName(_selectedPhotoPath));
            }

            var response = await client.PostAsync(
                "https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Cars",
                form);

            if (response.IsSuccessStatusCode)
            {
                await DisplayAlert("Успех", "Автомобиль добавлен!", "ОК");
                if (Application.Current?.Windows.Count > 0)
                {
                    Application.Current.Windows[0].Page = new GaragePage();
                }
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                await DisplayAlert("Ошибка", $"Ошибка сервера: {error}", "ОК");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Ошибка подключения: {ex.Message}", "ОК");
        }
        finally
        {
            var saveButton = (Button)sender;
            saveButton.IsEnabled = true;
            saveButton.Text = "Сохранить авто";
        }
    }

    private void BackButton_Clicked(object sender, EventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new GaragePage();
        }
    }
}


