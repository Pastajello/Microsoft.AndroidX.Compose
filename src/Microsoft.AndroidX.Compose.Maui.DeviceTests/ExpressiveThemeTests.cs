using Microsoft.AndroidX.Compose.Maui.Hosting;
using Microsoft.AndroidX.Compose.Maui.Platform;

namespace Microsoft.AndroidX.Compose.Maui.DeviceTests;

/// <summary>
/// Seeded Material 3 color schemes (Material Components color utilities via
/// JNI) build for every style in light and dark, and differ by style.
/// </summary>
[TestClass]
public class ExpressiveThemeTests
{
    [TestMethod]
    public void SeededScheme_BuildsForEveryStyleAndMode()
    {
        var seed = Color.FromArgb("#512BD4");
        var primaries = new HashSet<long>();
        foreach (var style in Enum.GetValues<ComposeColorStyle>())
        {
            foreach (var dark in new[] { false, true })
            {
                var scheme = ComposeThemeFactory.SeededScheme(seed, dark, style);
                Assert.IsNotNull(scheme, $"{style} dark={dark} produced no scheme.");
                primaries.Add(scheme.Primary);
                Assert.AreNotEqual(scheme.Primary, scheme.OnPrimary, $"{style} dark={dark}: primary equals onPrimary.");
            }
        }
        // Light/dark x 4 styles: the palettes are not all the same color.
        Assert.IsTrue(primaries.Count >= 4, $"Expected distinct primaries across styles, got {primaries.Count}.");
    }

    [TestMethod]
    public void SeededScheme_IsCachedPerSeedModeAndStyle()
    {
        var seed = Color.FromArgb("#006874");
        var first = ComposeThemeFactory.SeededScheme(seed, false, ComposeColorStyle.TonalSpot);
        var second = ComposeThemeFactory.SeededScheme(seed, false, ComposeColorStyle.TonalSpot);
        Assert.AreSame(first, second);
    }
}
