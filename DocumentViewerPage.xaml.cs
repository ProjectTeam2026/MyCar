namespace MyCar;

public partial class DocumentViewerPage : ContentPage
{
    private string _documentUrl;
    private int _carId;

    public DocumentViewerPage(string documentUrl, int carId)
    {
        InitializeComponent();
        _documentUrl = documentUrl;
        _carId = carId;

        string htmlContent = $@"
    <html>
    <head>
        <meta name='viewport' content='width=device-width, initial-scale=1.0'>
        <style>
            body {{ margin: 0; padding: 0; text-align: center; background-color: #4A4947; }}
            img {{ max-width: 100%; height: auto; }}
        </style>
    </head>
    <body>
        <img src='{documentUrl}' />
    </body>
    </html>";

        DocWebView.Source = new HtmlWebViewSource { Html = htmlContent };
    }

    private void OnNavigating(object sender, WebNavigatingEventArgs e)
    {
        
    }

    private void BackButton_Clicked(object sender, EventArgs e)
    {
        if (Application.Current?.Windows.Count > 0)
        {
            Application.Current.Windows[0].Page = new DocumentsPage(_carId);
        }
    }
}