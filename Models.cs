namespace MvnStudio;

public class Block { public string Type { get; set; } = ""; public Dictionary<string, string> A { get; set; } = new(); }
public class Scene { public string Name { get; set; } = ""; public List<Block> Blocks { get; set; } = new(); }
public class Game
{
    public string Title { get; set; } = "";
    public string Start { get; set; } = "inicio";
    public List<Scene> Scenes { get; set; } = new();
}

// Kind: text | long | num | chars | bg | sounds | scene | scene? | pos | posall | op
public record F(string Key, string Label, string Kind);
public record Def(string Type, string Label, string Hex, F[] Fields);

public static class BlockDefs
{
    public static readonly List<Def> All = new()
    {
        new Def("say", "💬 Diálogo", "#2F80ED", new[] { new F("who", "Quem fala (vazio = narração)", "text"), new F("text", "Texto  (use {variavel})", "long") }),
        new Def("bg", "🖼 Trocar cenário", "#4DA3FF", new[] { new F("file", "Cenário", "bg") }),
        new Def("show", "🧍 Mostrar personagem", "#3B7DD8", new[] { new F("file", "Sprite", "chars"), new F("pos", "Posição", "pos") }),
        new Def("hide", "🚪 Esconder personagem", "#3B7DD8", new[] { new F("pos", "Posição", "posall") }),
        new Def("music", "🎵 Tocar música (loop)", "#1F9BCF", new[] { new F("file", "Música", "sounds") }),
        new Def("stopmusic", "⏹ Parar música", "#1F9BCF", new F[0]),
        new Def("sfx", "🔊 Efeito sonoro", "#1F9BCF", new[] { new F("file", "Som", "sounds") }),
        new Def("wait", "⏱ Esperar", "#5C6BC0", new[] { new F("sec", "Segundos", "num") }),
        new Def("shake", "📳 Tremer tela", "#5C6BC0", new F[0]),
        new Def("choice", "🔀 Escolha", "#7E57C2", new[] {
            new F("t1", "Opção 1", "text"), new F("g1", "→ Cena", "scene?"),
            new F("t2", "Opção 2", "text"), new F("g2", "→ Cena", "scene?"),
            new F("t3", "Opção 3", "text"), new F("g3", "→ Cena", "scene?") }),
        new Def("goto", "➡ Ir para cena", "#7E57C2", new[] { new F("scene", "Cena", "scene") }),
        new Def("set", "📝 Definir variável", "#00838F", new[] { new F("var", "Nome", "text"), new F("value", "Valor", "text") }),
        new Def("add", "➕ Somar na variável", "#00838F", new[] { new F("var", "Nome", "text"), new F("value", "Quanto", "num") }),
        new Def("if", "❓ Se variável…", "#00838F", new[] { new F("var", "Nome", "text"), new F("op", "Operador", "op"), new F("value", "Valor", "text"), new F("scene", "então ir para", "scene") }),
        new Def("end", "🏁 Fim do jogo", "#37474F", new[] { new F("text", "Mensagem final", "text") }),
        new Def("note", "💭 Comentário", "#546E7A", new[] { new F("text", "Anotação (não aparece no jogo)", "long") }),
    };

    public static Def Get(string t) => All.FirstOrDefault(d => d.Type == t) ?? All[0];

    public static Block New(string type)
    {
        var b = new Block { Type = type };
        switch (type)
        {
            case "show": b.A["pos"] = "center"; break;
            case "hide": b.A["pos"] = "all"; break;
            case "wait": b.A["sec"] = "1"; break;
            case "if": b.A["op"] = "=="; break;
        }
        return b;
    }
}
