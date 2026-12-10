using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.Text;

namespace MyCar;

public partial class FuelPage : ContentPage
{
    private int _carId;
    private bool _openedFromMain;
    public ObservableCollection<FuelRecord> Records { get; set; } = new();

    public FuelPage(int carId, bool openedFromMain = false)
    {
        InitializeComponent();
        _carId = carId;
        _openedFromMain = openedFromMain;
        RecordsList.ItemsSource = Records;
        RecordDatePicker.Date = DateTime.Today;
        LoadRecords();
    }

    private async void LoadRecords()
    {
        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync($"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Fuel/{_carId}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var records = JsonConvert.DeserializeObject<List<FuelRecord>>(json);

                Records.Clear();
                if (records != null)
                {
                    foreach (var r in records)
                        Records.Add(r);
                }
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Не удалось загрузить записи: {ex.Message}", "ОК");
        }
    }

    private async void OnAddRecordClicked(object sender, EventArgs e)
    {
        if (!int.TryParse(EntryOdometer.Text, out int odometer) || odometer <= 0)
        {
            await DisplayAlert("Ошибка", "Введите корректные показания одометра", "ОК");
            return;
        }

        if (!int.TryParse(EntryLiters.Text, out int liters) || liters <= 0)
        {
            await DisplayAlert("Ошибка", "Введите корректное количество литров", "ОК");
            return;
        }

        try
        {
            var request = new
            {
                CarId = _carId,
                RecordDate = RecordDatePicker.Date,
                Odometer = odometer,
                Liters = liters
            };

            using var client = new HttpClient();
            var json = JsonConvert.SerializeObject(request);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync(
                "https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Fuel", content);

            if (response.IsSuccessStatusCode)
            {
                await DisplayAlert("Успех", "Запись добавлена!", "ОК");
                EntryOdometer.Text = "";
                EntryLiters.Text = "";
                LoadRecords();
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
    }

    private void OnCalculateClicked(object sender, EventArgs e)
    {
        DateTime start = StartDatePicker.Date ?? DateTime.Today;
        DateTime end = EndDatePicker.Date ?? DateTime.Today;

        if (start > end)
        {
            DisplayAlert("Ошибка", "Дата начала не может быть позже даты окончания", "ОК");
            return;
        }

        var periodRecords = Records
            .Where(r => DateTime.TryParse(r.RecordDate, out var date) && date >= start && date <= end)
            .ToList();

        if (periodRecords.Count < 2)
        {
            ResultLabel.IsVisible = true;
            ResultLabel.Text = "Недостаточно данных для расчёта (нужно минимум 2 записи)";
            return;
        }

        int maxOdometer = periodRecords.Max(r => r.Odometer);
        int minOdometer = periodRecords.Min(r => r.Odometer);
        int distance = maxOdometer - minOdometer;

        if (distance <= 0)
        {
            ResultLabel.IsVisible = true;
            ResultLabel.Text = "Пробег за период равен 0, расчёт невозможен";
            return;
        }

        int totalLiters = periodRecords.Sum(r => r.Liters);
        double consumption = (double)totalLiters / distance * 100;
        int rounded = (int)Math.Round(consumption);

        ResultLabel.IsVisible = true;
        ResultLabel.Text = $"Расход: {rounded} л / 100 км\n(пробег {distance} км, {totalLiters} л)";
    }

    private async void OnDeleteRecordClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is FuelRecord record)
        {
            bool confirm = await DisplayAlert("Удаление", "Удалить эту запись о заправке?", "Да", "Нет");
            if (!confirm) return;

            try
            {
                using var client = new HttpClient();
                var response = await client.DeleteAsync($"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Fuel/{record.Id}");

                if (response.IsSuccessStatusCode)
                {
                    await DisplayAlert("Успех", "Запись удалена.", "ОК");
                    LoadRecords(); 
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
    }

    private void BackButton_Clicked(object sender, EventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            if (_openedFromMain)
            {
                Application.Current.Windows[0].Page = new MainScreenPage();
            }
            else
            {
                Application.Current.Windows[0].Page = new CarPage(_carId);
            }
        }
    }
}

public class FuelRecord
{
    public int Id { get; set; }
    public string RecordDate { get; set; } = string.Empty;
    public int Odometer { get; set; }
    public int Liters { get; set; }

    public string DateDisplay => DateTime.TryParse(RecordDate, out var dt) ? dt.ToString("dd.MM.yyyy") : RecordDate;
    public string OdometerDisplay => $"{Odometer} км";
    public string LitersDisplay => $"{Liters} л";
}