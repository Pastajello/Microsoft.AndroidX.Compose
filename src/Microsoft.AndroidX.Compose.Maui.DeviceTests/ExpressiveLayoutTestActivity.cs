using Android.OS;
using Android.Runtime;
using AndroidX.Activity;
using AndroidX.Compose;
using Microsoft.AndroidX.Compose.Maui.Expressive;
using ComposeLabelHandler = Microsoft.AndroidX.Compose.Maui.Handlers.LabelHandler;
using ComposeLayoutHandler = Microsoft.AndroidX.Compose.Maui.Handlers.LayoutHandler;

namespace Microsoft.AndroidX.Compose.Maui.DeviceTests;

/// <summary>
/// Hosts a MAUI <c>VerticalStackLayout</c> with an Expressive <see cref="FabMenu"/>
/// followed by a <c>Label</c> on the Compose backend.
/// </summary>
[global::Android.App.Activity(Theme = "@android:style/Theme.Material.Light.NoActionBar")]
[Register("net/compose/maui/devicetests/ExpressiveLayoutTestActivity")]
public sealed class ExpressiveLayoutTestActivity : ComponentActivity
{
    ServiceProvider? _services;
    ComposeLayoutHandler? _handler;
    Microsoft.Maui.Controls.VerticalStackLayout? _layout;
    global::AndroidX.Compose.UI.Platform.ComposeView? _composeView;

    static TaskCompletionSource<ExpressiveLayoutTestActivity> s_created = NewCreated();

    /// <summary>Completes with the next instance created after <see cref="ResetCreated"/>.</summary>
    internal static Task<ExpressiveLayoutTestActivity> Created => s_created.Task;

    internal static void ResetCreated() => s_created = NewCreated();

    static TaskCompletionSource<ExpressiveLayoutTestActivity> NewCreated() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal FabMenu Menu { get; } = new() { Items = ["Email", "Person", "Settings"] };
    internal Microsoft.Maui.Controls.Label After { get; } = new() { Text = "After the menu" };
    internal TaskCompletionSource Composed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal TaskCompletionSource Destroyed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <inheritdoc/>
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        var services = new ServiceCollection().BuildServiceProvider();
        _services = services;
        var context = new MauiContext(services, this);

        var menuHandler = new FabMenuHandler();
        menuHandler.SetMauiContext(context);
        Menu.Handler = menuHandler;
        var labelHandler = new ComposeLabelHandler();
        labelHandler.SetMauiContext(context);
        After.Handler = labelHandler;

        var layout = new Microsoft.Maui.Controls.VerticalStackLayout { Spacing = 8 };
        layout.Add(Menu);
        layout.Add(After);
        var handler = new ComposeLayoutHandler();
        handler.SetMauiContext(context);
        layout.Handler = handler;
        _layout = layout;
        _handler = handler;

        var composeView = new global::AndroidX.Compose.UI.Platform.ComposeView(this);
        composeView.SetContent(_ => new Composed(Render));
        SetContentView(composeView);
        _composeView = composeView;
        s_created.TrySetResult(this);
    }

    ComposableNode? Render(global::AndroidX.Compose.Runtime.IComposer composer)
    {
        var handler = _handler
            ?? throw new InvalidOperationException("LayoutHandler not set during composition.");
        handler.BuildNode(composer).Render(composer);
        composer.SideEffect(() => Composed.TrySetResult());
        return null;
    }

    /// <inheritdoc/>
    protected override void OnDestroy()
    {
        try
        {
            _composeView?.DisposeComposition();
            _composeView = null;
            Composed.TrySetCanceled();
            if (_layout is { } layout)
                layout.Handler = null;
            Menu.Handler = null;
            After.Handler = null;
            _services?.Dispose();
        }
        finally
        {
            base.OnDestroy();
            Destroyed.TrySetResult();
        }
    }
}
