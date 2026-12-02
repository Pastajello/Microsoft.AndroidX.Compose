using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Microsoft.AndroidX.Compose.Maui.DeviceTests")]

// The Expressive MAUI controls' Android handlers reuse the gesture and
// semantics bridges.
[assembly: InternalsVisibleTo("Microsoft.AndroidX.Compose.Maui.Expressive")]
