using Android.App;
using Android.Runtime;

namespace MauiBench;

/// <summary>Android application hosting the MAUI runtime.</summary>
[Application]
public class MainApplication : MauiApplication
{
    /// <inheritdoc/>
    public MainApplication(IntPtr handle, JniHandleOwnership ownership)
        : base(handle, ownership)
    {
    }

    /// <inheritdoc/>
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
