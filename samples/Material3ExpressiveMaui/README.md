# Material 3 Expressive in a multi-platform .NET MAUI app

One .NET MAUI app for Android and iOS with shared XAML pages. The only
Material 3 Expressive wiring is one line in [`MauiProgram.cs`](MauiProgram.cs):

```csharp
builder
    .UseMauiApp<App>()
    .UseMaterial3Expressive();
```

`UseMaterial3Expressive()` comes from
[`Microsoft.AndroidX.Compose.Maui.Expressive`](../../src/Microsoft.AndroidX.Compose.Maui.Expressive),
which targets `net10.0-android` and `net10.0`:

- **Android:** pages render through Jetpack Compose (the
  `Microsoft.AndroidX.Compose.Maui` backend) with the Material 3 Expressive
  theme and components (Material3 1.5.0).
- **iOS, Mac Catalyst, Windows:** the call does nothing; the same pages use the
  stock MAUI handlers, and the Expressive controls below render fallbacks.

## Colors

By default the full Material 3 color scheme (48 roles, light and dark) is
generated from the app's `Primary` color resource (`Colors.xaml`). Options:

```csharp
.UseMaterial3Expressive(o =>
{
    o.SeedColor = Color.FromArgb("#006874");   // instead of Primary
    o.ColorStyle = Material3ColorStyle.Expressive; // TonalSpot (default), Expressive, Vibrant, Fidelity
    o.DynamicColor = true;                      // Material You wallpaper colors (Android 12+)
})
```

Change them while the app runs (pages recompose immediately):

```csharp
Material3Expressive.Configure(o => o.ColorStyle = Material3ColorStyle.Vibrant);
```

The scheme is also published as application resources — `M3Primary`,
`M3OnPrimary`, `M3Surface`, `M3OnSurface`, `M3SurfaceContainer`, ... (37
roles) — that follow light/dark and `Configure()`:

```xml
<Border Stroke="{DynamicResource M3OutlineVariant}"
        BackgroundColor="{DynamicResource M3SurfaceContainerLow}" />
```

Explicit colors win over the scheme. The MAUI template styles pin `Button`,
`Slider`, `Switch`, `CheckBox`, `ProgressBar`, `ActivityIndicator`, `Page`,
`NavigationPage` and `TabbedPage` to fixed colors, so on Android
`UseMaterial3Expressive()` drops those color setters and colors `Shell`
(title bar, status bar strip, tabs, flyout) from the `M3*` resources. Turn
that off with `o.UseSchemeColorsInStyles = false`. The palette uses Material
Components' color utilities, which Google marks as internal API (they can
change when `Xamarin.Google.Android.Material` is bumped); if they fail, the
baseline Material 3 scheme is used.

## What the showcase page shows

Standard MAUI controls, Expressive on Android:

| XAML | Android | Other platforms |
|---|---|---|
| `ActivityIndicator` | morphing `LoadingIndicator` | stock spinner |
| `ProgressBar` | wavy linear progress indicator | stock bar |
| `Button` | pill shape that morphs while pressed | stock button |
| `<Button m3:ExpressiveButton.Size="Large" />` | Expressive size XS–XL (32–136 dp) with scaled shapes | height, radius, padding, font size |
| `<Image m3:ExpressiveShape.Shape="Cookie9Sided" />` | clipped to one of 35 MaterialShapes | ellipse / rounded rectangle |

Expressive controls (`xmlns:m3="clr-namespace:Microsoft.AndroidX.Compose.Maui.Expressive;assembly=Microsoft.AndroidX.Compose.Maui.Expressive"`):

| XAML | Android | Fallback |
|---|---|---|
| `<m3:ButtonGroup Items="Day, Week, Month" SelectedIndex="1" />` | connected button group | row of buttons |
| `<m3:SplitButton Text="Send" MenuItems="Schedule send, Save draft" />` | split button + dropdown menu | two buttons + action sheet |
| `<m3:FloatingToolbar Items="Edit, Share, Favorite, Delete" />` | floating toolbar with Material icons | rounded bar of text buttons |
| `<m3:FabMenu Items="Email, Person, Settings" />` | FAB menu | "+" button + action sheet |
| `<m3:LoadingIndicator IsContained="True" Progress="0.6" />` | loading indicator: plain/contained, indeterminate/determinate | spinner / progress bar |
| `<m3:WavyProgressIndicator IsCircular="True" />` | wavy indicator: linear/circular, indeterminate/determinate | spinner / progress bar |

Events: `ButtonGroup.SelectionChanged`, `SplitButton.Clicked` /
`MenuItemSelected`, `FloatingToolbar.ItemClicked`, `FabMenu.ItemSelected`.
Item names in the toolbar and FAB menu double as Material icon names on Android.
`FloatingToolbar` centers itself and `FabMenu` aligns to the end, so leave their
`HorizontalOptions` unset. A negative `Progress` (the default) means indeterminate.

Turn the standard-control rendering off with
`o.ExpressiveComponents = false`, or for one control with
`m3:ExpressiveRendering.IsEnabled="False"` (`True` opts a control in when the
option is off). Turn the Expressive spring motion off with
`o.ExpressiveMotion = false`.

The page chrome uses `Shell` (stock handlers, colored from the scheme on
Android). `NavigationPage` works too: on Android it renders as a Compose
Material 3 `TopAppBar`. The button style keeps `CornerRadius="-1"` on Android
so the Expressive pill shape and press morph apply.

## Run

Android (emulator or device):

```bash
dotnet build samples/Material3ExpressiveMaui -f net11.0-android -t:Install
```

iOS simulator:

```bash
dotnet build samples/Material3ExpressiveMaui -f net11.0-ios -p:RuntimeIdentifier=iossimulator-arm64
```

Apps built with the iOS 27 SDK must use the UIKit scene lifecycle, so
`Platforms/iOS` includes a `SceneDelegate` and a scene manifest in `Info.plist`.

## Tests

- `src/Microsoft.AndroidX.Compose.Maui.Expressive.Tests` (`dotnet test`, no
  emulator): control properties, events, fallbacks, options.
- `ExpressiveComponentsTests` in `src/Microsoft.AndroidX.Compose.DeviceTests`:
  every Expressive Compose node composes and recomposes (catches JNI signature
  errors).
- `ExpressiveThemeTests` in `src/Microsoft.AndroidX.Compose.Maui.DeviceTests`:
  seeded color schemes and `M3*` color resources for every style, light and dark.
- `ComposeBridgeResolutionTests` in `src/Microsoft.AndroidX.Compose.DeviceTests`:
  every `[ComposeBridge]` JNI target resolves against the packaged libraries.
