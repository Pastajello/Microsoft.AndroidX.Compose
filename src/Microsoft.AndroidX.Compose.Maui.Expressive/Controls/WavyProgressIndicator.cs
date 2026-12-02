namespace Microsoft.AndroidX.Compose.Maui.Expressive;

/// <summary>
/// Material 3 Expressive wavy progress indicator. On Android with
/// <c>UseMaterial3Expressive()</c> it renders the wavy indicator, linear or
/// circular (<see cref="IsCircular"/>), determinate or indeterminate (negative
/// <see cref="Progress"/>, the default). Other platforms show a
/// <c>ProgressBar</c> (linear, determinate) or an <c>ActivityIndicator</c>.
/// </summary>
/// <remarks>
/// The wave animates continuously until progress reaches 100%, so a visible
/// indicator keeps the screen rendering every frame.
/// </remarks>
/// <example>
/// <code>
/// &lt;m3:WavyProgressIndicator Progress="0.4" IsCircular="True" /&gt;
/// </code>
/// </example>
public class WavyProgressIndicator : ContentView
{
    /// <summary>Bindable property for <see cref="Progress"/>.</summary>
    public static readonly BindableProperty ProgressProperty = BindableProperty.Create(
        nameof(Progress), typeof(double), typeof(WavyProgressIndicator), -1.0,
        propertyChanged: static (b, _, _) => ((WavyProgressIndicator)b).RebuildFallback());

    /// <summary>Bindable property for <see cref="IsCircular"/>.</summary>
    public static readonly BindableProperty IsCircularProperty = BindableProperty.Create(
        nameof(IsCircular), typeof(bool), typeof(WavyProgressIndicator), false,
        propertyChanged: static (b, _, _) => ((WavyProgressIndicator)b).RebuildFallback());

    /// <summary>Bindable property for <see cref="Color"/>.</summary>
    public static readonly BindableProperty ColorProperty = BindableProperty.Create(
        nameof(Color), typeof(Color), typeof(WavyProgressIndicator), null,
        propertyChanged: static (b, _, _) => ((WavyProgressIndicator)b).RebuildFallback());

    /// <summary>Create the control.</summary>
    public WavyProgressIndicator() => RebuildFallback();

    /// <summary>Progress in [0, 1]; negative values (the default) mean indeterminate.</summary>
    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    /// <summary>Circular instead of linear.</summary>
    public bool IsCircular
    {
        get => (bool)GetValue(IsCircularProperty);
        set => SetValue(IsCircularProperty, value);
    }

    /// <summary>Indicator color; <see langword="null"/> follows the theme.</summary>
    public Color? Color
    {
        get => (Color?)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    void RebuildFallback()
    {
        if (!IsCircular && Progress >= 0)
        {
            var bar = new ProgressBar { Progress = Progress, VerticalOptions = LayoutOptions.Center };
            if (Color is not null)
                bar.ProgressColor = Color;
            Content = bar;
            return;
        }
        var spinner = new ActivityIndicator { IsRunning = true, HorizontalOptions = LayoutOptions.Start };
        if (Color is not null)
            spinner.Color = Color;
        Content = spinner;
    }
}
