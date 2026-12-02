# Device tests

On-device MSTest suites, run through Android instrumentation:

| Project | Package | What |
|---|---|---|
| `src/Microsoft.AndroidX.Compose.DeviceTests` | `net.compose.devicetests` | the Compose facade, bridges, samples (~300 tests) |
| `src/Microsoft.AndroidX.Compose.Maui.DeviceTests` | `net.compose.maui.devicetests` | the MAUI backend and Expressive theme |

## Running

With an emulator or device connected:

```bash
scripts/run-device-tests.sh Microsoft.AndroidX.Compose.DeviceTests "TestCategory!=KnownFailure&TestCategory!=Flaky"
```

```bash
scripts/run-device-tests.sh Microsoft.AndroidX.Compose.Maui.DeviceTests
```

The script builds and installs the app (embedded assemblies; fast deployment's
on-device store can go stale between runs), runs `am instrument` with the
optional MSTest filter, and writes `instrument.txt`, `results.trx`,
`test-starts.txt` and `crash.txt` to `artifacts/device-tests/<project>/`
(`DEVICE_TESTS_OUT` overrides). It exits non-zero on failures, a process crash,
a timeout (`DEVICE_TESTS_TIMEOUT`, default 3000 s) or no results. `--no-build`
skips the build. A full run of the main suite takes about 25 minutes on an
emulator with host GPU rendering (`hw.gpu.mode=host`); software rendering is
several times slower.

Filters use MSTest syntax, for example
`FullyQualifiedName~ComposeBridgeResolutionTests|FullyQualifiedName~ExpressiveComponentsTests`.

## CI

[`.github/workflows/device-tests.yml`](../.github/workflows/device-tests.yml)
runs on an API 35 x86_64 emulator:

- push / pull request: the smoke set — `ComposeBridgeResolutionTests` (every
  JNI bridge resolves against the packaged Compose/Material3), the Expressive
  node tests, and the whole MAUI suite;
- nightly and manual (`workflow_dispatch`, suite `full`): the whole main suite
  except `KnownFailure` and `Flaky`, plus the MAUI suite.

Results, TRX files and logs are uploaded as the `device-tests-<suite>` artifact;
failures are listed in the job summary.

## Test categories

- `[TestCategory("KnownFailure")]` — fails consistently on the emulators used
  here (Jetchat video picker, Jetchat long-press recording, Reply adaptive
  navigation and search back handling). These failures predate the Material3
  1.5 work; fixing or re-enabling one means removing the attribute.
- `[TestCategory("Flaky")]` — timing-dependent, fails intermittently (also on
  upstream `HEAD`): `CoroutineScopeTests.LeavingComposition_CancelsRunningKotlinSuspend`,
  `FocusLifecycleTests.EditorSelector_HandoffPreservesImeSemanticsAndDoesNotOscillate`,
  `SharedStateOwnershipTests.OmittedDirectConsumer_RepeatedRenderThenRecreation_RestoresTime`.

Run them on purpose with `TestCategory=KnownFailure|TestCategory=Flaky`.

## Diagnosing crashes

Tests run in parallel at method level (`[assembly: Parallelize]` in
`TestInstrumentation.cs`); UI tests opt out with `[DoNotParallelize]`. When the
process dies, the instrumentation result only says "Process crashed", so the
instrumentation also reports every test start: `test-starts.txt` (logcat tag
`DeviceTests`) lists each started test with the activities still alive at that
moment, and the run script prints the tests that started but never finished.

This found the crash that used to stop full runs
(`performMeasureAndLayout called during measure layout`):
`LazyGridState.ScrollToItemAsync` was awaited from a thread-pool thread, and
`SuspendBridge` started Kotlin's `scrollToItem` on the calling thread, which
remeasured the grid concurrently with the main thread's frame. `SuspendBridge`
now starts every Kotlin suspend call on the main thread.
