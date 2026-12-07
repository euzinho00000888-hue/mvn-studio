namespace MvnStudio;

public class PreviewPage : ContentPage
{
    public PreviewPage(string project)
    {
        Title = "Testar";
        BackgroundColor = Colors.Black;
        string html;
        try { html = HtmlExporter.Build(project, true); }
        catch (Exception ex) { html = "<body style='background:#0B1B33;color:#fff'>Erro: " + System.Net.WebUtility.HtmlEncode(ex.Message); }
        Content = new WebView { Source = new HtmlWebViewSource { Html = html } };
    }
}
