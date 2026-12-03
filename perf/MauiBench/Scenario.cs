

namespace MauiBench;

/// <summary>
/// Benchmark scenarios, selected with <c>am start -e scenario &lt;name&gt;</c>:
/// <list type="bullet">
///   <item><description><c>feed-stack</c>: CollectionView, 1000 rows built from stacks.</description></item>
///   <item><description><c>feed-grid</c>: the same rows built from a Grid.</description></item>
///   <item><description><c>form</c>: ScrollView with 300 mixed controls.</description></item>
///   <item><description><c>nav</c>: NavigationPage push/pop loop (memory and JNI references).</description></item>
///   <item><description><c>layout</c>: layout conformance cases (scripts/maui-layout-diff.sh).</description></item>
/// </list>
/// Each page calls <see cref="ReportFullyDrawn"/> after its first layout, so
/// <c>Fully drawn</c> in logcat marks "content on screen".
/// </summary>
public static class Scenario
{
    /// <summary>Scenario chosen by the launching intent (set by MainActivity).</summary>
    public static string Name { get; set; } = "feed-stack";

    static readonly System.Diagnostics.Stopwatch s_sinceLaunch = System.Diagnostics.Stopwatch.StartNew();

    /// <summary>Create the page for <paramref name="name"/>.</summary>
    public static Page CreatePage(string name) => name switch
    {
        "feed-grid" => Feed(grid: true),
        "form"      => Form(),
        "nav"       => new NavigationPage(NavLoopPage.Create()),
        "layout"    => LayoutCases.Create(),
        _           => Feed(grid: false),
    };

    static Page Feed(bool grid)
    {
        var items = Enumerable.Range(0, 1000)
            .Select(i => new Row($"Item {i}", $"Subtitle for row {i}, a bit longer text", Palette[i % Palette.Length]))
            .ToList();
        var list = new CollectionView
        {
            ItemsSource = items,
            ItemTemplate = new DataTemplate(() => grid ? GridRow() : StackRow()),
        };
        return Track(new ContentPage { Title = grid ? "Feed (Grid)" : "Feed (stacks)", Content = list });
    }

    static View StackRow()
    {
        var swatch = new BoxView { WidthRequest = 48, HeightRequest = 48, CornerRadius = 24 };
        swatch.SetBinding(BoxView.ColorProperty, static (Row r) => r.Color);
        var title = new Label { FontAttributes = FontAttributes.Bold };
        title.SetBinding(Label.TextProperty, static (Row r) => r.Title);
        var subtitle = new Label { FontSize = 13 };
        subtitle.SetBinding(Label.TextProperty, static (Row r) => r.Subtitle);
        return new HorizontalStackLayout
        {
            Padding = new Thickness(16, 8),
            Spacing = 12,
            Children =
            {
                swatch,
                // 190 dp keeps the row inside a 411 dp-wide phone in both backends; wider
                // rows expose an overflow difference (docs/maui-performance.md).
                new VerticalStackLayout { WidthRequest = 190, Children = { title, subtitle } },
                new Button { Text = "Follow", VerticalOptions = LayoutOptions.Center },
            },
        };
    }

    static View GridRow()
    {
        var swatch = new BoxView { WidthRequest = 48, HeightRequest = 48, CornerRadius = 24 };
        swatch.SetBinding(BoxView.ColorProperty, static (Row r) => r.Color);
        var title = new Label { FontAttributes = FontAttributes.Bold };
        title.SetBinding(Label.TextProperty, static (Row r) => r.Title);
        var subtitle = new Label { FontSize = 13 };
        subtitle.SetBinding(Label.TextProperty, static (Row r) => r.Subtitle);
        var grid = new Grid
        {
            Padding = new Thickness(16, 8),
            ColumnSpacing = 12,
            ColumnDefinitions = { new(48), new(GridLength.Star), new(GridLength.Auto) },
            RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto) },
        };
        grid.Add(swatch, 0, 0);
        Grid.SetRowSpan(swatch, 2);
        grid.Add(title, 1, 0);
        grid.Add(subtitle, 1, 1);
        var button = new Button { Text = "Follow", VerticalOptions = LayoutOptions.Center };
        grid.Add(button, 2, 0);
        Grid.SetRowSpan(button, 2);
        return grid;
    }

    static Page Form()
    {
        var stack = new VerticalStackLayout { Padding = 16, Spacing = 8 };
        for (int i = 0; i < 60; i++)
        {
            stack.Add(new Label { Text = $"Section {i}", FontAttributes = FontAttributes.Bold });
            stack.Add(new Entry { Placeholder = $"Field {i}" });
            stack.Add(new Switch { IsToggled = i % 2 == 0 });
            stack.Add(new Slider { Minimum = 0, Maximum = 100, Value = i });
            stack.Add(new Button { Text = $"Action {i}" });
        }
        return Track(new ContentPage { Title = "Form", Content = new ScrollView { Content = stack } });
    }

    /// <summary>Report fully drawn once the page has laid out and drawn a frame.</summary>
    internal static Page Track(Page page)
    {
        bool reported = false;
        page.Loaded += (_, _) =>
        {
            if (reported)
                return;
            reported = true;
            page.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(1), ReportFullyDrawn);
        };
        return page;
    }

    static void ReportFullyDrawn()
    {
        global::Android.Util.Log.Info("MauiBench", $"content shown after {s_sinceLaunch.ElapsedMilliseconds} ms (process clock)");
        Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.ReportFullyDrawn();
    }

    static readonly Color[] Palette =
    [
        Color.FromArgb("#6750A4"), Color.FromArgb("#006874"), Color.FromArgb("#7D5260"),
        Color.FromArgb("#386A20"), Color.FromArgb("#B3261E"), Color.FromArgb("#1E6AB3"),
    ];

    /// <summary>Feed row model.</summary>
    public sealed record Row(string Title, string Subtitle, Color Color);
}
