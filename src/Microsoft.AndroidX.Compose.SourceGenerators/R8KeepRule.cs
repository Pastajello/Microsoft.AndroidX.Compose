using System.Collections.Generic;
using System.Text;

namespace AndroidX.Compose.SourceGenerators;

/// <summary>
/// R8 / ProGuard keep rules for JVM members the generated code looks up
/// through JNI. R8 can't see JNI calls, so a Kotlin method that only managed
/// code calls is removed from a shrunk APK and its lookup fails with
/// <c>NoSuchMethodError</c>. Generators append one
/// <c>// r8-keep: -keep class …</c> line per looked-up member to the
/// generated source; the library build collects those lines into
/// <c>Microsoft.AndroidX.Compose.Bridges.pro</c>.
/// </summary>
internal static class R8KeepRule
{
    /// <summary>Prefix of a keep-rule line in generated source.</summary>
    public const string Prefix = "// r8-keep: ";

    /// <summary>
    /// Append a keep-rule line for the method <paramref name="name"/> with
    /// JNI <paramref name="signature"/> on <paramref name="jniClass"/>
    /// (internal name, <c>a/b/C$D</c>). <c>&lt;init&gt;</c> keeps a constructor.
    /// </summary>
    public static void AppendMethod(StringBuilder sb, string jniClass, string name, string signature)
    {
        if (TryFormatMethod(name, signature, out var member))
            Append(sb, jniClass, member);
    }

    /// <summary>Append a keep-rule line for the field <paramref name="name"/> of JNI type <paramref name="descriptor"/>.</summary>
    public static void AppendField(StringBuilder sb, string jniClass, string name, string descriptor)
    {
        int i = 0;
        if (TryReadType(descriptor, ref i, out var type) && i == descriptor.Length)
            Append(sb, jniClass, type + " " + name);
    }

    static void Append(StringBuilder sb, string jniClass, string member) =>
        sb.Append(Prefix).Append("-keep class ").Append(jniClass.Replace('/', '.'))
          .Append(" { ").Append(member).AppendLine("; }");

    /// <summary>
    /// Format a ProGuard member spec: <c>returnType name(argTypes)</c>, or
    /// <c>&lt;init&gt;(argTypes)</c> for a constructor.
    /// </summary>
    internal static bool TryFormatMethod(string name, string signature, out string member)
    {
        member = string.Empty;
        if (string.IsNullOrEmpty(signature) || signature[0] != '(')
            return false;
        var args = new List<string>();
        int i = 1;
        while (i < signature.Length && signature[i] != ')')
        {
            if (!TryReadType(signature, ref i, out var arg))
                return false;
            args.Add(arg);
        }
        if (i >= signature.Length)
            return false;
        i++;
        if (!TryReadType(signature, ref i, out var returnType) || i != signature.Length)
            return false;

        var sb = new StringBuilder();
        if (name != "<init>")
            sb.Append(returnType).Append(' ');
        sb.Append(name).Append('(').Append(string.Join(", ", args)).Append(')');
        member = sb.ToString();
        return true;
    }

    static bool TryReadType(string s, ref int i, out string type)
    {
        type = string.Empty;
        int arrayDepth = 0;
        while (i < s.Length && s[i] == '[')
        {
            arrayDepth++;
            i++;
        }
        if (i >= s.Length)
            return false;
        switch (s[i])
        {
            case 'V': type = "void"; i++; break;
            case 'Z': type = "boolean"; i++; break;
            case 'B': type = "byte"; i++; break;
            case 'C': type = "char"; i++; break;
            case 'S': type = "short"; i++; break;
            case 'I': type = "int"; i++; break;
            case 'J': type = "long"; i++; break;
            case 'F': type = "float"; i++; break;
            case 'D': type = "double"; i++; break;
            case 'L':
                int end = s.IndexOf(';', i + 1);
                if (end < 0)
                    return false;
                type = s.Substring(i + 1, end - i - 1).Replace('/', '.');
                i = end + 1;
                break;
            default:
                return false;
        }
        for (int d = 0; d < arrayDepth; d++)
            type += "[]";
        return true;
    }
}
