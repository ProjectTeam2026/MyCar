namespace MyCar;

public class NewsArticle
{
    public string Title { get; set; } = "Без заголовка";

    public string Url { get; set; } = "";

    public string Source { get; set; } = "";

    public string ImageUrl { get; set; } = "";

    public DateTime PublishedAt { get; set; }

    public string DateText => PublishedAt == DateTime.MinValue
        ? "Дата не указана"
        : PublishedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");

    public string Category { get; set; } = "";
}
