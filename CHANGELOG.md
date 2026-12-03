# Changelog

Changes in this fork of
[jonathanpeppers/Microsoft.AndroidX.Compose](https://github.com/jonathanpeppers/Microsoft.AndroidX.Compose),
published as the `Pastajello.AndroidX.Compose*` packages. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versions follow
[Semantic Versioning](https://semver.org/) (pre-1.0: minor versions may break).
A release tag `vX.Y.Z` publishes the section `## [X.Y.Z]` as its GitHub Release
notes (see [docs/releasing.md](docs/releasing.md)).

## [Unreleased]

## [0.1.0] - 2026-12-03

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
- [MAUI performance and layout conformance](docs/maui-performance.md):
  `perf/MauiBench` (Compose vs stock MAUI, Release), `scripts/maui-bench.sh`
  and `scripts/maui-layout-diff.sh`; first baseline on a Galaxy S20 FE.
- [MAUI compatibility](docs/maui-compatibility.md): tested MAUI 10.0.20–10.0.130
  and 11.0.10 (packages), CommunityToolkit.Maui and MediaElement; CI builds the
  sample with them (`ComposeMauiControlsVersion`, `ComposeCompatLibraries`).

### Changed

- Trimmed Release applications referencing the package are shrunk with R8 by
  default (`AndroidLinkTool=r8` when the application doesn't set it), so the
  Compose ART baseline profile is packaged. Opt out with
  `MicrosoftAndroidXComposeEnableR8=false`.
- Compose 1.11.3 → **1.12.1**.
- MAUI `Button`, `ProgressBar` and `ActivityIndicator` render as Expressive
  components when Expressive components are enabled.
- **MAUI layouts run MAUI's own layout code.** Every `Layout` (vertical /
  horizontal stacks, `StackLayout`, `Grid`, `AbsoluteLayout`, `FlexLayout`,
  custom `ILayoutManager` layouts), `ContentView` and `Border` now renders as one
  Compose `Layout` whose measure policy calls the view's MAUI
  `CrossPlatformMeasure` / `CrossPlatformArrange`; Compose children answer MAUI
  measure calls from Compose intrinsics and are placed at their MAUI frames.
  Grid, Flex and Absolute layouts no longer fall back to stock islands, and
  margins, `IsVisible`, minimum / maximum / explicit sizes, alignment
  (including "fixed size + `Fill` = centered"), Border padding + stroke and
  ContentView padding follow stock MAUI (layout conformance 12/30 → 29/30, the
  remaining difference being an accessibility-bounds artifact). Grid feed
  scrolling: 61.7 % → 8.7 % janky frames; stack-heavy pages cost more than the
  previous hand-written `Column` / `Row` (see
  [docs/maui-performance.md](docs/maui-performance.md)).
- `Measurable` exposes Compose intrinsic measurements
  (`MinIntrinsicWidth` / `MaxIntrinsicWidth` / `MinIntrinsicHeight` /
  `MaxIntrinsicHeight`); C# measure policies answer intrinsic queries.

### Fixed

- `FabMenu` in a MAUI layout took a frame about 11000 dp tall, pushing the
  rest of the page far below it (the Expressive sample looked blank after the
  FAB menu). Material3's `FloatingActionButtonMenu` reports a bogus intrinsic
  height, and MAUI layouts size Compose children from intrinsics; the handler
  now measures the menu and reports that size instead. A MAUI layout now logs
  a one-time `Compose.Maui` warning when a Compose child reports an intrinsic
  size of 32767 px or more.
- MAUI `Picker` crashed with `NoSuchMethodError` as soon as it rendered:
  Material3 1.5.0 removed the `ExposedDropdownMenu` overload the bridge called.
  It now calls `ExposedDropdownMenu-vNxi1II`, present in 1.4 and 1.5.
- R8 keep rule for `getFontScale` moved to `FontScaling`, where it is declared
  (a member rule on `Density` doesn't cover it).
- Release apps shrunk with R8 (`AndroidLinkTool=r8`, NativeAOT) crashed at
  startup with `NoSuchMethodError`: R8 removed Kotlin members that only the JNI
  bridges call. The source generators now emit a keep rule for every member a
  generated bridge looks up (`Microsoft.AndroidX.Compose.Bridges.pro`, packed
  next to `Microsoft.AndroidX.Compose.pro`; CI fails if the committed file is
  stale). Hand-written JNI lookups have explicit rules, and a stale Material3
  1.4 `rememberSheetState` rule was replaced. R8 builds also carry the
  Compose ART baseline profile: the 300-control MAUI form starts in 1.6 s
  instead of 2.3 s ([docs/maui-performance.md](docs/maui-performance.md)).
- MAUI `NavigationPage`: the stock window toolbar no longer draws a second,
  inset-less title above the Compose `TopAppBar`; status-bar icons follow
  light/dark.
- MAUI `Shell`: the status-bar strip matches the toolbar color.
- MAUI `Border`: honors the cross-cutting view properties (`IsVisible`,
  `Opacity`, transforms).
- A Material Components version with changed color utilities falls back to the
  baseline scheme instead of failing while loading the color resources.
- Sample: `SupportedOSPlatformVersion` conditions never applied
  (`TargetPlatformIdentifier` isn't set yet in the project body).
- MAUI `Button` / `ImageButton` with the default padding crashed the Compose
  backend (NaN padding → "Padding must be non-negative"); padding is now
  normalized for every handler (NaN → Material default, negative → 0).
- `FocusRequester.RequestFocus` from a background thread (e.g. after an
  `await` in a `LaunchedEffect`) is posted to the main thread;
  `CaptureFocus` / `FreeFocus` throw off the main thread.
- `scripts/run-device-tests.sh` installs on `ANDROID_SERIAL` when several
  devices are connected.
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
