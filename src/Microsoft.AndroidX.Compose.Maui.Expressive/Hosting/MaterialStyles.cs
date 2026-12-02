#if ANDROID
namespace Microsoft.AndroidX.Compose.Maui.Hosting;

/// <summary>
/// Makes the app's implicit styles follow the Material 3 color scheme on
/// Android: removes the explicit colors the MAUI template pins on controls
/// and page chrome (they win over the scheme), and colors Shell from the
/// published <c>M3*</c> resources.
/// </summary>
internal static class MaterialStyles
{
    // Color properties of the template's control styles. Disabled-state
    // colors inside visual state groups are kept.
    static readonly HashSet<string> s_colorProperties =
    [
        "BackgroundColor", "Background", "TextColor", "Color", "ProgressColor",
        "MinimumTrackColor", "MaximumTrackColor", "ThumbColor", "OnColor",
        "BarBackgroundColor", "BarBackground", "BarTextColor", "IconColor",
        "SelectedTabColor", "UnselectedTabColor",
    ];

    static readonly Type[] s_themed =
    [
        typeof(Button), typeof(ActivityIndicator), typeof(ProgressBar),
        typeof(Slider), typeof(Switch), typeof(CheckBox),
        typeof(Page), typeof(NavigationPage), typeof(TabbedPage),
    ];

    /// <summary>Shell appearance → Material 3 role (M3 top app bar and navigation bar).</summary>
    static readonly (BindableProperty Property, string Role)[] s_shell =
    [
        (Shell.BackgroundColorProperty,        "M3Surface"),
        (Shell.ForegroundColorProperty,        "M3OnSurfaceVariant"),
        (Shell.TitleColorProperty,             "M3OnSurface"),
        (Shell.DisabledColorProperty,          "M3OutlineVariant"),
        (Shell.UnselectedColorProperty,        "M3OnSurfaceVariant"),
        (Shell.TabBarBackgroundColorProperty,  "M3SurfaceContainer"),
        (Shell.TabBarForegroundColorProperty,  "M3OnSecondaryContainer"),
        (Shell.TabBarTitleColorProperty,       "M3OnSurface"),
        (Shell.TabBarUnselectedColorProperty,  "M3OnSurfaceVariant"),
        (Shell.TabBarDisabledColorProperty,    "M3OutlineVariant"),
        (Shell.FlyoutBackgroundColorProperty,  "M3SurfaceContainerLow"),
    ];

    internal static void Apply(ResourceDictionary resources)
    {
        ArgumentNullException.ThrowIfNull(resources);
        foreach (var type in s_themed)
        {
            if (resources.TryGetValue(type.FullName!, out var value) && value is Style style)
                resources[type.FullName!] = WithoutColors(style, type);
        }

        var shell = new Style(typeof(Shell)) { ApplyToDerivedTypes = true };
        var shellColors = s_shell.Select(entry => entry.Property).ToHashSet();
        if (resources.TryGetValue(typeof(Shell).FullName!, out var existing) && existing is Style template)
        {
            foreach (var setter in template.Setters)
            {
                if (!shellColors.Contains(setter.Property))
                    shell.Setters.Add(Copy(setter));
            }
        }
        foreach (var (property, role) in s_shell)
            shell.Setters.Add(new Setter { Property = property, Value = new Microsoft.Maui.Controls.Internals.DynamicResource(role) });
        resources[typeof(Shell).FullName!] = shell;
    }

    static Style WithoutColors(Style style, Type type)
    {
        var copy = new Style(type) { ApplyToDerivedTypes = style.ApplyToDerivedTypes, BasedOn = style.BasedOn };
        foreach (var setter in style.Setters)
        {
            if (!s_colorProperties.Contains(setter.Property.PropertyName))
                copy.Setters.Add(Copy(setter));
        }
        foreach (var trigger in style.Triggers)
            copy.Triggers.Add(trigger);
        foreach (var behavior in style.Behaviors)
            copy.Behaviors.Add(behavior);
        return copy;
    }

    static Setter Copy(Setter setter) =>
        new() { Property = setter.Property, Value = setter.Value, TargetName = setter.TargetName };
}
#endif
