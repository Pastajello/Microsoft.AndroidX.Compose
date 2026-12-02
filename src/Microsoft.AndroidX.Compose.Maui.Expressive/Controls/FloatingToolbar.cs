using System.ComponentModel;
using Microsoft.Maui.Controls.Shapes;

namespace Microsoft.AndroidX.Compose.Maui.Expressive;

/// <summary>
/// A pill-shaped toolbar of icon actions. On Android with
/// <c>UseMaterial3Expressive()</c> it renders as the Material 3 Expressive
/// horizontal floating toolbar with Material icons; on other platforms it
/// falls back to a rounded bar of text buttons.
/// </summary>
/// <remarks>
/// <para>Item names double as icon names on Android (<c>Edit</c>, <c>Share</c>,
/// <c>Favorite</c>, <c>Delete</c>, <c>Search</c>, <c>Settings</c>, ...);
/// unknown names use a generic icon.</para>
/// <para>The toolbar centers itself in the available width; leave
/// <c>HorizontalOptions</c> unset. The Compose backend's stack layouts apply
/// one cross-axis alignment to all children, so a centered child would
/// center its siblings too.</para>
/// </remarks>
/// <example>
/// <code>
/// &lt;m3:FloatingToolbar Items="Edit, Share, Favorite, Delete" ItemClicked="OnTool" /&gt;
/// </code>
/// </example>
public class FloatingToolbar : ContentView
{
    /// <summary>Bindable property for <see cref="Items"/>.</summary>
    public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
        nameof(Items), typeof(IList<string>), typeof(FloatingToolbar),
        defaultValueCreator: static _ => new List<string>(),
        propertyChanged: static (b, _, _) => ((FloatingToolbar)b).RebuildFallback());

    /// <summary>Create the control.</summary>
    public FloatingToolbar() => RebuildFallback();

    /// <summary>Toolbar actions. In XAML: <c>Items="Edit, Share"</c>.</summary>
    [TypeConverter(typeof(StringListTypeConverter))]
    public IList<string> Items
    {
        get => (IList<string>)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    /// <summary>Raised when an action is tapped.</summary>
    public event EventHandler<ExpressiveItemEventArgs>? ItemClicked;

    internal void SendItemClicked(int index)
    {
        if (index >= 0 && index < Items.Count)
            ItemClicked?.Invoke(this, new ExpressiveItemEventArgs(index, Items[index]));
    }

    void RebuildFallback()
    {
        var row = new HorizontalStackLayout { Spacing = 4 };
        for (int i = 0; i < Items.Count; i++)
        {
            var index = i;
            var button = new Button
            {
                Text = Items[i],
                BackgroundColor = Colors.Transparent,
                TextColor = ExpressiveControlSupport.Accent,
            };
            button.Clicked += (_, _) => SendItemClicked(index);
            row.Children.Add(button);
        }
        Content = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 28 },
            Stroke = Colors.Transparent,
            BackgroundColor = Color.FromArgb("#EADDFF"),
            Padding = new Thickness(8, 4),
            HorizontalOptions = LayoutOptions.Center,
            Content = row,
        };
    }
}
