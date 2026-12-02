# Changelog

Changes in this fork of
[jonathanpeppers/Microsoft.AndroidX.Compose](https://github.com/jonathanpeppers/Microsoft.AndroidX.Compose),
published as the `Pastajello.AndroidX.Compose*` packages. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versions follow
[Semantic Versioning](https://semver.org/) (pre-1.0: minor versions may break).
A release tag `vX.Y.Z` publishes the section `## [X.Y.Z]` as its GitHub Release
notes (see [docs/releasing.md](docs/releasing.md)).

## [Unreleased]

Forked from upstream at `8be2f82` (Keep NativeAOT GC peer through R8, #423).

### Added

- Material3 **1.5.0** (Material 3 Expressive): the build ships the Material3
  1.5.0 Java library from Google Maven in place of the 1.4 one referenced by the
  `Xamarin.AndroidX.Compose.Material3` binding (`MicrosoftAndroidXComposeMaterial3Version`).
- `MaterialTheme.MotionScheme` (`MaterialMotionScheme.Expressive` renders through
  `MaterialExpressiveTheme`) and the public `LoadingIndicator`.
- Internal Compose nodes for the Expressive components used by the MAUI layer:
  loading indicator variants, wavy progress indicators, shape-morphing and sized
  buttons, connected button group, split button, floating toolbar, FAB menu and
  the MaterialShapes library.
- `Pastajello.AndroidX.Compose.Maui.Expressive`: `UseMaterial3Expressive()` for
  .NET MAUI (Android: Compose + Material 3 Expressive; other platforms: no-op),
  with `ButtonGroup`, `SplitButton`, `FloatingToolbar`, `FabMenu`,
  `LoadingIndicator`, `WavyProgressIndicator` and the `ExpressiveButton.Size`,
  `ExpressiveShape.Shape` and `ExpressiveRendering.IsEnabled` attached properties.
- MAUI: seeded Material 3 color schemes (TonalSpot, Expressive, Vibrant, Fidelity)
  or dynamic color, changeable at runtime; the scheme is published as `M3*`
  application resources and applied to `Shell` and the template styles.
- `ComposeBridgeResolutionTests`: every `[ComposeBridge]` JNI target is resolved
  against the packaged Compose/Material3 code.
- Packaging: `Pastajello.*` package IDs, package metadata, README, SourceLink and
  embedded PDBs; CI packs and publishes the MAUI packages to GitHub Packages and
  builds the MAUI sample from them; release tags publish exact versions.
- Public API tracking (`PublicAPI.*.txt`) for both MAUI packages.
- [Device tests in CI](docs/device-tests.md): emulator workflow (smoke set on
  every push / PR, full suite nightly), `scripts/run-device-tests.sh`,
  `KnownFailure` / `Flaky` test categories, test-start and leaked-activity
  diagnostics for process crashes.
- [MAUI compatibility](docs/maui-compatibility.md): tested MAUI 10.0.20–10.0.130
  and 11.0.10 (packages), CommunityToolkit.Maui and MediaElement; CI builds the
  sample with them (`ComposeMauiControlsVersion`, `ComposeCompatLibraries`).

### Changed

- Compose 1.11.3 → **1.12.1**.
- MAUI `Button`, `ProgressBar` and `ActivityIndicator` render as Expressive
  components when Expressive components are enabled.
- MAUI stacks: per-child cross-axis alignment; `Fill` stacks fill the width;
  `WidthRequest` / `HeightRequest` and solid `Background` are honored; `Label`
  fills the width only for `Fill`.

### Fixed

- MAUI `NavigationPage`: the stock window toolbar no longer draws a second,
  inset-less title above the Compose `TopAppBar`; status-bar icons follow
  light/dark.
- MAUI `Shell`: the status-bar strip matches the toolbar color.
- MAUI `Border`: honors `WidthRequest` / `HeightRequest`, the cross-cutting view
  properties (`IsVisible`, `Opacity`, transforms) and the content's
  `HorizontalOptions` / `VerticalOptions`.
- A Material Components version with changed color utilities falls back to the
  baseline scheme instead of failing while loading the color resources.
- Sample: `SupportedOSPlatformVersion` conditions never applied
  (`TargetPlatformIdentifier` isn't set yet in the project body).
- `SuspendBridge` (all `*Async` scroll / animation / drawer / sheet APIs) started
  the Kotlin suspend call on the calling thread. From a background thread,
  `LazyGridState.ScrollToItemAsync` remeasured the grid concurrently with the
  frame and crashed the process ("performMeasureAndLayout called during measure
  layout"). Calls now start on the main thread.
- `Modifier.Border(width, Brush, shape)` called a JNI method that does not exist
  (`NoSuchMethodError`).
- Bridges and tests broken by Material3 1.5 renames (`TopAppBar`,
  `ModalBottomSheet`, `TooltipBox`, `InputField`, `Slider`, `rememberSheetState`,
  internal mangled getters).
