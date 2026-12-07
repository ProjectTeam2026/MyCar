
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MyCar;

public class NewsArticle : INotifyPropertyChanged
{
    private string _imageUrl = "";

    public string Title { get; set; } = "Без заголовка";
    public string Url { get; set; } = "";
    public string Source { get; set; } = "";

    public string ImageUrl
    {
        get => _imageUrl;
        set
        {
            if (_imageUrl == value)
                return;

            _imageUrl = value;
            OnPropertyChanged();
        }
    }

    public DateTime PublishedAt { get; set; }

    public string DateText =>
        PublishedAt == DateTime.MinValue
            ? "Дата не указана"
            : PublishedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");

    public string Category { get; set; } = "";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(
        [CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(
            this,
            new PropertyChangedEventArgs(propertyName));
    }
}
