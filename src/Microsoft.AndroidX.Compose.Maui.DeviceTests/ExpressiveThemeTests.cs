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

    [TestMethod]
    public void ColorResources_PublishEveryRole_AndFollowDarkMode()
    {
        var options = new ComposeOptions { SeedColor = Color.FromArgb("#512BD4") };
        var light = new ResourceDictionary();
        var dark = new ResourceDictionary();
        MaterialColorResources.Publish(light, options, dark: false);
        MaterialColorResources.Publish(dark, options, dark: true);

        foreach (var role in MaterialColorResources.RoleNames)
        {
            Assert.IsTrue(light.TryGetValue("M3" + role, out var value) && value is Color, $"M3{role} missing (light).");
            Assert.IsTrue(dark.ContainsKey("M3" + role), $"M3{role} missing (dark).");
        }
        Assert.IsTrue(light.Count >= 37, $"Expected at least 37 roles, got {light.Count}.");

        var lightSurface = (Color)light["M3Surface"];
        var darkSurface = (Color)dark["M3Surface"];
        Assert.IsTrue(Luminance(lightSurface) > 0.8f, $"Light surface too dark: {lightSurface.ToArgbHex()}.");
        Assert.IsTrue(Luminance(darkSurface) < 0.2f, $"Dark surface too light: {darkSurface.ToArgbHex()}.");
        Assert.AreNotEqual((Color)light["M3Primary"], (Color)light["M3OnPrimary"]);
    }

    static float Luminance(Color c) => 0.2126f * c.Red + 0.7152f * c.Green + 0.0722f * c.Blue;
}
