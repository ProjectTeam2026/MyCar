using Newtonsoft.Json;
using System.Collections.ObjectModel;

namespace MyCar;

public partial class DocumentsPage : ContentPage
{
    private int _carId;
    public ObservableCollection<DocumentItem> Documents { get; set; } = new();

    public DocumentsPage(int carId)
    {
        InitializeComponent();
        _carId = carId;
        DocumentsList.ItemsSource = Documents;
        LoadDocuments();
    }

    private async void LoadDocuments()
    {
        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync($"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Documents/{_carId}");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var docs = JsonConvert.DeserializeObject<List<DocumentItem>>(json);

                Documents.Clear();
                if (docs != null)
                {
                    foreach (var doc in docs)
                    {
                        Documents.Add(doc);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Не удалось загрузить документы: {ex.Message}", "ОК");
        }
    }

    private async void OnUploadClicked(object sender, EventArgs e)
    {
        string docName = await DisplayPromptAsync(
            "Название документа",
            "Введите название документа (например, ПТС, Страховка):",
            "Продолжить",
            "Отмена",
            placeholder: "ПТС",
            maxLength: 50);

        if (docName == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(docName))
        {
            await DisplayAlert("Ошибка", "Название документа не может быть пустым. Попробуйте снова.", "ОК");
            return;
        }

        try
        {
            var imageFileType = new FilePickerFileType(
                new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                { DevicePlatform.Android, new[] { "image/jpeg", "image/png" } },
                { DevicePlatform.iOS, new[] { "public.jpeg", "public.png" } },
                { DevicePlatform.WinUI, new[] { ".jpg", ".jpeg", ".png" } }
                });

            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Выберите изображение",
                FileTypes = imageFileType
            });

            if (file == null) return;

            byte[] fileBytes;
            using (var stream = await file.OpenReadAsync())
            {
                using var memoryStream = new MemoryStream();
                await stream.CopyToAsync(memoryStream);
                fileBytes = memoryStream.ToArray();
            }

            using var client = new HttpClient();
            using var form = new MultipartFormDataContent();

            form.Add(new StringContent(_carId.ToString()), "carId");
            form.Add(new StringContent(docName), "documentName");

            var fileContent = new ByteArrayContent(fileBytes);
            fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType ?? "image/jpeg");
            form.Add(fileContent, "file", file.FileName);

            var response = await client.PostAsync(
                "https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Documents/upload", form);

            if (response.IsSuccessStatusCode)
            {
                await DisplayAlert("Успех", "Документ загружен!", "ОК");
                LoadDocuments();
            }
            else
            {
                var error = await response.Content.ReadAsStringAsync();
                await DisplayAlert("Ошибка", $"Ошибка сервера: {error}", "ОК");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", $"Ошибка выбора или загрузки: {ex.Message}", "ОК");
        }
    }

    private void OnOpenDocumentClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is DocumentItem doc)
        {
            string url = $"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/documents/{doc.FilePath}";

            if (Application.Current?.Windows.Count > 0)
            {
                Application.Current.Windows[0].Page = new ImageViewerPage(url, _carId);
            }
        }
    }

    private async void OnDeleteDocumentClicked(object sender, EventArgs e)
    {
        if (sender is Button button && button.CommandParameter is DocumentItem doc)
        {
            bool confirm = await DisplayAlert("Удаление", $"Удалить документ \"{doc.FileName}\"?", "Да", "Нет");
            if (!confirm) return;

            try
            {
                using var client = new HttpClient();
                var response = await client.DeleteAsync($"https://mycarapi-lyubovchernyshova.msk1.amvera.tech/api/Documents/{doc.Id}");

                if (response.IsSuccessStatusCode)
                {
                    await DisplayAlert("Успех", "Документ удалён.", "ОК");
                    LoadDocuments(); 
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
            Application.Current.Windows[0].Page = new CarPage(_carId);
        }
    }
}

public class DocumentItem
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }

    public string UploadedAtDisplay => UploadedAt.ToString("dd.MM.yyyy HH:mm");
}