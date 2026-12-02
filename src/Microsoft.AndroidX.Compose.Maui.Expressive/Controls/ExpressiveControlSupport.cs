using System.ComponentModel;
using System.Globalization;

namespace Microsoft.AndroidX.Compose.Maui.Expressive;

/// <summary>
/// Converts a comma-separated string (<c>"Day, Week, Month"</c>) to a list of
/// trimmed items, so item lists can be written as XAML attributes.
/// </summary>
public sealed class StringListTypeConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value is string text
            ? text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList()
            : base.ConvertFrom(context, culture, value);
}

/// <summary>Event data for an item picked from an Expressive control.</summary>
public sealed class ExpressiveItemEventArgs : EventArgs
{
    /// <summary>Create event data.</summary>
    public ExpressiveItemEventArgs(int index, string item)
    {
        Index = index;
        Item = item;
    }

    /// <summary>Zero-based index of the item.</summary>
    public int Index { get; }

    /// <summary>The item text.</summary>
    public string Item { get; }
}

static class ExpressiveControlSupport
{
    /// <summary>Default accent used by the non-Android fallbacks.</summary>
    internal static readonly Color Accent = Color.FromArgb("#512BD4");

    internal static Page? FindPage(Element element)
    {
        for (var current = element.Parent; current is not null; current = current.Parent)
        {
            if (current is Page page)
                return page;
        }
        return null;
    }

    /// <summary>Shows <paramref name="items"/> as an action sheet and returns the picked index, or -1.</summary>
    internal static async Task<int> PickAsync(Element owner, string title, IList<string> items)
    {
        if (items.Count == 0 || FindPage(owner) is not { } page)
            return -1;
        var choice = await page.DisplayActionSheetAsync(title, "Cancel", null, [.. items]);
        return choice is null ? -1 : items.IndexOf(choice);
    }
}
