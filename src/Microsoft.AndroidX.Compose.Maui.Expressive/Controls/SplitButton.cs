using System.ComponentModel;

namespace Microsoft.AndroidX.Compose.Maui.Expressive;

/// <summary>
/// A primary action with a trailing menu toggle. On Android with
/// <c>UseMaterial3Expressive()</c> it renders as a Material 3 Expressive split
/// button with a dropdown menu; on other platforms it falls back to two
/// buttons, the second opening an action sheet.
/// </summary>
/// <example>
/// <code>
/// &lt;m3:SplitButton Text="Send" MenuItems="Schedule, Save draft" Clicked="OnSend" /&gt;
/// </code>
/// </example>
public class SplitButton : ContentView
{
    /// <summary>Bindable property for <see cref="Text"/>.</summary>
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(SplitButton), string.Empty,
        propertyChanged: static (b, _, _) => ((SplitButton)b).RebuildFallback());

    /// <summary>Bindable property for <see cref="MenuItems"/>.</summary>
    public static readonly BindableProperty MenuItemsProperty = BindableProperty.Create(
        nameof(MenuItems), typeof(IList<string>), typeof(SplitButton),
        defaultValueCreator: static _ => new List<string>());

    /// <summary>Create the control.</summary>
    public SplitButton() => RebuildFallback();

    /// <summary>Label of the primary action.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Menu entries shown by the trailing toggle. In XAML: <c>MenuItems="A, B"</c>.</summary>
    [TypeConverter(typeof(StringListTypeConverter))]
    public IList<string> MenuItems
    {
        get => (IList<string>)GetValue(MenuItemsProperty);
        set => SetValue(MenuItemsProperty, value);
    }

    /// <summary>Raised when the primary action is tapped.</summary>
    public event EventHandler? Clicked;

    /// <summary>Raised when a menu entry is picked.</summary>
    public event EventHandler<ExpressiveItemEventArgs>? MenuItemSelected;

    internal void SendClicked() => Clicked?.Invoke(this, EventArgs.Empty);

    internal void SendMenuItemSelected(int index)
    {
        if (index >= 0 && index < MenuItems.Count)
            MenuItemSelected?.Invoke(this, new ExpressiveItemEventArgs(index, MenuItems[index]));
    }

    void RebuildFallback()
    {
        var primary = new Button { Text = Text, CornerRadius = 20 };
        primary.Clicked += (_, _) => SendClicked();
        var more = new Button { Text = "▾", CornerRadius = 20, WidthRequest = 48 };
        more.Clicked += async (_, _) =>
            SendMenuItemSelected(await ExpressiveControlSupport.PickAsync(this, Text, MenuItems));
        Content = new HorizontalStackLayout { Spacing = 2, Children = { primary, more } };
    }
}
