using Microsoft.Maui.Controls.Shapes;

namespace MauiBench;

/// <summary>
/// Layout conformance page (scenario <c>layout</c>): small cases built from
/// elements with deterministic geometry (fixed-size BoxViews, Borders,
/// Grids), each element tagged with an AutomationId. scripts/maui-layout-diff.sh
/// dumps the accessibility tree of the Compose and stock variants and
/// compares the elements' bounds, so differences in layout semantics show up
/// as numbers instead of screenshots. Everything fits on one phone screen
/// (accessibility only reports on-screen Compose nodes).
/// </summary>
public static class LayoutCases
{
    /// <summary>Build the page.</summary>
    public static Page Create()
    {
        var root = new VerticalStackLayout { Padding = new Thickness(12, 40, 12, 12), Spacing = 6 };
        // Origin for every comparison. Start-aligned: a fixed-size view in a Fill
        // slot is centered by stock MAUI (case J covers that).
        root.Add(Box("anchor", 12, 12, "#000000", h: LayoutOptions.Start));

        // A. Vertical stack: per-child horizontal alignment.
        root.Add(Section("A",
            new VerticalStackLayout
            {
                AutomationId = "A.stack", BackgroundColor = Colors.LightGray,
                Children =
                {
                    Box("A.start", 40, 12, "#6750A4", h: LayoutOptions.Start),
                    Box("A.center", 40, 12, "#006874", h: LayoutOptions.Center),
                    Box("A.end", 40, 12, "#7D5260", h: LayoutOptions.End),
                },
            }));

        // B. Horizontal stack with fixed height: per-child vertical alignment.
        root.Add(Section("B",
            new HorizontalStackLayout
            {
                AutomationId = "B.stack", HeightRequest = 36, Spacing = 4, BackgroundColor = Colors.LightGray,
                Children =
                {
                    Box("B.top", 20, 10, "#6750A4", v: LayoutOptions.Start),
                    Box("B.middle", 20, 10, "#006874", v: LayoutOptions.Center),
                    Box("B.bottom", 20, 10, "#7D5260", v: LayoutOptions.End),
                },
            }));

        // C. Horizontal stack wider than the screen: MAUI measures children
        //    unconstrained and lets them overflow; they must keep their size.
        root.Add(Section("C",
            new HorizontalStackLayout
            {
                AutomationId = "C.stack", Spacing = 4,
                Children = { Box("C.1", 150, 10, "#6750A4"), Box("C.2", 150, 10, "#006874"), Box("C.3", 150, 10, "#7D5260") },
            }));

        // D. Padding, spacing and margins.
        root.Add(Section("D",
            new VerticalStackLayout
            {
                AutomationId = "D.stack", Padding = 8, Spacing = 6, BackgroundColor = Colors.LightGray,
                Children =
                {
                    Box("D.1", 30, 8, "#6750A4"),
                    Box("D.2", 30, 8, "#006874", margin: new Thickness(10, 4, 0, 4)),
                    Box("D.3", 30, 8, "#7D5260"),
                },
            }));

        // E. IsVisible = false takes no space; Fill stretches.
        root.Add(Section("E",
            new VerticalStackLayout
            {
                AutomationId = "E.stack", Spacing = 4,
                Children =
                {
                    Box("E.1", 30, 8, "#6750A4"),
                    new BoxView { WidthRequest = 30, HeightRequest = 30, IsVisible = false, Color = Colors.Red },
                    Box("E.2", 30, 8, "#006874"),
                    new BoxView { AutomationId = "E.fill", HeightRequest = 8, Color = Color.FromArgb("#7D5260"), HorizontalOptions = LayoutOptions.Fill },
                },
            }));

        // F. Border: padding and stroke around fixed content.
        root.Add(Section("F",
            new HorizontalStackLayout
            {
                Children =
                {
                    new Border
                    {
                        AutomationId = "F.border", Padding = 6, StrokeThickness = 2, Stroke = Colors.Black,
                        StrokeShape = new Rectangle(), Content = Box("F.content", 30, 12, "#6750A4"),
                    },
                },
            }));

        // G. Grid with absolute and star columns (stock Grid in both backends).
        var grid = new Grid
        {
            AutomationId = "G.grid", ColumnSpacing = 4, RowSpacing = 4, HeightRequest = 32,
            ColumnDefinitions = { new(40), new(GridLength.Star), new(new GridLength(2, GridUnitType.Star)) },
            RowDefinitions = { new(GridLength.Star), new(GridLength.Star) },
        };
        grid.Add(Box("G.a", -1, -1, "#6750A4"), 0, 0);
        grid.Add(Box("G.b", -1, -1, "#006874"), 1, 0);
        grid.Add(Box("G.c", -1, -1, "#7D5260"), 2, 1);
        root.Add(Section("G", grid));

        // H. Minimum / maximum size requests.
        root.Add(Section("H",
            new VerticalStackLayout
            {
                Spacing = 4,
                Children =
                {
                    new BoxView { AutomationId = "H.max", HeightRequest = 8, MaximumWidthRequest = 120, Color = Color.FromArgb("#6750A4") },
                    new BoxView { AutomationId = "H.min", HeightRequest = 8, WidthRequest = 10, MinimumWidthRequest = 60, Color = Color.FromArgb("#006874"), HorizontalOptions = LayoutOptions.Start },
                },
            }));

        // I. ContentView with padding around a centered child.
        root.Add(Section("I",
            new ContentView
            {
                AutomationId = "I.view", Padding = 10, BackgroundColor = Colors.LightGray, HeightRequest = 50,
                Content = Box("I.content", 30, 12, "#6750A4", h: LayoutOptions.Center, v: LayoutOptions.Center),
            }));

        // J. Fixed width with the default HorizontalOptions (Fill).
        root.Add(Section("J", Box("J.fill-fixed", 40, 8, "#6750A4")));

        return Scenario.Track(new ContentPage { Title = "Layout", Content = root });
    }

    // Groups one case; the name only documents which case the view belongs to.
    static View Section(string name, View content) => content;

    static BoxView Box(string id, double width, double height, string color,
        LayoutOptions? h = null, LayoutOptions? v = null, Thickness? margin = null)
    {
        var box = new BoxView { AutomationId = id, Color = Color.FromArgb(color) };
        if (width >= 0) box.WidthRequest = width;
        if (height >= 0) box.HeightRequest = height;
        if (h is { } horizontal) box.HorizontalOptions = horizontal;
        if (v is { } vertical) box.VerticalOptions = vertical;
        if (margin is { } m) box.Margin = m;
        return box;
    }
}
