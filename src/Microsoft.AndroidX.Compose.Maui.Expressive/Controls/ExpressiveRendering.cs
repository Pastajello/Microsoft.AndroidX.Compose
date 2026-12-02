namespace Microsoft.AndroidX.Compose.Maui.Expressive;

/// <summary>
/// Per-control switch for the Material 3 Expressive rendering of standard
/// MAUI controls on Android (<c>Button</c> with the shape morph,
/// <c>ProgressBar</c> as the wavy indicator, <c>ActivityIndicator</c> as the
/// LoadingIndicator). Unset follows
/// <see cref="Hosting.Material3ExpressiveOptions.ExpressiveComponents"/>;
/// other platforms ignore it.
/// </summary>
/// <example>
/// <code>
/// &lt;!-- Keep this one a standard Material 3 progress bar --&gt;
/// &lt;ProgressBar Progress="0.4" m3:ExpressiveRendering.IsEnabled="False" /&gt;
/// </code>
/// </example>
public static class ExpressiveRendering
{
    /// <summary>Attached property: <see langword="true"/>, <see langword="false"/> or unset (<see langword="null"/>).</summary>
    public static readonly BindableProperty IsEnabledProperty = BindableProperty.CreateAttached(
        "IsEnabled", typeof(bool?), typeof(ExpressiveRendering), null);

    /// <summary>Gets the per-control setting of <paramref name="view"/>.</summary>
    public static bool? GetIsEnabled(BindableObject view)
    {
        ArgumentNullException.ThrowIfNull(view);
        return (bool?)view.GetValue(IsEnabledProperty);
    }

    /// <summary>Sets the per-control setting of <paramref name="view"/>.</summary>
    public static void SetIsEnabled(BindableObject view, bool? value)
    {
        ArgumentNullException.ThrowIfNull(view);
        view.SetValue(IsEnabledProperty, value);
    }
}
