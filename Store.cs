using System.IO.Compression;
using System.Text.Json;

namespace MvnStudio;

// Pasta do projeto:  code.json | assets/chars | assets/bg | sounds
public static class Store
{
    public static readonly JsonSerializerOptions J = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public static string Root
    {
        get { var p = Path.Combine(FileSystem.AppDataDirectory, "projects"); Directory.CreateDirectory(p); return p; }
    }

    public static string Dir(string n) => Path.Combine(Root, n);
    public static string KindDir(string n, string kind) =>
        kind == "sounds" ? Path.Combine(Dir(n), "sounds") : Path.Combine(Dir(n), "assets", kind);

    public static string Clean(string s)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Trim().Replace(' ', '_');
    }

    public static List<string> List() =>
        Directory.GetDirectories(Root).Select(Path.GetFileName).OrderBy(x => x).ToList();

    public static void EnsureDirs(string n)
    {
        foreach (var k in new[] { "chars", "bg", "sounds" }) Directory.CreateDirectory(KindDir(n, k));
    }

    static string Unique(string name)
    {
        name = Clean(name); if (name == "") name = "projeto";
        var n = name; int i = 2;
        while (Directory.Exists(Dir(n))) n = name + "_" + i++;
        return n;
    }

    public static string Create(string name)
    {
        var n = Unique(name);
        EnsureDirs(n);
        var g = new Game { Title = name.Trim() == "" ? "Meu jogo" : name.Trim() };
        var s = new Scene { Name = "inicio" };
        s.Blocks.Add(new Block { Type = "say", A = { ["who"] = "", ["text"] = "Bem-vindo ao MVN STUDIO! Toque na tela para continuar." } });
        s.Blocks.Add(new Block { Type = "say", A = { ["who"] = "Dica", ["text"] = "Importe cenários e personagens na aba Assets e monte seu roteiro com blocos." } });
        s.Blocks.Add(new Block { Type = "end", A = { ["text"] = "Fim" } });
        g.Scenes.Add(s);
        Save(n, g);
        return n;
    }

    public static Game Load(string n)
    {
        var f = Path.Combine(Dir(n), "code.json");
        Game g = null;
        if (File.Exists(f)) g = JsonSerializer.Deserialize<Game>(File.ReadAllText(f), J);
        g ??= new Game { Title = n };
        if (g.Scenes.Count == 0) g.Scenes.Add(new Scene { Name = "inicio" });
        return g;
    }

    public static void Save(string n, Game g) =>
        File.WriteAllText(Path.Combine(Dir(n), "code.json"), JsonSerializer.Serialize(g, J));

    public static void Delete(string n) { if (Directory.Exists(Dir(n))) Directory.Delete(Dir(n), true); }

    public static List<string> Files(string n, string kind)
    {
        var d = KindDir(n, kind);
        if (!Directory.Exists(d)) return new();
        return Directory.GetFiles(d).Select(Path.GetFileName).OrderBy(x => x).ToList();
    }

    public static async Task Import(string n, string kind, FileResult r)
    {
        var dir = KindDir(n, kind); Directory.CreateDirectory(dir);
        var name = Clean(r.FileName);
        var dest = Path.Combine(dir, name); int i = 2;
        while (File.Exists(dest))
            dest = Path.Combine(dir, Path.GetFileNameWithoutExtension(name) + "_" + i++ + Path.GetExtension(name));
        using var s = await r.OpenReadAsync();
        using var f = File.Create(dest);
        await s.CopyToAsync(f);
    }

    // ---------- .mvn (zip) ----------
    public static string ExportMvn(string n)
    {
        var p = Path.Combine(FileSystem.CacheDirectory, n + ".mvn");
        if (File.Exists(p)) File.Delete(p);
        ZipFile.CreateFromDirectory(Dir(n), p);
        return p;
    }

    public static async Task<string> ImportMvn(FileResult r)
    {
        var tmp = Path.Combine(FileSystem.CacheDirectory, "imp_" + Guid.NewGuid().ToString("N") + ".zip");
        using (var s = await r.OpenReadAsync())
        using (var f = File.Create(tmp)) await s.CopyToAsync(f);
        var n = Unique(Path.GetFileNameWithoutExtension(r.FileName));
        try
        {
            ZipFile.ExtractToDirectory(tmp, Dir(n));
            if (!File.Exists(Path.Combine(Dir(n), "code.json"))) throw new Exception("Arquivo .mvn inválido: falta code.json");
            EnsureDirs(n);
        }
        catch { Delete(n); throw; }
        finally { File.Delete(tmp); }
        return n;
    }

    // ---------- Validação ----------
    public static List<string> Validate(string n)
    {
        var g = Load(n); var w = new List<string>();
        var names = g.Scenes.Select(s => s.Name).ToHashSet();
        if (!names.Contains(g.Start)) w.Add("Cena inicial não existe: " + g.Start);
        foreach (var s in g.Scenes)
        {
            if (s.Blocks.Count == 0) w.Add($"[{s.Name}] cena vazia");
            for (int i = 0; i < s.Blocks.Count; i++)
            {
                var b = s.Blocks[i]; var d = BlockDefs.Get(b.Type);
                foreach (var f in d.Fields)
                {
                    var v = b.A.TryGetValue(f.Key, out var x) ? x : "";
                    if (f.Kind is "chars" or "bg" or "sounds")
                    {
                        if (v == "") w.Add($"[{s.Name} #{i + 1}] {d.Label}: sem arquivo");
                        else if (!File.Exists(Path.Combine(KindDir(n, f.Kind), v))) w.Add($"[{s.Name} #{i + 1}] arquivo não encontrado: {v}");
                    }
                    else if (f.Kind == "scene" || (f.Kind == "scene?" && v != ""))
                    {
                        if (!names.Contains(v)) w.Add($"[{s.Name} #{i + 1}] cena não existe: '{v}'");
                    }
                }
            }
            var last = s.Blocks.LastOrDefault()?.Type;
            if (s.Blocks.Count > 0 && last is not ("end" or "goto" or "choice" or "if"))
                w.Add($"[{s.Name}] termina sem ‘Fim’, ‘Ir para’ ou ‘Escolha’");
        }
        return w;
    }
}
