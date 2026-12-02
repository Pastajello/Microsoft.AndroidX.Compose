using System.ComponentModel;

namespace Microsoft.AndroidX.Compose.Maui.Expressive;

/// <summary>
/// A floating action button that opens a menu of labelled actions. On
/// Android with <c>UseMaterial3Expressive()</c> it renders as the Material 3
/// Expressive FAB menu (the FAB morphs into a close button and the items
/// fan out above it); on other platforms it falls back to a button that
/// opens an action sheet.
/// </summary>
/// <remarks>
/// Item names double as icon names on Android, as in <see cref="FloatingToolbar"/>.
/// The FAB aligns itself to the end of the available width; leave
/// <c>HorizontalOptions</c> unset (see <see cref="FloatingToolbar"/>).
/// </remarks>
/// <example>
/// <code>
/// &lt;m3:FabMenu Items="Email, Person, Settings" ItemSelected="OnFabItem" /&gt;
/// </code>
/// </example>
public class FabMenu : ContentView
{
    /// <summary>Bindable property for <see cref="Items"/>.</summary>
    public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
        nameof(Items), typeof(IList<string>), typeof(FabMenu),
        defaultValueCreator: static _ => new List<string>());

    /// <summary>Bindable property for <see cref="IsExpanded"/>.</summary>
    public static readonly BindableProperty IsExpandedProperty = BindableProperty.Create(
        nameof(IsExpanded), typeof(bool), typeof(FabMenu), false, BindingMode.TwoWay);

    /// <summary>Create the control.</summary>
    public FabMenu()
    {
        var fab = new Button
        {
            Text = "+",
            FontSize = 24,
            CornerRadius = 16,
            WidthRequest = 56,
            HeightRequest = 56,
            HorizontalOptions = LayoutOptions.End,
        };
        fab.Clicked += async (_, _) =>
            SendItemSelected(await ExpressiveControlSupport.PickAsync(this, "Actions", Items));
        Content = fab;
    }

    /// <summary>Menu actions. In XAML: <c>Items="Email, Person"</c>.</summary>
    [TypeConverter(typeof(StringListTypeConverter))]
    public IList<string> Items
    {
        get => (IList<string>)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    /// <summary>Whether the menu is open (Android Expressive rendering only).</summary>
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <summary>Raised when an action is picked.</summary>
    public event EventHandler<ExpressiveItemEventArgs>? ItemSelected;

    internal void SendItemSelected(int index)
    {
        if (index >= 0 && index < Items.Count)
            ItemSelected?.Invoke(this, new ExpressiveItemEventArgs(index, Items[index]));
    }
}
