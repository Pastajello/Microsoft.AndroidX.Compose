using System.Reflection;
using Android.Runtime;

namespace Microsoft.AndroidX.Compose.DeviceTests;

/// <summary>
/// Resolves every <c>[ComposeBridge]</c> JNI target (class, method and
/// signature, plus the Kotlin <c>INSTANCE</c> field where used) against the
/// Compose / Material3 code actually packaged in the app. Catches version
/// drift — renamed mangled names, changed parameter lists, moved classes —
/// for every bridge at once, including ones no other test composes.
/// </summary>
[TestClass]
public class ComposeBridgeResolutionTests
{
    [TestMethod]
    public void EveryComposeBridge_ResolvesAgainstPackagedLibraries()
    {
        var assembly = typeof(global::AndroidX.Compose.ComposableNode).Assembly;
        var failures = new List<string>();
        int checkedCount = 0;

        foreach (var type in assembly.GetTypes())
        {
            foreach (var method in type.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                var data = method.CustomAttributes.FirstOrDefault(a => a.AttributeType.Name == "ComposeBridgeAttribute");
                if (data is null)
                    continue;
                string Named(string name) =>
                    data.NamedArguments.FirstOrDefault(a => a.MemberName == name).TypedValue.Value as string ?? "";
                var className = Named("Class");
                var jvmName = Named("JvmName");
                var signature = Named("Signature");
                var instanceField = Named("InstanceField");
                checkedCount++;

                var error = Resolve(className, jvmName, signature, instanceField);
                if (error is not null)
                    failures.Add($"{type.Name}.{method.Name} → {className}.{jvmName}{signature}: {error}");
            }
        }

        Assert.IsTrue(checkedCount > 100, $"Expected the [ComposeBridge] attributes to be present at runtime; found {checkedCount}.");
        Assert.AreEqual(0, failures.Count,
            $"{failures.Count} of {checkedCount} bridges do not resolve:\n" + string.Join("\n", failures));
    }

    static string? Resolve(string className, string jvmName, string signature, string instanceField)
    {
        IntPtr cls;
        try
        {
            cls = JNIEnv.FindClass(className);
        }
        catch (Java.Lang.Throwable e)
        {
            return $"class not found ({e.GetType().Name})";
        }

        try
        {
            if (!string.IsNullOrEmpty(instanceField)
                && !TryResolve(() => JNIEnv.GetStaticFieldID(cls, instanceField, "L" + className + ";")))
                return $"static field {instanceField} not found";

            var name = string.IsNullOrEmpty(jvmName) ? "<init>" : jvmName;
            if (name == "<init>")
                return TryResolve(() => JNIEnv.GetMethodID(cls, name, signature)) ? null : "constructor not found";

            // Static (Kt facades, $default helpers) or instance (INSTANCE
            // objects, receivers): either form proves the target exists.
            return TryResolve(() => JNIEnv.GetStaticMethodID(cls, name, signature))
                || TryResolve(() => JNIEnv.GetMethodID(cls, name, signature))
                ? null
                : "method not found";
        }
        finally
        {
            JNIEnv.DeleteGlobalRef(cls);
        }
    }

    static bool TryResolve(Func<IntPtr> lookup)
    {
        try
        {
            return lookup() != IntPtr.Zero;
        }
        catch (Java.Lang.Throwable)
        {
            return false;
        }
    }
}
