namespace Microsoft.AndroidX.Compose.Maui.Expressive;

/// <summary>
/// Material 3 Expressive loading indicator. On Android with
/// <c>UseMaterial3Expressive()</c> it renders the morphing LoadingIndicator:
/// indeterminate while <see cref="Progress"/> is negative (the default), or
/// determinate, and optionally on a filled container
/// (<see cref="IsContained"/>). Other platforms show an
/// <c>ActivityIndicator</c> (indeterminate) or a <c>ProgressBar</c>.
/// </summary>
/// <example>
/// <code>
/// &lt;m3:LoadingIndicator IsContained="True" /&gt;
/// &lt;m3:LoadingIndicator Progress="{Binding Download}" /&gt;
/// </code>
/// </example>
public class LoadingIndicator : ContentView
{
    /// <summary>Bindable property for <see cref="Progress"/>.</summary>
    public static readonly BindableProperty ProgressProperty = BindableProperty.Create(
        nameof(Progress), typeof(double), typeof(LoadingIndicator), -1.0,
        propertyChanged: static (b, _, _) => ((LoadingIndicator)b).RebuildFallback());

    /// <summary>Bindable property for <see cref="IsContained"/>.</summary>
    public static readonly BindableProperty IsContainedProperty = BindableProperty.Create(
        nameof(IsContained), typeof(bool), typeof(LoadingIndicator), false);

    /// <summary>Bindable property for <see cref="IsRunning"/>.</summary>
    public static readonly BindableProperty IsRunningProperty = BindableProperty.Create(
        nameof(IsRunning), typeof(bool), typeof(LoadingIndicator), true,
        propertyChanged: static (b, _, _) => ((LoadingIndicator)b).RebuildFallback());

    /// <summary>Bindable property for <see cref="Color"/>.</summary>
    public static readonly BindableProperty ColorProperty = BindableProperty.Create(
        nameof(Color), typeof(Color), typeof(LoadingIndicator), null,
        propertyChanged: static (b, _, _) => ((LoadingIndicator)b).RebuildFallback());

    /// <summary>Create the control.</summary>
    public LoadingIndicator()
    {
        WidthRequest = 48;
        HeightRequest = 48;
        RebuildFallback();
    }

    /// <summary>Progress in [0, 1]; negative values (the default) mean indeterminate.</summary>
    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    /// <summary>Draw the indicator on a filled container (Android).</summary>
    public bool IsContained
    {
        get => (bool)GetValue(IsContainedProperty);
        set => SetValue(IsContainedProperty, value);
    }

    /// <summary>Whether the indicator is shown. Defaults to <see langword="true"/>.</summary>
    public bool IsRunning
    {
        get => (bool)GetValue(IsRunningProperty);
        set => SetValue(IsRunningProperty, value);
    }

    /// <summary>Indicator color; <see langword="null"/> follows the theme.</summary>
    public Color? Color
    {
        get => (Color?)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    void RebuildFallback()
    {
        if (Progress < 0)
        {
            var spinner = new ActivityIndicator { IsRunning = IsRunning };
            if (Color is not null)
                spinner.Color = Color;
            Content = spinner;
        }
        else
        {
            var bar = new ProgressBar { Progress = Progress, IsVisible = IsRunning, VerticalOptions = LayoutOptions.Center };
            if (Color is not null)
                bar.ProgressColor = Color;
            Content = bar;
        }
    }
}
