using Microsoft.AndroidX.Compose.Maui.Expressive;
using Microsoft.AndroidX.Compose.Maui.Hosting;

namespace Material3ExpressiveMaui;

/// <summary>Material 3 Expressive showcase page, shared by Android and iOS.</summary>
public partial class MainPage : ContentPage
{
    /// <summary>Construct the page.</summary>
    public MainPage()
    {
        InitializeComponent();
        PlatformLabel.Text = DeviceInfo.Platform == DevicePlatform.Android
            ? "Android: rendered by Jetpack Compose with Material 3 Expressive."
            : $"{DeviceInfo.Platform}: stock MAUI handlers and fallback controls.";
#if COMPAT_LIBRARIES
        AddCompatibilitySection();
#endif
    }

#if COMPAT_LIBRARIES
    // Compatibility run only: CommunityToolkit.Maui controls on the Compose
    // page (AvatarView renders as a stock view hosted in the composition,
    // MediaElement embeds ExoPlayer's PlayerView).
    void AddCompatibilitySection()
    {
        PageContent.Insert(3, new Label { Text = "CommunityToolkit.Maui", FontAttributes = FontAttributes.Bold, FontSize = 18 });
        PageContent.Insert(4, new HorizontalStackLayout
        {
            Spacing = 16,
            Children =
            {
                new CommunityToolkit.Maui.Views.AvatarView { Text = "M3", WidthRequest = 56, HeightRequest = 56, CornerRadius = 28 },
                new CommunityToolkit.Maui.Views.MediaElement { WidthRequest = 200, HeightRequest = 112, ShouldShowPlaybackControls = true },
            },
        });
    }
#endif

    void Report(string action) => LastActionLabel.Text = $"Last action: {action}";

    void OnToggleClicked(object? sender, EventArgs e)
    {
        Indicator.IsRunning = !Indicator.IsRunning;
        ToggleButton.Text = Indicator.IsRunning ? "Stop" : "Start";
    }

    void OnSliderChanged(object? sender, ValueChangedEventArgs e)
    {
        SliderLabel.Text = $"progress = {e.NewValue:0}%";
        Progress.Progress = e.NewValue / 100;
        DeterminateLoading.Progress = e.NewValue / 100;
        CircularProgress.Progress = e.NewValue / 100;
    }

    void OnActionClicked(object? sender, EventArgs e) =>
        Report($"{(sender as Button)?.Text} clicked");

    void OnRangeChanged(object? sender, ExpressiveSelectionChangedEventArgs e) =>
        Report($"range = {RangeGroup.Items[e.NewIndex]}");

    void OnPaletteChanged(object? sender, ExpressiveSelectionChangedEventArgs e)
    {
        // Brand: scheme seeded from the app's Primary color (Colors.xaml).
        Material3Expressive.Configure(o =>
        {
            o.DynamicColor = e.NewIndex == 3;
            o.ColorStyle = e.NewIndex switch
            {
                1 => Material3ColorStyle.Expressive,
                2 => Material3ColorStyle.Vibrant,
                _ => Material3ColorStyle.TonalSpot,
            };
        });
        Report($"palette = {PaletteGroup.Items[e.NewIndex]}");
    }

    void OnShapeTapped(object? sender, TappedEventArgs e)
    {
        var shapes = Enum.GetValues<MaterialShape>().Where(s => s != MaterialShape.None).ToArray();
        var next = shapes[(Array.IndexOf(shapes, ExpressiveShape.GetShape(CyclingShape)) + 1) % shapes.Length];
        ExpressiveShape.SetShape(CyclingShape, next);
        Report($"shape = {next}");
    }

    void OnSendClicked(object? sender, EventArgs e) => Report("Send clicked");

    void OnSendMenuItem(object? sender, ExpressiveItemEventArgs e) => Report($"Send menu: {e.Item}");

    void OnToolbarItem(object? sender, ExpressiveItemEventArgs e) => Report($"toolbar: {e.Item}");

    void OnFabItem(object? sender, ExpressiveItemEventArgs e) => Report($"FAB menu: {e.Item}");
}
