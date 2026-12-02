namespace Material3ExpressiveMaui;

/// <summary>Root application: one window showing <see cref="MainPage"/> in <see cref="AppShell"/>.</summary>
public partial class App : Application
{
    /// <summary>Construct the app and load the merged resource dictionaries.</summary>
    public App()
    {
        InitializeComponent();
#if ANDROID
        UseMaterialThemeColors();
#endif
    }

    /// <inheritdoc/>
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new AppShell());

#if ANDROID
    static readonly HashSet<string> s_colorProperties =
    [
        "BackgroundColor", "TextColor", "Color", "ProgressColor",
        "MinimumTrackColor", "MaximumTrackColor", "ThumbColor", "OnColor",
    ];

    /// <summary>
    /// Explicit colors win over the Material 3 color scheme. The MAUI template
    /// styles pin these controls to the Primary color, so on Android drop the
    /// template's color setters and let the (seeded or dynamic) scheme color them.
    /// Disabled-state colors in the visual state groups are kept.
    /// </summary>
    void UseMaterialThemeColors()
    {
        Type[] themed =
        [
            typeof(Button), typeof(ActivityIndicator), typeof(ProgressBar),
            typeof(Slider), typeof(Switch), typeof(CheckBox),
        ];
        foreach (var type in themed)
        {
            if (!Resources.TryGetValue(type.FullName!, out var value) || value is not Style style)
                continue;
            var copy = new Style(type);
            foreach (var setter in style.Setters)
            {
                if (!s_colorProperties.Contains(setter.Property.PropertyName))
                    copy.Setters.Add(new Setter { Property = setter.Property, Value = setter.Value });
            }
            Resources[type.FullName!] = copy;
        }
    }
#endif
}
