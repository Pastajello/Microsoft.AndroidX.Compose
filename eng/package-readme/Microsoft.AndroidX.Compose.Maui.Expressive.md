# Pastajello.AndroidX.Compose.Maui.Expressive

**Material 3 Expressive** for .NET MAUI with one line:

```csharp
builder
    .UseMauiApp<App>()
    .UseMaterial3Expressive();
```

- **Android:** pages render through Jetpack Compose with the Material 3
  Expressive theme and components (Material3 1.5.0). `Button` morphs its shape
  while pressed, `ProgressBar` is the wavy indicator, `ActivityIndicator` the
  morphing `LoadingIndicator`, and the color scheme is generated from your
  `Primary` color (also applied to `Shell`).
- **iOS, Mac Catalyst, Windows:** the call does nothing; the same XAML uses the
  stock MAUI handlers and the Expressive controls render fallbacks.

Expressive controls for XAML
(`xmlns:m3="clr-namespace:Microsoft.AndroidX.Compose.Maui.Expressive;assembly=Microsoft.AndroidX.Compose.Maui.Expressive"`):
`ButtonGroup`, `SplitButton`, `FloatingToolbar`, `FabMenu`, `LoadingIndicator`,
`WavyProgressIndicator`, plus the `ExpressiveButton.Size`, `ExpressiveShape.Shape`
and `ExpressiveRendering.IsEnabled` attached properties. The `M3*` color
resources (`{DynamicResource M3Surface}`, ...) follow the scheme.

- Targets: `net10.0-android` and `net10.0`; .NET MAUI 10.0.20 or later.
- Fork of [jonathanpeppers/Microsoft.AndroidX.Compose](https://github.com/jonathanpeppers/Microsoft.AndroidX.Compose).

Sample, options and docs:
https://github.com/Pastajello/Microsoft.AndroidX.Compose/tree/main/samples/Material3ExpressiveMaui
