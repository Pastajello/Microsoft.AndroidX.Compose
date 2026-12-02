#if ANDROID
using Microsoft.Maui.LifecycleEvents;
#endif

namespace Microsoft.AndroidX.Compose.Maui.Hosting;

/// <summary>
/// <see cref="MauiAppBuilder"/> extension that opts a .NET MAUI app in to
/// Material 3 Expressive on Android.
/// </summary>
public static class Material3ExpressiveExtensions
{
    /// <summary>
    /// On Android, renders the app through the Jetpack Compose backend with
    /// the Material 3 Expressive theme and components. On every other
    /// platform this is a no-op, so the same call works in a multi-platform
    /// <c>MauiProgram</c> without <c>#if</c>. Call it after
    /// <c>UseMauiApp&lt;TApp&gt;()</c>.
    /// </summary>
    /// <example>
    /// <code>
    /// var builder = MauiApp.CreateBuilder()
    ///     .UseMauiApp&lt;App&gt;()
    ///     .UseMaterial3Expressive();
    /// </code>
    /// </example>
    /// <param name="builder">The app builder.</param>
    /// <param name="configure">Optional callback to adjust <see cref="Material3ExpressiveOptions"/>.</param>
    public static MauiAppBuilder UseMaterial3Expressive(
        this MauiAppBuilder builder,
        Action<Material3ExpressiveOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = new Material3ExpressiveOptions();
        configure?.Invoke(options);
        Material3Expressive.Options = options;

#if ANDROID
        builder.UseAndroidXCompose(compose => Material3Expressive.Apply(options, compose));
        builder.ConfigureMauiHandlers(handlers =>
        {
            handlers.AddHandler<Expressive.ButtonGroup, Expressive.ButtonGroupHandler>();
            handlers.AddHandler<Expressive.SplitButton, Expressive.SplitButtonHandler>();
            handlers.AddHandler<Expressive.FloatingToolbar, Expressive.FloatingToolbarHandler>();
            handlers.AddHandler<Expressive.FabMenu, Expressive.FabMenuHandler>();
            handlers.AddHandler<Expressive.LoadingIndicator, Expressive.LoadingIndicatorHandler>();
            handlers.AddHandler<Expressive.WavyProgressIndicator, Expressive.WavyProgressIndicatorHandler>();
        });
        InstallButtonSizeHook();
        InstallShapeHook();
        InstallRenderingHook();
        // After UseAndroidXCompose's own OnApplicationCreate (which publishes
        // the M3* color resources): the app's XAML resources exist by now.
        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android =>
            android.OnApplicationCreate(_ =>
            {
                if (options.UseSchemeColorsInStyles && Application.Current is { } app)
                    MaterialStyles.Apply(app.Resources);
            })));
#endif

        return builder;
    }

#if ANDROID
    static bool s_buttonSizeHookInstalled;

    /// <summary>
    /// Lets the Compose ButtonHandler read <c>ExpressiveButton.Size</c> and
    /// re-render when it changes.
    /// </summary>
    static void InstallButtonSizeHook()
    {
        ExpressiveButtonHooks.ContainerHeight = static button =>
            button is BindableObject bindable
                ? Expressive.ExpressiveButton.ContainerHeight(Expressive.ExpressiveButton.GetSize(bindable))
                : null;
        if (s_buttonSizeHookInstalled)
            return;
        s_buttonSizeHookInstalled = true;
        Handlers.ButtonHandler.Mapper.AppendToMapping(
            Expressive.ExpressiveButton.SizeProperty.PropertyName,
            static (handler, _) => ((IComposeHandler)handler).BumpViewPropertiesVersion());
    }

    static bool s_renderingHookInstalled;

    /// <summary>
    /// Lets the Compose Button / ProgressBar / ActivityIndicator handlers read
    /// <c>ExpressiveRendering.IsEnabled</c> and re-render when it changes.
    /// </summary>
    static void InstallRenderingHook()
    {
        ExpressiveComponentHooks.Override = static view =>
            view is BindableObject bindable ? Expressive.ExpressiveRendering.GetIsEnabled(bindable) : null;
        if (s_renderingHookInstalled)
            return;
        s_renderingHookInstalled = true;
        var key = Expressive.ExpressiveRendering.IsEnabledProperty.PropertyName;
        Handlers.ButtonHandler.Mapper.AppendToMapping(key, static (handler, _) => ((IComposeHandler)handler).BumpViewPropertiesVersion());
        Handlers.ProgressBarHandler.Mapper.AppendToMapping(key, static (handler, _) => ((IComposeHandler)handler).BumpViewPropertiesVersion());
        Handlers.ActivityIndicatorHandler.Mapper.AppendToMapping(key, static (handler, _) => ((IComposeHandler)handler).BumpViewPropertiesVersion());
    }

    static bool s_shapeHookInstalled;

    /// <summary>
    /// Lets the Compose ImageHandler read <c>ExpressiveShape.Shape</c> and
    /// re-render when it changes.
    /// </summary>
    static void InstallShapeHook()
    {
        ExpressiveShapeHooks.ShapeName = static view =>
            view is BindableObject bindable && Expressive.ExpressiveShape.GetShape(bindable) is var shape
                && shape != Expressive.MaterialShape.None
                ? shape.ToString()
                : null;
        if (s_shapeHookInstalled)
            return;
        s_shapeHookInstalled = true;
        Handlers.ImageHandler.Mapper.AppendToMapping(
            Expressive.ExpressiveShape.ShapeProperty.PropertyName,
            static (handler, _) => ((IComposeHandler)handler).BumpViewPropertiesVersion());
    }
#endif
}

/// <summary>Runtime access to the Material 3 Expressive options.</summary>
public static class Material3Expressive
{
    /// <summary>
    /// The options passed to <see cref="Material3ExpressiveExtensions.UseMaterial3Expressive"/>,
    /// or <see langword="null"/> before it ran.
    /// </summary>
    public static Material3ExpressiveOptions? Options { get; internal set; }

    /// <summary>
    /// Change the options while the app runs. On Android, Compose-backed
    /// pages pick up motion and color changes immediately (component
    /// switches such as <see cref="Material3ExpressiveOptions.ExpressiveComponents"/>
    /// apply to controls rendered afterwards). On other platforms only the
    /// stored options change.
    /// </summary>
    /// <param name="change">Callback that mutates the options.</param>
    public static void Configure(Action<Material3ExpressiveOptions> change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var options = Options ?? throw new InvalidOperationException(
            "Call UseMaterial3Expressive() on the MauiAppBuilder before Material3Expressive.Configure().");
        change(options);
#if ANDROID
        IPlatformApplication.Current?.Services.GetService<ComposeOptions>()?.Update(compose => Apply(options, compose));
#endif
    }

#if ANDROID
    internal static void Apply(Material3ExpressiveOptions options, ComposeOptions compose)
    {
        compose.MotionScheme = options.ExpressiveMotion
            ? global::AndroidX.Compose.MaterialMotionScheme.Expressive
            : global::AndroidX.Compose.MaterialMotionScheme.Standard;
        compose.UseExpressiveComponents = options.ExpressiveComponents;
        compose.DynamicColor = options.DynamicColor;
        compose.SeedColor = options.SeedColor;
        compose.UseApplicationPrimaryAsSeed = options.UseAppPrimaryColor;
        compose.ColorStyle = (ComposeColorStyle)(int)options.ColorStyle;
        compose.PublishColorResources = true;
    }
#endif
}
