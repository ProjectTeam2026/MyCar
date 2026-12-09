namespace MyCar;

public partial class ImageViewerPage : ContentPage
{
    private int _carId;

    public ImageViewerPage(string imageUrl, int carId)
    {
        InitializeComponent();
        _carId = carId;
        DocumentImage.Source = imageUrl;
    }

    private void BackButton_Clicked(object sender, EventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new DocumentsPage(_carId);
        }
    }
}