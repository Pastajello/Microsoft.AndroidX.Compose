namespace Microsoft.AndroidX.Compose.Maui.Expressive.Tests;

/// <summary>Cross-platform behavior of the Expressive controls (their non-Android fallbacks).</summary>
public class ExpressiveControlsTests
{
    static void Tap(Button button) => ((IButtonController)button).SendClicked();

    static List<Button> FallbackButtons(View content) =>
        content is Border { Content: Layout inner } ? [.. inner.Children.OfType<Button>()]
        : content is Layout layout ? [.. layout.Children.OfType<Button>()]
        : [];

    [Fact]
    public void StringListTypeConverter_SplitsAndTrims()
    {
        var converter = new StringListTypeConverter();

        Assert.True(converter.CanConvertFrom(typeof(string)));
        var items = Assert.IsType<List<string>>(converter.ConvertFrom(" Day, Week ,Month,, "));
        Assert.Equal(["Day", "Week", "Month"], items);
    }

    [Fact]
    public void ButtonGroup_FallbackSelectsTappedItem_AndRaisesSelectionChanged()
    {
        var group = new ButtonGroup { Items = ["Day", "Week", "Month"] };
        ExpressiveSelectionChangedEventArgs? raised = null;
        group.SelectionChanged += (_, e) => raised = e;

        var buttons = FallbackButtons(group.Content);
        Assert.Equal(["Day", "Week", "Month"], buttons.Select(b => b.Text));
        Assert.Equal(0, group.SelectedIndex);

        Tap(buttons[2]);

        Assert.Equal(2, group.SelectedIndex);
        Assert.NotNull(raised);
        Assert.Equal(0, raised.OldIndex);
        Assert.Equal(2, raised.NewIndex);
    }

    [Fact]
    public void SplitButton_PrimaryClick_AndMenuSelectionWithinBounds()
    {
        var split = new SplitButton { Text = "Send", MenuItems = ["Schedule", "Draft"] };
        int clicks = 0;
        var picked = new List<ExpressiveItemEventArgs>();
        split.Clicked += (_, _) => clicks++;
        split.MenuItemSelected += (_, e) => picked.Add(e);

        Tap(FallbackButtons(split.Content)[0]);
        split.SendMenuItemSelected(-1);
        split.SendMenuItemSelected(2);
        split.SendMenuItemSelected(1);

        Assert.Equal(1, clicks);
        var only = Assert.Single(picked);
        Assert.Equal(1, only.Index);
        Assert.Equal("Draft", only.Item);
    }

    [Fact]
    public void FloatingToolbar_FallbackButtonRaisesItemClicked()
    {
        var toolbar = new FloatingToolbar { Items = ["Edit", "Share"] };
        ExpressiveItemEventArgs? clicked = null;
        toolbar.ItemClicked += (_, e) => clicked = e;

        Tap(FallbackButtons(toolbar.Content)[1]);

        Assert.NotNull(clicked);
        Assert.Equal(1, clicked.Index);
        Assert.Equal("Share", clicked.Item);
    }

    [Fact]
    public void FabMenu_IgnoresOutOfRangeSelection()
    {
        var fab = new FabMenu { Items = ["Email"] };
        var picked = new List<string>();
        fab.ItemSelected += (_, e) => picked.Add(e.Item);

        fab.SendItemSelected(-1);
        fab.SendItemSelected(1);
        fab.SendItemSelected(0);

        Assert.Equal(["Email"], picked);
    }

    [Fact]
    public void LoadingIndicator_FallbackFollowsProgress()
    {
        var indicator = new LoadingIndicator();
        Assert.IsType<ActivityIndicator>(indicator.Content);

        indicator.Progress = 0.4;
        var bar = Assert.IsType<ProgressBar>(indicator.Content);
        Assert.Equal(0.4, bar.Progress, 3);

        indicator.Progress = -1;
        Assert.IsType<ActivityIndicator>(indicator.Content);
    }

    [Fact]
    public void WavyProgressIndicator_FallbackUsesBarOnlyForDeterminateLinear()
    {
        var wavy = new WavyProgressIndicator();
        Assert.IsType<ActivityIndicator>(wavy.Content);

        wavy.Progress = 0.5;
        Assert.IsType<ProgressBar>(wavy.Content);

        wavy.IsCircular = true;
        Assert.IsType<ActivityIndicator>(wavy.Content);
    }

    [Theory]
    [InlineData(ExpressiveButtonSize.Default, null)]
    [InlineData(ExpressiveButtonSize.ExtraSmall, 32f)]
    [InlineData(ExpressiveButtonSize.Small, 40f)]
    [InlineData(ExpressiveButtonSize.Medium, 56f)]
    [InlineData(ExpressiveButtonSize.Large, 96f)]
    [InlineData(ExpressiveButtonSize.ExtraLarge, 136f)]
    public void ExpressiveButton_SizeMapsToSpecHeight(ExpressiveButtonSize size, float? height) =>
        Assert.Equal(height, ExpressiveButton.ContainerHeight(size));

    [Fact]
    public void ExpressiveShape_FallbackClipsToApproximation()
    {
        var image = new Image();
        ((IView)image).Arrange(new Rect(0, 0, 80, 60));

        ExpressiveShape.SetShape(image, MaterialShape.Heart);
        var ellipse = Assert.IsType<Microsoft.Maui.Controls.Shapes.EllipseGeometry>(image.Clip);
        Assert.Equal(40, ellipse.RadiusX);
        Assert.Equal(30, ellipse.RadiusY);

        ExpressiveShape.SetShape(image, MaterialShape.Square);
        Assert.IsType<Microsoft.Maui.Controls.Shapes.RoundRectangleGeometry>(image.Clip);

        ExpressiveShape.SetShape(image, MaterialShape.None);
        Assert.Null(image.Clip);
    }

    [Fact]
    public void ExpressiveButton_SizeAppliesFallbackMetrics()
    {
        var button = new Button();

        ExpressiveButton.SetSize(button, ExpressiveButtonSize.Large);

        Assert.Equal(ExpressiveButtonSize.Large, ExpressiveButton.GetSize(button));
        Assert.Equal(96, button.HeightRequest);
        Assert.Equal(48, button.CornerRadius);
        Assert.Equal(24, button.FontSize);
        Assert.Equal(new Thickness(48, 0), button.Padding);
    }

    [Fact]
    public void ExpressiveRendering_DefaultsToUnset_AndRoundTrips()
    {
        var progress = new ProgressBar();
        Assert.Null(ExpressiveRendering.GetIsEnabled(progress));

        ExpressiveRendering.SetIsEnabled(progress, false);
        Assert.False(ExpressiveRendering.GetIsEnabled(progress));

        ExpressiveRendering.SetIsEnabled(progress, null);
        Assert.Null(ExpressiveRendering.GetIsEnabled(progress));
    }
}
