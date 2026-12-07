namespace MvnStudio;

public class ProjectsPage : ContentPage
{
    readonly VerticalStackLayout list = new() { Spacing = 8, Padding = new Thickness(10, 0) };

    public ProjectsPage()
    {
        Title = "MVN STUDIO";
        BackgroundColor = Theme.Bg;

        var top = new Grid { ColumnSpacing = 8, Padding = 10 };
        top.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        top.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        top.At(Theme.Btn("＋ Novo projeto", NewProject), 0);
        top.At(Theme.Btn("📥 Importar .mvn", ImportProject, Theme.Card), 1);

        var root = new VerticalStackLayout();
        root.Add(top);
        root.Add(list);
        root.Add(new Label { Text = "MVN STUDIO v1.0 • crie, teste e exporte sua visual novel", TextColor = Theme.Light, FontSize = 11, HorizontalTextAlignment = TextAlignment.Center, Margin = new Thickness(0, 20) });
        Content = new ScrollView { Content = root };
    }

    protected override void OnAppearing() { base.OnAppearing(); Refresh(); }

    void Refresh()
    {
        list.Children.Clear();
        var ps = Store.List();
        if (ps.Count == 0) list.Add(Theme.Lbl("Nenhum projeto ainda. Toque em “＋ Novo projeto”.", 14, Theme.Light));
        foreach (var p in ps)
        {
            var name = p;
            var row = new Grid { ColumnSpacing = 6 };
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.At(Theme.Btn("🎬  " + name, () => Navigation.PushAsync(new EditorPage(name)), Theme.Card), 0);
            row.At(Theme.Btn("🗑", async () =>
            {
                if (await DisplayAlert("Excluir", $"Apagar o projeto “{name}”?", "Apagar", "Cancelar")) { Store.Delete(name); Refresh(); }
            }, Theme.Danger), 1);
            list.Add(row);
        }
    }

    async void NewProject()
    {
        var n = await DisplayPromptAsync("Novo projeto", "Nome da visual novel:");
        if (string.IsNullOrWhiteSpace(n)) return;
        var folder = Store.Create(n);
        await Navigation.PushAsync(new EditorPage(folder));
    }

    async void ImportProject()
    {
        try
        {
            var r = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Escolha um arquivo .mvn" });
            if (r == null) return;
            await Store.ImportMvn(r);
            Refresh();
        }
        catch (Exception ex) { await DisplayAlert("Erro", ex.Message, "OK"); }
    }
}
