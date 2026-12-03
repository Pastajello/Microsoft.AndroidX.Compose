using System.Runtime.CompilerServices;

// Unit tests drive the controls' internal event raisers (the same entry
// points the Android handlers use).
[assembly: InternalsVisibleTo("Microsoft.AndroidX.Compose.Maui.Expressive.Tests")]
// Device tests build the Android handlers directly.
[assembly: InternalsVisibleTo("Microsoft.AndroidX.Compose.Maui.DeviceTests")]
