
using System.Collections.ObjectModel;

namespace MyCar;

public partial class NewsPage : ContentPage
{
    private readonly NewsApi _newsApi = new();

    private readonly ObservableCollection<NewsArticle> _articles = new();

    private CancellationTokenSource? _loadCts;

    private string _selectedCategory = "Все";

    public NewsPage()
    {
        InitializeComponent();

        NewsList.ItemsSource = _articles;

        Loaded += async (_, _) =>
        {
            await LoadNewsAsync();
        };
    }

    private async void OnCategoryClicked(object sender, EventArgs e)
    {
        if (sender is not Button button)
            return;

        if (button.CommandParameter is not string category)
            return;

        _selectedCategory = category;

        UpdateCategoryButtons();

        await LoadNewsAsync();
    }

    private void UpdateCategoryButtons()
    {
        foreach (var child in CategoriesLayout.Children)
        {
            if (child is not Button button)
                continue;

            bool selected =
                button.CommandParameter?.ToString() == _selectedCategory;

            button.BackgroundColor = selected
                ? Color.FromArgb("#B17457")
                : Color.FromArgb("#D8D2C2");

            button.TextColor = selected
                ? Color.FromArgb("#F9F7F0")
                : Color.FromArgb("#4A4947");
        }
    }

    private async Task LoadNewsAsync()
    {
        _loadCts?.Cancel();

        var currentCts = new CancellationTokenSource();
        _loadCts = currentCts;

        var token = currentCts.Token;

        try
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;

            StatusLabel.Text = "Загружаем новости...";

            _articles.Clear();

            var news = await _newsApi.GetNewsAsync(
                _selectedCategory,
                token);

            token.ThrowIfCancellationRequested();

            foreach (var article in news)
            {
                _articles.Add(article);
            }

            StatusLabel.Text = news.Count > 0
                ? $"Найдено новостей: {news.Count} · Источник: GDELT"
                : "По этой категории пока ничего не найдено.";
        }
        catch (OperationCanceledException)
        {
            // Предыдущий запрос отменён при выборе другой категории.
        }
        catch (Exception ex)
        {
            if (!token.IsCancellationRequested)
            {
                StatusLabel.Text = "Не удалось загрузить новости.";

                await DisplayAlert(
                    "Ошибка загрузки",
                    ex.Message,
                    "OK");
            }
        }
        finally
        {
            if (_loadCts == currentCts)
            {
                LoadingIndicator.IsRunning = false;
                LoadingIndicator.IsVisible = false;

                _loadCts = null;
            }

            currentCts.Dispose();
        }
    }

    private async void OnArticleTapped(object sender, TappedEventArgs e)
    {
        if (sender is not TapGestureRecognizer gesture)
            return;

        if (gesture.CommandParameter is not NewsArticle article)
            return;

        if (string.IsNullOrWhiteSpace(article.Url))
            return;

        try
        {
            await Launcher.OpenAsync(article.Url);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Не удалось открыть статью",
                ex.Message,
                "OK");
        }
    }

    protected override void OnDisappearing()
    {
        _loadCts?.Cancel();

        base.OnDisappearing();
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
        // Уже открыта страница новостей.
    }

    private void Profile_Tapped(object sender, TappedEventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new ProfilePage();
        }
    }
}
