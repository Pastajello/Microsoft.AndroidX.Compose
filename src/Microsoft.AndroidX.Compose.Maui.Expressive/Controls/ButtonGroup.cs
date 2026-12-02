using System.ComponentModel;

namespace Microsoft.AndroidX.Compose.Maui.Expressive;

/// <summary>
/// Single-select connected button group. On Android with
/// <c>UseMaterial3Expressive()</c> it renders as a Material 3 Expressive
/// connected button group (shapes morph when pressed and selected); on other
/// platforms it falls back to a row of standard buttons.
/// </summary>
/// <example>
/// <code>
/// &lt;m3:ButtonGroup Items="Day, Week, Month" SelectedIndex="{Binding Range}" /&gt;
/// </code>
/// </example>
public class ButtonGroup : ContentView
{
    /// <summary>Bindable property for <see cref="Items"/>.</summary>
    public static readonly BindableProperty ItemsProperty = BindableProperty.Create(
        nameof(Items), typeof(IList<string>), typeof(ButtonGroup),
        defaultValueCreator: static _ => new List<string>(),
        propertyChanged: static (b, _, _) => ((ButtonGroup)b).RebuildFallback());

    /// <summary>Bindable property for <see cref="SelectedIndex"/>.</summary>
    public static readonly BindableProperty SelectedIndexProperty = BindableProperty.Create(
        nameof(SelectedIndex), typeof(int), typeof(ButtonGroup), 0, BindingMode.TwoWay,
        propertyChanged: static (b, oldValue, newValue) =>
        {
            var group = (ButtonGroup)b;
            group.RebuildFallback();
            group.SelectionChanged?.Invoke(group, new ExpressiveSelectionChangedEventArgs((int)oldValue, (int)newValue));
        });

    /// <summary>Create the control.</summary>
    public ButtonGroup() => RebuildFallback();

    /// <summary>Button labels. In XAML: <c>Items="Day, Week, Month"</c>.</summary>
    [TypeConverter(typeof(StringListTypeConverter))]
    public IList<string> Items
    {
        get => (IList<string>)GetValue(ItemsProperty);
        set => SetValue(ItemsProperty, value);
    }

    /// <summary>Index of the selected button.</summary>
    public int SelectedIndex
    {
        get => (int)GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    /// <summary>Raised when <see cref="SelectedIndex"/> changes.</summary>
    public event EventHandler<ExpressiveSelectionChangedEventArgs>? SelectionChanged;

    void RebuildFallback()
    {
        var row = new HorizontalStackLayout { Spacing = 2 };
        for (int i = 0; i < Items.Count; i++)
        {
            var index = i;
            var selected = i == SelectedIndex;
            var button = new Button
            {
                Text = Items[i],
                CornerRadius = 18,
                BackgroundColor = selected ? ExpressiveControlSupport.Accent : Colors.Transparent,
                TextColor = selected ? Colors.White : ExpressiveControlSupport.Accent,
                BorderColor = ExpressiveControlSupport.Accent,
                BorderWidth = 1,
            };
            button.Clicked += (_, _) => SelectedIndex = index;
            row.Children.Add(button);
        }
        Content = row;
    }
}

/// <summary>Event data for <see cref="ButtonGroup.SelectionChanged"/>.</summary>
public sealed class ExpressiveSelectionChangedEventArgs : EventArgs
{
    /// <summary>Create event data.</summary>
    public ExpressiveSelectionChangedEventArgs(int oldIndex, int newIndex)
    {
        OldIndex = oldIndex;
        NewIndex = newIndex;
    }

    /// <summary>Previously selected index.</summary>
    public int OldIndex { get; }

    /// <summary>Newly selected index.</summary>
    public int NewIndex { get; }
}
