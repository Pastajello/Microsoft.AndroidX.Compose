using Android.Runtime;
using AndroidX.Activity;
using AndroidX.Compose;
using AndroidX.Compose.Runtime;

namespace Microsoft.AndroidX.Compose.DeviceTests;

/// <summary>
/// Composes every Material 3 Expressive node (Material3 1.5.0 bridges) in
/// one MaterialExpressiveTheme composition, so a wrong JNI signature or
/// $default mask fails the run.
/// </summary>
[Activity(Theme = "@android:style/Theme.Material.Light.NoActionBar")]
[Register("net/compose/devicetests/ExpressiveComponentsTestActivity")]
public class ExpressiveComponentsTestActivity : ComponentActivity
{
    static ExpressiveComponentsTestActivity? s_current;
    static int s_renderCount;
    static int s_lastToggle = -1;

    internal static ExpressiveComponentsTestActivity? Current => Volatile.Read(ref s_current);

    /// <summary>Completed compositions of the whole tree (the marker renders last).</summary>
    internal static int RenderCount => Volatile.Read(ref s_renderCount);

    /// <summary>Toggle observed by the last completed composition (-1 before the first).</summary>
    internal static int LastToggle => Volatile.Read(ref s_lastToggle);

    /// <summary>Flipped by tests to recompose with the opposite state.</summary>
    internal static MutableManagedState<int> Toggle { get; private set; } = new(0);

    internal static void Reset()
    {
        Volatile.Write(ref s_current, null);
        Volatile.Write(ref s_renderCount, 0);
        Volatile.Write(ref s_lastToggle, -1);
        Toggle = new MutableManagedState<int>(0);
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        var toggle = Toggle;
        this.SetContent(_ =>
        {
            int t = toggle.Value;
            bool on = t % 2 == 1;
            float progress = on ? 0.8f : 0.3f;

            var theme = new MaterialTheme { MotionScheme = MaterialMotionScheme.Expressive, UseDynamicColor = false };
            var column = new Column
            {
                new WavyLinearProgressIndicator { Progress = progress },
                new ExpressiveWavyProgress(),
                new ExpressiveWavyProgress { Circular = true },
                new ExpressiveWavyProgress { Circular = true, Progress = progress },
                new LoadingIndicator(),
                new ExpressiveLoadingIndicator { Progress = progress },
                new ExpressiveLoadingIndicator { Contained = true },
                new ExpressiveLoadingIndicator { Contained = true, Progress = progress },
                Button(null),
                Button(96f),
                ConnectedGroup(on),
                new SplitButtonNode
                {
                    Text = "Send",
                    OnClick = static () => { },
                    Checked = on,
                    OnCheckedChange = static _ => { },
                },
                new FloatingToolbarNode
                {
                    new IconButton(onClick: static () => { }) { new Icon(Icons.Filled.Edit, "Edit") },
                    new IconButton(onClick: static () => { }) { new Icon(Icons.Filled.Share, "Share") },
                },
                new FabMenuNode
                {
                    Expanded = on,
                    OnExpandedChange = static _ => { },
                    Items = [(Icons.Filled.Email, "Email"), (Icons.Filled.Person, "Person")],
                    OnItemClick = static _ => { },
                },
                new MaterialShapeProbe(on ? "Heart" : "Cookie9Sided"),
                new RenderMarker(t),
            };
            theme.Add(column);
            return theme;
        });
        Volatile.Write(ref s_current, this);
    }

    static ShapeMorphButton Button(float? height)
    {
        var button = new ShapeMorphButton(static () => { }) { ContainerHeight = height };
        button.Add(new Text(height is null ? "Default" : "Large"));
        return button;
    }

    static Row ConnectedGroup(bool on)
    {
        var row = new Row(horizontalArrangement: Arrangement.SpacedBy(new Dp(2)));
        ConnectedButtonPosition[] positions =
            [ConnectedButtonPosition.Leading, ConnectedButtonPosition.Middle, ConnectedButtonPosition.Trailing];
        for (int i = 0; i < positions.Length; i++)
        {
            var button = new ConnectedToggleButton(on ? i == 2 : i == 0, static _ => { }, positions[i]);
            button.Add(new Text($"Item {i}"));
            row.Add(button);
        }
        return row;
    }

    protected override void OnDestroy()
    {
        if (ReferenceEquals(Current, this))
            Volatile.Write(ref s_current, null);
        base.OnDestroy();
    }

    /// <summary>A box clipped to a MaterialShapes polygon (MaterialShapesKt.toShape bridge).</summary>
    sealed class MaterialShapeProbe(string shapeName) : ComposableNode
    {
        public override void Render(IComposer composer)
        {
            var shape = MaterialShapeLibrary.ToShape(shapeName, composer)
                ?? throw new InvalidOperationException($"Unknown Material shape '{shapeName}'.");
            new Box { Modifier = Modifier.Size(new Dp(48)).Clip(shape).Background(Color.FromRgb(0x67, 0x50, 0xA4)) }
                .Render(composer);
        }
    }

    /// <summary>Renders after every Expressive sibling, recording a completed pass.</summary>
    sealed class RenderMarker(int toggle) : ComposableNode
    {
        public override void Render(IComposer composer)
        {
            Volatile.Write(ref s_lastToggle, toggle);
            Interlocked.Increment(ref s_renderCount);
        }
    }
}
