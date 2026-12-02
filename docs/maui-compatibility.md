# .NET MAUI compatibility

What `Pastajello.AndroidX.Compose.Maui` and
`Pastajello.AndroidX.Compose.Maui.Expressive` were tested with, and the known
limits. The packages are built against .NET MAUI **10.0.20** (their minimum,
`ComposeMauiControlsVersion` in `Directory.Build.targets`) and
`net10.0-android`; apps on `net10.0-android` or `net11.0-android` consume them.

## Tested

Android emulator (Pixel 8, API 37), `samples/Material3ExpressiveMaui`: launch,
Shell and NavigationPage root, scrolling, images from resources and from
`FontImageSource`, Switch/CheckBox toggles, accessibility tree dumps
(`uiautomator dump`, which exercises MAUI's semantic node info), no crashes.

| .NET MAUI | How | Result |
|---|---|---|
| 10.0.20 | from source and from packages | works |
| 10.0.80 | from source | works |
| 10.0.130 | from source | works |
| 11.0.10 | app on MAUI 11 using the packages (built against 10.0.20) | works |
| 11.0.10 | building this repo from source | does not compile (see below) |

| Library | Version | Result |
|---|---|---|
| CommunityToolkit.Maui | 15.0.1 (needs MAUI ≥ 10.0.90) | works, `UseMauiCommunityToolkit()`, `AvatarView` |
| CommunityToolkit.Maui.MediaElement | 10.0.0 (Media3 1.8.0, Android API 26+) | works, `MediaElement` hosted in the Compose page |

CI builds the sample against the packed packages twice: on MAUI 10.0.20
(minimum) and on MAUI 10.0.130 with the libraries above. Reproduce locally:

```bash
dotnet build samples/Material3ExpressiveMaui -f net11.0-android -t:Install -p:ComposeMauiControlsVersion=10.0.130 -p:ComposeCompatLibraries=true
```

`ComposeMauiControlsVersion` picks the MAUI version; `ComposeCompatLibraries`
adds the libraries and a "CommunityToolkit.Maui" section to the page;
`ComposePackageVersion` (+ `RestoreAdditionalProjectSources`) builds against
packed NuGets instead of the projects.

## Known limits

- **Material3 1.5.0 swap.** No .NET binding of Material3 1.5 exists, so the
  build replaces the Material3 1.4 Java library that the
  `Xamarin.AndroidX.Compose.Material3` binding brings with 1.5.0 from Google
  Maven (`MicrosoftAndroidXComposeMaterial3Version`, dependency verification off
  for it). Every Compose-based library in the app then runs on Material3 1.5.0.
  Libraries that call Material3 APIs changed in 1.5 (renamed `$default`
  bridges, internal mangled names such as
  `getConfirmStateChange$androidx_compose_material3_material3`) can fail at
  runtime. The bridges in this repo are checked by
  `ComposeBridgeResolutionTests`; other libraries are not.
- **Material Components color utilities.** Seeded color schemes and the `M3*`
  resources use `Google.Android.Material.Color.Utilities`, which Google marks
  internal (XAOBS001). Tested with `Xamarin.Google.Android.Material`
  1.14.0.5. If an app resolves a version where they changed, the theme falls
  back to the baseline Material 3 scheme and logs a `Compose.Maui` warning.
- **Building from source with MAUI 11** fails: MAUI 11 changed handler interface
  annotations (`INavigationViewHandler.PlatformView`,
  `IFlyoutViewHandler.PlatformView`) and `IImageSourcePartSetter.SetImageSource`.
  The packages built against MAUI 10 run on MAUI 11 (tested paths above); a
  MAUI 11 target would need multi-targeting.
- **Not tested on MAUI 11:** FlyoutPage, TabbedPage.
- `AvatarView`'s `CornerRadius` (a `RoundRectangle` stroke shape changed after
  the handler is created) is not fully applied: the avatar renders with a
  smaller radius.
- Minimum Android API 24 (26 with MediaElement).
