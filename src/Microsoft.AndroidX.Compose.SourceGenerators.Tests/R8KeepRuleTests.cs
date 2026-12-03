using Xunit;

namespace AndroidX.Compose.SourceGenerators.Tests;

public class R8KeepRuleTests
{
    [Theory]
    [InlineData("foo", "()V", "void foo()")]
    [InlineData("<init>", "(F)V", "<init>(float)")]
    [InlineData("darkColorScheme-_VG5OTI$default", "(JJIILjava/lang/Object;)Landroidx/compose/material3/ColorScheme;",
        "androidx.compose.material3.ColorScheme darkColorScheme-_VG5OTI$default(long, long, int, int, java.lang.Object)")]
    [InlineData("rememberSaveable", "([Ljava/lang/Object;[[ILandroidx/compose/runtime/Composer;I)Ljava/lang/Object;",
        "java.lang.Object rememberSaveable(java.lang.Object[], int[][], androidx.compose.runtime.Composer, int)")]
    [InlineData("pick", "(ZBCSD)Landroidx/compose/ui/Alignment$Vertical;",
        "androidx.compose.ui.Alignment$Vertical pick(boolean, byte, char, short, double)")]
    public void FormatsMemberSpec(string name, string signature, string expected)
    {
        Assert.True(R8KeepRule.TryFormatMethod(name, signature, out var member));
        Assert.Equal(expected, member);
    }

    [Theory]
    [InlineData("")]
    [InlineData("V")]
    [InlineData("(I")]
    [InlineData("(Lfoo)V")]
    [InlineData("(I)VX")]
    [InlineData("(Q)V")]
    public void RejectsMalformedSignature(string signature) =>
        Assert.False(R8KeepRule.TryFormatMethod("m", signature, out _));

    [Fact]
    public void AppendsOneRuleLine()
    {
        var sb = new System.Text.StringBuilder();
        R8KeepRule.AppendMethod(sb, "androidx/compose/foundation/layout/SizeKt", "fillMaxSize", "(Landroidx/compose/ui/Modifier;F)Landroidx/compose/ui/Modifier;");
        R8KeepRule.AppendField(sb, "androidx/compose/ui/Modifier", "Companion", "Landroidx/compose/ui/Modifier$Companion;");
        Assert.Equal(
            "// r8-keep: -keep class androidx.compose.foundation.layout.SizeKt { androidx.compose.ui.Modifier fillMaxSize(androidx.compose.ui.Modifier, float); }\n" +
            "// r8-keep: -keep class androidx.compose.ui.Modifier { androidx.compose.ui.Modifier$Companion Companion; }\n",
            sb.ToString().Replace("\r\n", "\n"));
    }
}
