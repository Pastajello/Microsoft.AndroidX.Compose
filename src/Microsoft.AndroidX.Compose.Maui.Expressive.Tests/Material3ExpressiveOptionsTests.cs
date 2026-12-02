using Microsoft.AndroidX.Compose.Maui.Hosting;

namespace Microsoft.AndroidX.Compose.Maui.Expressive.Tests;

/// <summary>Options registration and runtime configuration (no-op rendering on net10.0).</summary>
public class Material3ExpressiveOptionsTests
{
    [Fact]
    public void Defaults_MatchDocumentedValues()
    {
        var options = new Material3ExpressiveOptions();

        Assert.True(options.ExpressiveMotion);
        Assert.True(options.ExpressiveComponents);
        Assert.False(options.DynamicColor);
        Assert.Null(options.SeedColor);
        Assert.True(options.UseAppPrimaryColor);
        Assert.Equal(Material3ColorStyle.TonalSpot, options.ColorStyle);
        Assert.True(options.UseSchemeColorsInStyles);
    }

    [Fact]
    public void UseMaterial3Expressive_StoresOptions_AndConfigureMutatesThem()
    {
        var builder = MauiApp.CreateBuilder();

        var returned = builder.UseMaterial3Expressive(o => o.ColorStyle = Material3ColorStyle.Vibrant);
        Assert.Same(builder, returned);

        var options = Assert.IsType<Material3ExpressiveOptions>(Material3Expressive.Options);
        Assert.Equal(Material3ColorStyle.Vibrant, options.ColorStyle);

        Material3Expressive.Configure(o => o.DynamicColor = true);
        Assert.True(Material3Expressive.Options!.DynamicColor);
    }

    [Fact]
    public void UseMaterial3Expressive_RejectsNullBuilder() =>
        Assert.Throws<ArgumentNullException>(() => Material3ExpressiveExtensions.UseMaterial3Expressive(null!));
}
