namespace MvnStudio;

public class EditorPage : ContentPage
{
    readonly string P;
    Game G;
    Scene Cur;
    readonly ContentView body = new();

    static readonly FilePickerFileType AudioType = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        { DevicePlatform.Android, new[] { "audio/*" } }
    });

    void Save() => Store.Save(P, G);

    public EditorPage(string project)
    {
        P = project; G = Store.Load(P); Cur = G.Scenes[0];
        Title = P; BackgroundColor = Theme.Bg;

        var tabs = new Grid { ColumnSpacing = 6, Padding = new Thickness(8, 6) };
        for (int i = 0; i < 3; i++) tabs.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        tabs.At(Theme.Btn("📜 Roteiro", ShowScript), 0);
        tabs.At(Theme.Btn("🎨 Assets", ShowAssets), 1);
        tabs.At(Theme.Btn("⚙ Projeto", ShowProject), 2);

        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        grid.At(tabs, 0, 0);
        grid.At(body, 0, 1);
        Content = grid;
        ShowScript();
    }

    // =============== ROTEIRO (programação visual) ===============
    void ShowScript()
    {
        var root = new VerticalStackLayout { Spacing = 8, Padding = 10 };

        var pick = new Picker { Title = "Cena", ItemsSource = G.Scenes.Select(s => s.Name).ToList(), SelectedItem = Cur.Name, TextColor = Colors.White, TitleColor = Theme.Light, BackgroundColor = Theme.Panel };
        pick.SelectedIndexChanged += (s, e) => { if (pick.SelectedIndex >= 0 && G.Scenes[pick.SelectedIndex] != Cur) { Cur = G.Scenes[pick.SelectedIndex]; ShowScript(); } };
        root.Add(pick);

        var ops = new Grid { ColumnSpacing = 6 };
        for (int i = 0; i < 3; i++) ops.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        ops.At(Theme.Btn("＋ Cena", AddScene, Theme.Card), 0);
        ops.At(Theme.Btn("✏ Renomear", RenameScene, Theme.Card), 1);
        ops.At(Theme.Btn("🗑 Cena", DeleteScene, Theme.Danger), 2);
        root.Add(ops);

        for (int i = 0; i < Cur.Blocks.Count; i++) root.Add(Card(Cur.Blocks[i], i));

        root.Add(Theme.Btn("＋ Adicionar bloco", async () =>
        {
            var labels = BlockDefs.All.Select(d => d.Label).ToArray();
            var pickLabel = await DisplayActionSheet("Novo bloco", "Cancelar", null, labels);
            var def = BlockDefs.All.FirstOrDefault(d => d.Label == pickLabel);
            if (def == null) return;
            Cur.Blocks.Add(BlockDefs.New(def.Type)); Save(); ShowScript();
        }));
        body.Content = new ScrollView { Content = root };
    }

    View Card(Block b, int idx)
    {
        var d = BlockDefs.Get(b.Type);
        var stack = new VerticalStackLayout { Spacing = 6 };

        var head = new Grid { ColumnSpacing = 0 };
        head.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        for (int i = 0; i < 4; i++) head.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        head.At(new Label { Text = $"{idx + 1}. {d.Label}", TextColor = Colors.White, FontAttributes = FontAttributes.Bold, VerticalOptions = LayoutOptions.Center }, 0);
        head.At(Theme.Mini("▲", () => Move(idx, -1)), 1);
        head.At(Theme.Mini("▼", () => Move(idx, 1)), 2);
        head.At(Theme.Mini("⧉", () =>
        {
            Cur.Blocks.Insert(idx + 1, new Block { Type = b.Type, A = new Dictionary<string, string>(b.A) }); Save(); ShowScript();
        }), 3);
        head.At(Theme.Mini("✕", () => { Cur.Blocks.RemoveAt(idx); Save(); ShowScript(); }), 4);
        stack.Add(head);

        foreach (var f in d.Fields) stack.Add(FieldView(b, f));

        return new Border
        {
            BackgroundColor = Theme.Card,
            Stroke = new SolidColorBrush(Color.FromArgb(d.Hex)),
            StrokeThickness = 2,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
            Padding = 10,
            Content = stack
        };
    }

    void Move(int idx, int dir)
    {
        int j = idx + dir;
        if (j < 0 || j >= Cur.Blocks.Count) return;
        (Cur.Blocks[idx], Cur.Blocks[j]) = (Cur.Blocks[j], Cur.Blocks[idx]);
        Save(); ShowScript();
    }

    View FieldView(Block b, F f)
    {
        string Get() => b.A.TryGetValue(f.Key, out var v) ? v : "";
        var row = new VerticalStackLayout { Spacing = 2 };
        row.Add(Theme.Lbl(f.Label, 11, Theme.Light));

        if (f.Kind == "long")
        {
            var ed = new Editor { Text = Get(), AutoSize = EditorAutoSizeOption.TextChanges, TextColor = Colors.White, BackgroundColor = Theme.Panel, MinimumHeightRequest = 60 };
            ed.TextChanged += (s, e) => { b.A[f.Key] = ed.Text ?? ""; Save(); };
            row.Add(ed);
        }
        else if (f.Kind == "text" || f.Kind == "num")
        {
            var en = new Entry { Text = Get(), TextColor = Colors.White, BackgroundColor = Theme.Panel, Keyboard = f.Kind == "num" ? Keyboard.Numeric : Keyboard.Default };
            en.TextChanged += (s, e) => { b.A[f.Key] = en.Text ?? ""; Save(); };
            row.Add(en);
        }
        else
        {
            List<string> items = f.Kind switch
            {
                "chars" or "bg" or "sounds" => Store.Files(P, f.Kind),
                "scene" => G.Scenes.Select(s => s.Name).ToList(),
                "scene?" => new List<string> { "" }.Concat(G.Scenes.Select(s => s.Name)).ToList(),
                "pos" => new() { "left", "center", "right" },
                "posall" => new() { "all", "left", "center", "right" },
                "op" => new() { "==", "!=", ">", "<", ">=", "<=" },
                _ => new()
            };
            var cur = Get();
            if (cur == "" && f.Kind != "scene?" && items.Count > 0) { cur = items[0]; b.A[f.Key] = cur; }
            var pk = new Picker { Title = items.Count == 0 ? "(importe na aba Assets)" : "Escolher", ItemsSource = items, TextColor = Colors.White, TitleColor = Theme.Light, BackgroundColor = Theme.Panel };
            if (items.Contains(cur)) pk.SelectedItem = cur;
            pk.SelectedIndexChanged += (s, e) => { if (pk.SelectedIndex >= 0) { b.A[f.Key] = items[pk.SelectedIndex]; Save(); } };
            row.Add(pk);
        }
        return row;
    }

    async void AddScene()
    {
        var n = (await DisplayPromptAsync("Nova cena", "Nome da cena:"))?.Trim();
        if (string.IsNullOrEmpty(n)) return;
        if (G.Scenes.Any(s => s.Name == n)) { await DisplayAlert("Ops", "Já existe uma cena com esse nome.", "OK"); return; }
        Cur = new Scene { Name = n }; G.Scenes.Add(Cur); Save(); ShowScript();
    }

    async void RenameScene()
    {
        var n = (await DisplayPromptAsync("Renomear cena", "Novo nome:", initialValue: Cur.Name))?.Trim();
        if (string.IsNullOrEmpty(n) || n == Cur.Name) return;
        if (G.Scenes.Any(s => s.Name == n)) { await DisplayAlert("Ops", "Já existe uma cena com esse nome.", "OK"); return; }
        var old = Cur.Name;
        foreach (var s in G.Scenes) foreach (var b in s.Blocks)
                foreach (var k in new[] { "scene", "g1", "g2", "g3" })
                    if (b.A.TryGetValue(k, out var v) && v == old) b.A[k] = n;
        if (G.Start == old) G.Start = n;
        Cur.Name = n; Save(); ShowScript();
    }

    async void DeleteScene()
    {
        if (G.Scenes.Count <= 1) { await DisplayAlert("Ops", "O projeto precisa ter ao menos 1 cena.", "OK"); return; }
        if (!await DisplayAlert("Excluir cena", $"Apagar “{Cur.Name}”?", "Apagar", "Cancelar")) return;
        G.Scenes.Remove(Cur);
        if (G.Start == Cur.Name) G.Start = G.Scenes[0].Name;
        Cur = G.Scenes[0]; Save(); ShowScript();
    }

    // =============== ASSETS ===============
    void ShowAssets()
    {
        var root = new VerticalStackLayout { Spacing = 8, Padding = 10 };
        Section(root, "🧍 Personagens / sprites (PNG com fundo transparente)", "chars");
        Section(root, "🏞 Cenários (fundos)", "bg");
        Section(root, "🎵 Sons e músicas (mp3, ogg, wav)", "sounds");
        body.Content = new ScrollView { Content = root };
    }

    void Section(VerticalStackLayout root, string title, string kind)
    {
        root.Add(new Label { Text = title, TextColor = Theme.Light, FontAttributes = FontAttributes.Bold, FontSize = 15, Margin = new Thickness(0, 10, 0, 0) });
        root.Add(Theme.Btn("＋ Importar", async () => { await ImportAssets(kind); ShowAssets(); }));
        foreach (var f in Store.Files(P, kind))
        {
            var file = f;
            var path = Path.Combine(Store.KindDir(P, kind), file);
            var row = new Grid { ColumnSpacing = 8 };
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            if (kind == "sounds") row.At(new Label { Text = "🎵", FontSize = 26, WidthRequest = 48, HorizontalTextAlignment = TextAlignment.Center }, 0);
            else row.At(new Image { Source = ImageSource.FromStream(() => File.OpenRead(path)), WidthRequest = 48, HeightRequest = 48, Aspect = Aspect.AspectFit, BackgroundColor = Theme.Panel }, 0);
            row.At(new Label { Text = file, TextColor = Colors.White, VerticalOptions = LayoutOptions.Center, LineBreakMode = LineBreakMode.MiddleTruncation }, 1);
            row.At(Theme.Mini("🗑", async () =>
            {
                if (await DisplayAlert("Excluir", file, "Apagar", "Cancelar")) { File.Delete(path); ShowAssets(); }
            }), 2);
            root.Add(row);
        }
    }

    async Task ImportAssets(string kind)
    {
        try
        {
            var rs = await FilePicker.Default.PickMultipleAsync(new PickOptions
            {
                PickerTitle = "Escolha os arquivos",
                FileTypes = kind == "sounds" ? AudioType : FilePickerFileType.Images
            });
            if (rs == null) return;
            foreach (var r in rs) await Store.Import(P, kind, r);
        }
        catch (Exception ex) { await DisplayAlert("Erro", ex.Message, "OK"); }
    }

    // =============== PROJETO ===============
    void ShowProject()
    {
        var r = new VerticalStackLayout { Spacing = 10, Padding = 10 };
        r.Add(Theme.Lbl("Título do jogo", 12, Theme.Light));
        var t = new Entry { Text = G.Title, TextColor = Colors.White, BackgroundColor = Theme.Panel };
        t.TextChanged += (s, e) => { G.Title = e.NewTextValue ?? ""; Save(); };
        r.Add(t);

        r.Add(Theme.Lbl("Cena inicial", 12, Theme.Light));
        var sp = new Picker { ItemsSource = G.Scenes.Select(s => s.Name).ToList(), SelectedItem = G.Start, TextColor = Colors.White, BackgroundColor = Theme.Panel };
        sp.SelectedIndexChanged += (s, e) => { if (sp.SelectedIndex >= 0) { G.Start = G.Scenes[sp.SelectedIndex].Name; Save(); } };
        r.Add(sp);

        int blocks = G.Scenes.Sum(s => s.Blocks.Count);
        r.Add(Theme.Lbl($"📊 {G.Scenes.Count} cenas • {blocks} blocos • {Store.Files(P, "chars").Count} sprites • {Store.Files(P, "bg").Count} cenários • {Store.Files(P, "sounds").Count} sons", 12, Theme.Light));

        r.Add(Theme.Btn("▶ Testar jogo", () => { Save(); Navigation.PushAsync(new PreviewPage(P)); }));
        r.Add(Theme.Btn("✅ Validar projeto", async () =>
        {
            var w = Store.Validate(P);
            await DisplayAlert("Validação", w.Count == 0 ? "Tudo certo! Nenhum problema encontrado. 🎉" : string.Join("\n", w.Take(25)) + (w.Count > 25 ? $"\n…e mais {w.Count - 25}" : ""), "OK");
        }, Theme.Card));
        r.Add(Theme.Btn("🌐 Exportar HTML (.zip p/ site de jogos)", () => Export(() => HtmlExporter.ExportZip(P), "Exportar HTML"), Theme.Card));
        r.Add(Theme.Btn("💾 Exportar projeto (.mvn)", () => Export(() => Store.ExportMvn(P), "Exportar .mvn"), Theme.Card));

        r.Add(new Label
        {
            Text = "Dicas:\n• Use {variavel} dentro dos diálogos para mostrar valores.\n• Blocos “Escolha” + “Se variável” criam finais múltiplos.\n• Envie o .zip direto no itch.io (marque “played in browser”).\n• Compartilhe o .mvn com amigos para eles editarem.",
            TextColor = Theme.Light, FontSize = 12, Margin = new Thickness(0, 10)
        });
        body.Content = new ScrollView { Content = r };
    }

    async void Export(Func<string> make, string title)
    {
        try
        {
            Save();
            var p = await Task.Run(make);
            await Share.Default.RequestAsync(new ShareFileRequest { Title = title, File = new ShareFile(p) });
        }
        catch (Exception ex) { await DisplayAlert("Erro", ex.Message, "OK"); }
    }
}
