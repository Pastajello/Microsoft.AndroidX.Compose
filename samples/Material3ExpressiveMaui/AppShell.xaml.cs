namespace Material3ExpressiveMaui;

/// <summary>
/// Single-page Shell. Shell chrome stays on the stock MAUI handlers on every
/// platform, so the title bar and system-bar insets match the template.
/// </summary>
public partial class AppShell : Shell
{
    /// <summary>Construct the shell.</summary>
    public AppShell()
    {
        InitializeComponent();
    }
}
