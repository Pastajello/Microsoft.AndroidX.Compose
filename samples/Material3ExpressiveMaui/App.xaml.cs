namespace Material3ExpressiveMaui;

/// <summary>Root application: one window showing <see cref="MainPage"/> in <see cref="AppShell"/>.</summary>
public partial class App : Application
{
    /// <summary>Construct the app and load the merged resource dictionaries.</summary>
    public App() => InitializeComponent();

    /// <inheritdoc/>
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new AppShell());
}
