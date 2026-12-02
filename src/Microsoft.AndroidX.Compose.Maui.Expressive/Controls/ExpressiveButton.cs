namespace Microsoft.AndroidX.Compose.Maui.Expressive;

/// <summary>Material 3 Expressive button sizes.</summary>
public enum ExpressiveButtonSize
{
    /// <summary>The control's normal size.</summary>
    Default = 0,

    /// <summary>32 dp tall.</summary>
    ExtraSmall,

    /// <summary>40 dp tall (the standard button height).</summary>
    Small,

    /// <summary>56 dp tall.</summary>
    Medium,

    /// <summary>96 dp tall.</summary>
    Large,

    /// <summary>136 dp tall.</summary>
    ExtraLarge,
}

/// <summary>
/// Attached properties for <see cref="Button"/>. On Android with
/// <c>UseMaterial3Expressive()</c>, <see cref="SizeProperty"/> applies the
/// Material 3 Expressive size: height, padding, label size and shapes
/// (including the pressed morph) scaled for that size. Other platforms set
/// the button's height, corner radius, padding and font size to match.
/// </summary>
/// <example>
/// <code>
/// &lt;Button Text="Large" m3:ExpressiveButton.Size="Large" /&gt;
/// </code>
/// </example>
public static class ExpressiveButton
{
    /// <summary>Attached property for the Expressive button size.</summary>
    public static readonly BindableProperty SizeProperty = BindableProperty.CreateAttached(
        "Size", typeof(ExpressiveButtonSize), typeof(ExpressiveButton), ExpressiveButtonSize.Default,
        propertyChanged: OnSizeChanged);

    /// <summary>Gets the Expressive size of <paramref name="button"/>.</summary>
    public static ExpressiveButtonSize GetSize(BindableObject button) =>
        (ExpressiveButtonSize)button.GetValue(SizeProperty);

    /// <summary>Sets the Expressive size of <paramref name="button"/>.</summary>
    public static void SetSize(BindableObject button, ExpressiveButtonSize value) =>
        button.SetValue(SizeProperty, value);

    /// <summary>Container height in dp for <paramref name="size"/>, or <see langword="null"/> for the default.</summary>
    public static float? ContainerHeight(ExpressiveButtonSize size) => size switch
    {
        ExpressiveButtonSize.ExtraSmall => 32f,
        ExpressiveButtonSize.Small      => 40f,
        ExpressiveButtonSize.Medium     => 56f,
        ExpressiveButtonSize.Large      => 96f,
        ExpressiveButtonSize.ExtraLarge => 136f,
        _                               => null,
    };

    static void OnSizeChanged(BindableObject bindable, object oldValue, object newValue)
    {
#if !ANDROID
        // Android renders the size in the Compose button handler; elsewhere
        // approximate it with the stock button's properties.
        if (bindable is not Button button || ContainerHeight((ExpressiveButtonSize)newValue) is not { } height)
            return;
        button.HeightRequest = height;
        button.CornerRadius = (int)(height / 2);
        button.FontSize = height switch { <= 40f => 14, <= 56f => 16, <= 96f => 24, _ => 32 };
        var horizontal = height switch { <= 32f => 12, <= 40f => 16, <= 56f => 24, <= 96f => 48, _ => 64 };
        button.Padding = new Thickness(horizontal, 0);
#endif
    }
}
