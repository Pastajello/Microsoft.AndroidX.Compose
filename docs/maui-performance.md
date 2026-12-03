# .NET MAUI backend: performance and layout conformance

Measurements of the Compose backend (`Microsoft.AndroidX.Compose.Maui`)
against the stock MAUI Android handlers, on real hardware, with the tools in
this repo. Numbers are a baseline to improve against, not a verdict on a
finished backend.

## Tools

- [`perf/MauiBench`](../perf/MauiBench): one MAUI app built twice in Release —
  Compose backend (`net.compose.bench.compose`) and stock handlers
  (`net.compose.bench.stock`, `-p:ComposeBackend=false`). Scenarios
  (`am start -e scenario <name>`):
  - `feed-stack` — CollectionView, 1000 rows of stacks (swatch, two labels, button);
  - `feed-grid` — the same rows as a Grid;
  - `form` — ScrollView with 300 controls (Label, Entry, Switch, Slider, Button);
  - `nav` — 100 NavigationPage push/pop cycles, logging JNI global references
    and memory;
  - `layout` — layout conformance cases.
- [`scripts/maui-bench.sh`](../scripts/maui-bench.sh) — cold starts (median of
  N), scroll jank (`dumpsys gfxinfo` over 15 flings), PSS, navigation loop;
  prints the table below.
- [`scripts/maui-layout-diff.sh`](../scripts/maui-layout-diff.sh) — renders the
  `layout` page with both backends, dumps the accessibility trees and compares
  element bounds by AutomationId (dp, relative to an anchor element).

```bash
scripts/maui-bench.sh -s <serial> --runs 5
```

```bash
scripts/maui-layout-diff.sh -s <serial> --build
```

## Baseline (2026-12-02)

Samsung Galaxy S20 FE 5G (SM-G780G, Snapdragon 865, Android 13 / API 33,
120 Hz), Release builds, .NET 11 / MAUI 10.0.20, Compose 1.12.1.

| Scenario | Backend | First frame ms (median of 5) | Content shown ms | Janky % | Frame p50 / p90 / p99 ms | PSS MB |
|---|---|---|---|---|---|---|
| feed-stack | Compose | 678 | 706 | 5.1 | 7 / 16 / 61 | 254 |
| feed-stack | stock | 544 | 556 | 0.4 | 7 / 10 / 13 | 195 |
| feed-grid | Compose | 807 | 898 | **61.7** | **26 / 81 / 150** | 245 |
| feed-grid | stock | 494 | 500 | 0.4 | 6 / 9 / 12 | 197 |
| form | Compose | 1690 | **1910** | 0.4 | 6 / 10 / 14 | 253 |
| form | stock | 894 | 905 | 2.8 | 6 / 16 / 23 | 225 |

Navigation loop, after a 5-cycle warm-up, 100 push/pop cycles:

| Backend | JNI global refs | Managed heap growth per cycle |
|---|---|---|
| Compose | 569 → 427 (no growth) | 13.2 KB |
| stock | 294 → 294 | 3.3 KB |

### Reading

- **Grid inside a Compose page is the critical path** (fixed since — see
  [below](#maui-layout-managers-in-compose-2026-12-02)). Grid stays on the stock
  handler; in a CollectionView every row becomes an AndroidView island holding
  a stock Grid whose children each get their own composition. Scrolling drops
  to ~40 fps-equivalent with 150 ms spikes (61.7 % janky frames).
- **Startup is slower in every scenario**, up to 2.1× for the 300-control form
  (content shown 1.9 s vs 0.9 s): the composition of a large page is built and
  measured in one pass.
- **Scrolling a plain stack page is fine** (form: 0.4 % janky, better than
  stock's 2.8 %); a stack-based feed is close to stock at p50 but has a long
  tail (p99 61 ms).
- **Memory: +50–60 MB PSS** (Compose runtime + Material3 + the C# node trees).
- **No JNI reference leak** in the navigation loop. Managed heap grows
  ~13 KB per push/pop cycle (stock: 3 KB); not conclusive over 100 cycles,
  worth a longer run.

## Layout conformance

`scripts/maui-layout-diff.sh` on the same phone, elements matching stock MAUI
within 1 dp:

| Version | Match |
|---|---|
| Baseline (stacks mapped to `Column` / `Row`, Grid on stock islands) | 12 / 30 |
| MAUI layout managers in a Compose `Layout` (below) | **29 / 30** |

The remaining difference (`C.3`, a child overflowing a horizontal stack) is an
accessibility-dump artifact: both backends draw the child past the stack to the
screen edge, but the stock dump clips its bounds to the parent.

Baseline differences, all fixed by running MAUI's layout code:

| Case | Stock MAUI | Baseline Compose backend |
|---|---|---|
| Fixed width with `HorizontalOptions=Fill` (default) | centered in the slot | at the start |
| `Margin` on a stack child | applied | ignored |
| `IsVisible=false` on a BoxView | hidden, takes no space | drawn, takes space |
| `MinimumWidthRequest` / `MaximumWidthRequest` | honored | ignored |
| `HeightRequest` on a ContentView | honored | ignored (fills the rest of the page) |
| Grid with star rows/columns inside a Compose page | children fill their cells | nothing is drawn |
| Border `Padding` + `StrokeThickness` | border = content + padding + stroke | border hugs the content |

Still open: the page safe area (stock content starts below the status bar,
Compose content under it); the diff compares positions relative to an anchor
element and does not catch it.

Found while building the benchmark:

- A `Button` with default padding crashed the Compose backend
  (`IllegalArgumentException: Padding must be non-negative`): MAUI's default
  Button/ImageButton padding is NaN ("platform default"). Fixed —
  `ThicknessMapping` normalizes NaN (Material default) and negative values (0)
  for every handler that maps `Padding`.
- Unset `MinimumWidthRequest` / `MinimumHeightRequest` read as NaN through
  `IView` (MAUI 10.0.20); size math has to normalize them.

## MAUI layout managers in Compose (2026-12-02)

Every MAUI `Layout`, `ContentView` and `Border` renders as one Compose
`Layout` (`Platform/MauiLayoutNode.cs`) whose measure policy calls the view's
`CrossPlatformMeasure` / `CrossPlatformArrange`:

1. MAUI's layout manager measures children with `child.Measure(w, h)`. A
   Compose-backed child answers `GetDesiredSize` from Compose intrinsics of its
   own node (`MaxIntrinsicWidth` / `MaxIntrinsicHeight`, via
   `MauiMeasureContext`), because Compose allows one `measure()` per child per
   pass while MAUI may measure a child several times. Content without
   intrinsics (lazy lists) takes the available space.
2. `CrossPlatformArrange` sets each child's `Frame`.
3. Each child is measured once with fixed constraints at its frame and placed
   there (frames are already mirrored for right-to-left).

Intrinsic queries on the node itself run step 1 only. `InvalidateMeasure`,
padding, spacing and stroke changes bump a snapshot state read by the measure
policy.

Measuring costs, and how they are kept down:

- **Nested MAUI layouts are measured directly.** A Compose intrinsic query
  carries only one constraint, and each query re-runs the nested MAUI measure
  (twice per level: exponential in nesting depth). Instead the parent issues
  one intrinsic call that carries the real MAUI constraints; the nested node
  runs its `CrossPlatformMeasure` with them and reports the MAUI size.
- **No second measure at the same size.** When the parent then hands the
  nested layout exactly the size it reported, the nested node skips its MAUI
  measure and only arranges.
- **One JNI call per leaf**: max intrinsic width, clamping and max intrinsic
  height at that width run in one Java helper
  (`MeasurePolicyFactory.maxIntrinsicSize`).
- **Per-pass cache** of desired sizes by child and constraints (Grid and Flex
  measure children more than once).
- Constraints are narrowed to explicit / minimum / maximum size requests
  before measuring, like the stock `GetDesiredSizeFromHandler`. Missing this
  made a stack with `WidthRequest` measure its children unbounded — wrong
  sizes and 2× slower rows.
- The `Width` / `Height` mapper keys fire for size requests *and* for the
  rendered size set by every arrange; only request changes recompose the view
  or re-run the parent's layout (`SizeRequestTracker`).

Benchmark, same phone and method as the baseline:

| Scenario | Backend | First frame ms | Content shown ms | Janky % | Frame p50 / p90 / p99 ms | PSS MB |
|---|---|---|---|---|---|---|
| feed-stack | Compose (baseline) | 678 | 706 | 5.1 | 7 / 16 / 61 | 254 |
| feed-stack | Compose | 742 | 770 | 9.7 | 9 / 26 / 113 | 282 |
| feed-stack | stock | 541 | 543 | 0.2 | 7 / 10 / 12 | 197 |
| feed-grid | Compose (baseline) | 807 | 898 | 61.7 | 26 / 81 / 150 | 245 |
| feed-grid | Compose | 683 | 712 | **8.7** | 7 / 22 / 97 | 276 |
| feed-grid | stock | 497 | 500 | 0.4 | 7 / 10 / 14 | 199 |
| form | Compose (baseline) | 1690 | 1910 | 0.4 | 6 / 10 / 14 | 253 |
| form | Compose | 2016 | 2323 | 0.6 | 6 / 10 / 15 | 261 |
| form | stock | 894 | 904 | 2.4 | 6 / 15 / 23 | 215 |

Navigation loop: no JNI global reference growth; managed heap +10.8 KB per
cycle (stock 3.3 KB).

### Reading

- **Grid is fixed**: janky frames 61.7 % → 8.7 %, content shown −20 %; Grid rows
  no longer become AndroidView islands with one composition per child.
- **Stacks cost more than the hand-written `Column` / `Row`** (feed-stack
  janky 5.1 % → 9.7 %, 300-control form start +22 %), in exchange for stock
  MAUI layout semantics. MAUI's protocol measures before it arranges, so every
  Compose leaf is sized twice: an intrinsic query (text: paragraph
  intrinsics and a layout at the probed width) during MAUI's measure, then the
  real measure at its frame. Per feed row: ~0.2 ms per leaf query, ~0.2 ms per
  nested-layout callback (JNI → C# measure block), ~0.6 ms for the real
  measures.
- Further work: a stack fast path that measures children once with real
  constraints when no child needs a second MAUI probe; fewer JNI transitions
  per measure block (constraints, density and the measurables list are read
  through separate calls).

## R8 and the ART baseline profile (2026-12-02)

Release builds used d8 by default: the APK carried all of Compose and
Material3 (35 MB DEX) and no ART profile, so ART interpreted and JIT-compiled
Compose on every launch while the stock backend's Android views are already
compiled in the system image. The package's Compose baseline profile is only
packaged when R8 runs, so the package now turns R8 on for trimmed Release
applications (`MicrosoftAndroidXComposeEnableR8=false` opts out; NativeAOT
always uses R8). The stock bench variant stays on d8 like a plain MAUI app.

R8 builds used to crash at startup (`NoSuchMethodError`): R8 cannot see JNI
calls and removed the Kotlin members only the bridges call. The source
generators now emit an exact keep rule for every member they look up
(`Microsoft.AndroidX.Compose.Bridges.pro`, regenerated by the library build);
hand-written lookups are listed in `Microsoft.AndroidX.Compose.pro`.

Compose backend, S20 FE, CoreCLR, content shown (median of 5) and feed-stack
scroll:

| Build | DEX MB | form ms | feed-stack ms | feed-stack janky % | p50 / p90 / p99 ms |
|---|---|---|---|---|---|
| d8 (previous default) | 35 | 2323 | 770 | 9.7 | 9 / 26 / 113 |
| R8 (default), profile not compiled yet | 10 | 2078 | 727 | — | — |
| R8, profile compiled (`speed-profile`) | 10 | **1583** | **645** | **4.9** | 6 / 14 / 103 |
| stock backend | — | 904 | 543 | 0.2 | 7 / 10 / 12 |
| NativeAOT + R8, profile compiled | 10 | **696** | **259** | **3.7** | 5 / 10 / 109 |
| stock backend, NativeAOT | — | 547 | 257 | 0.2 | 7 / 10 / 13 |

`adb install` does not compile the profile; Play does at install time, and
ProfileInstaller (packaged with Compose) hands it to background dexopt after
the first launch. The table forces it with
`adb shell cmd package compile -m speed-profile -f <package>`. Compiling all
DEX code (`-m speed`) gives the same numbers, so the profile covers the hot
paths.

NativeAOT (`perf/MauiBench`: `-p:BenchAot=true`, compiled bindings) removes
the managed JIT on top: the Compose form starts 3.3× faster than the default
build and within 150 ms of stock, feed-stack start matches stock. Scroll jank
stays above stock (each row is a new composition plus JNI transitions).

## Threading audit

`SuspendBridge` (all `*Async` scroll/animation/drawer/sheet APIs) and
`FocusRequester.RequestFocus` now start their Kotlin calls on the main thread
when called from another thread; `FocusRequester.CaptureFocus/FreeFocus`
throw off the main thread. Shared helper: `UiThread` in
`src/Microsoft.AndroidX.Compose`. Snapshot state (`MutableState`) reads and
writes remain allowed from any thread.
