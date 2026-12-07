namespace MvnStudio;

public static class Theme
{
    public static readonly Color Bg = Color.FromArgb("#0B1B33");
    public static readonly Color Panel = Color.FromArgb("#12294A");
    public static readonly Color Card = Color.FromArgb("#1A3A6B");
    public static readonly Color Accent = Color.FromArgb("#2F80ED");
    public static readonly Color Light = Color.FromArgb("#8EC5FF");
    public static readonly Color Danger = Color.FromArgb("#C0392B");

    public static Button Btn(string text, Action click, Color bg = null)
    {
        var b = new Button { Text = text, BackgroundColor = bg ?? Accent, TextColor = Colors.White, CornerRadius = 10, HeightRequest = 44, FontSize = 13, Padding = new Thickness(10, 0) };
        b.Clicked += (s, e) => click();
        return b;
    }

    public static Button Mini(string text, Action click)
    {
        var b = new Button { Text = text, BackgroundColor = Colors.Transparent, TextColor = Light, WidthRequest = 40, HeightRequest = 40, Padding = 0, FontSize = 15 };
        b.Clicked += (s, e) => click();
        return b;
    }

    public static Label Lbl(string text, double size = 14, Color color = null, bool bold = false) =>
        new Label { Text = text, FontSize = size, TextColor = color ?? Colors.White, FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None };

    public static T At<T>(this Grid g, T view, int col, int row = 0) where T : View
    {
        g.Children.Add(view);
        Grid.SetColumn(view, col);
        Grid.SetRow(view, row);
        return view;
    }
}
