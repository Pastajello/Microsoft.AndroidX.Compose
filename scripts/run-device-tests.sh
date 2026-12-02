#!/usr/bin/env bash
# Builds, installs and runs an on-device MSTest suite through `am instrument`,
# then summarizes the results. Used by .github/workflows/device-tests.yml and
# locally (needs a running emulator/device and adb on PATH or in $ANDROID_HOME).
#
# Usage:
#   scripts/run-device-tests.sh <project> [filter] [--no-build]
#
#   <project>  src/ project directory name, e.g. Microsoft.AndroidX.Compose.DeviceTests
#              or Microsoft.AndroidX.Compose.Maui.DeviceTests
#   [filter]   MSTest filter, e.g. "TestCategory!=KnownFailure&TestCategory!=Flaky"
#
# Environment:
#   ANDROID_SERIAL        device to use when several are connected
#   DEVICE_TESTS_OUT      output directory (default: artifacts/device-tests)
#   DEVICE_TESTS_TIMEOUT  instrumentation timeout in seconds (default: 3000)
#
# Exit code: 0 when every selected test passed; 1 on failures, a process crash,
# no tests run, or a timeout.
set -uo pipefail

project="${1:?usage: run-device-tests.sh <project> [filter] [--no-build]}"
filter="${2:-}"
build=true
for arg in "$@"; do [[ "$arg" == "--no-build" ]] && build=false; done
[[ "$filter" == "--no-build" ]] && filter=""

repo="$(cd "$(dirname "$0")/.." && pwd)"
out="${DEVICE_TESTS_OUT:-$repo/artifacts/device-tests}/$project"
timeout_s="${DEVICE_TESTS_TIMEOUT:-3000}"
mkdir -p "$out"
if ! command -v adb >/dev/null 2>&1 && [[ -n "${ANDROID_HOME:-}" ]]; then
  export PATH="$ANDROID_HOME/platform-tools:$PATH"
fi

csproj="$repo/src/$project/$project.csproj"
# The instrumentation package is the ApplicationId (net.compose.devicetests, ...).
package="$(dotnet msbuild "$csproj" -getProperty:ApplicationId 2>/dev/null | tail -1 | tr -d '[:space:]')"
if [[ -z "$package" ]]; then
  echo "error: could not read ApplicationId from $csproj" >&2
  exit 1
fi

if $build; then
  echo "::group::Build and install $project"
  adb uninstall "$package" </dev/null >/dev/null 2>&1 || true
  # Embedded assemblies: fast deployment's on-device assembly store can go
  # stale between runs and fail to start the runtime.
  # With several devices connected, ANDROID_SERIAL picks one for adb; the
  # Install target needs it passed explicitly.
  target=()
  [[ -n "${ANDROID_SERIAL:-}" ]] && target=("-p:AdbTarget=-s ${ANDROID_SERIAL}")
  if ! dotnet build "$csproj" -c Debug -t:Install -p:EmbedAssembliesIntoApk=true "${target[@]}" -v minimal </dev/null; then
    echo "::endgroup::"
    echo "error: build/install of $project failed" >&2
    exit 1
  fi
  echo "::endgroup::"
fi

echo "Running $package${filter:+ (filter: $filter)}"
adb logcat -c </dev/null || true
args=(shell am instrument -w)
# `adb shell` joins arguments into one command line: quote the filter for the
# device shell (it contains |, & and !).
[[ -n "$filter" ]] && args+=(-e filter "'$filter'")
args+=("$package/$package.TestInstrumentation")

timed_out=false
if command -v timeout >/dev/null 2>&1; then
  timeout "$timeout_s" adb "${args[@]}" </dev/null > "$out/instrument.txt" 2>&1 || [[ $? -ne 124 ]] || timed_out=true
else
  perl -e 'alarm shift; exec @ARGV' "$timeout_s" adb "${args[@]}" </dev/null > "$out/instrument.txt" 2>&1 || [[ $? -ne 142 ]] || timed_out=true
fi

adb logcat -d -s DeviceTests:I </dev/null > "$out/test-starts.txt" 2>/dev/null || true
adb logcat -d -b crash </dev/null > "$out/crash.txt" 2>/dev/null || true
trx="$(grep -o 'resultsPath=.*' "$out/instrument.txt" | tail -1 | cut -d= -f2 | tr -d '\r')"
[[ -n "$trx" ]] && adb pull "$trx" "$out/results.trx" </dev/null >/dev/null 2>&1 || true

python3 -I - "$out" "$timed_out" <<'PY'
import os, re, sys
out, timed_out = sys.argv[1], sys.argv[2] == "true"
text = open(os.path.join(out, "instrument.txt"), encoding="utf-8", errors="replace").read()
# One entry per reported result: [DataRow] cases share the method name.
results, started = [], []
for block in text.split("INSTRUMENTATION_STATUS_CODE"):
    tests = re.findall(r"INSTRUMENTATION_STATUS: test=(\S+)", block)
    outcomes = re.findall(r"INSTRUMENTATION_STATUS: outcome=(\w+)", block)
    if tests and outcomes:
        results.append((tests[-1], outcomes[-1]))
    elif tests and "INSTRUMENTATION_STATUS: started=" in block:
        started.append(tests[-1])
short = lambda name: name.split(".DeviceTests.")[-1]
failed = sorted(short(t) for t, o in results if o == "failed")
passed = sum(o == "passed" for _, o in results)
skipped = sum(o == "skipped" for _, o in results)
finished = {t for t, _ in results}
crashed = "Process crashed" in text or "INSTRUMENTATION_CODE: 0" in text
print(f"tests={len(results)} passed={passed} failed={len(failed)} skipped={skipped}")
for name in failed:
    print(f"::error::FAILED {name}")
running = sorted({short(t) for t in started if t not in finished})
if crashed or timed_out:
    reason = "timed out" if timed_out else "crashed"
    print(f"::error::Instrumentation {reason}; tests still running: {', '.join(running) or 'unknown'} "
          f"(see test-starts.txt and crash.txt)")
if not results:
    print("::error::No test results")
summary = os.environ.get("GITHUB_STEP_SUMMARY")
if summary:
    with open(summary, "a", encoding="utf-8") as f:
        f.write(f"### {os.path.basename(out)}\n\n{passed} passed, {len(failed)} failed, {skipped} skipped\n\n")
        for name in failed:
            f.write(f"- ❌ `{name}`\n")
        if crashed or timed_out:
            f.write(f"\n**Instrumentation {'timed out' if timed_out else 'crashed'}**; running: {', '.join(running) or 'unknown'}\n")
        f.write("\n")
sys.exit(1 if failed or crashed or timed_out or not results else 0)
PY
