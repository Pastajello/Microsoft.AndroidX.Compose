#!/usr/bin/env bash
# Runs perf/MauiBench on a connected device for both variants (Compose backend
# and stock MAUI) and prints a comparison table. See docs/maui-performance.md.
#
# Usage: scripts/maui-bench.sh [-s <adb serial>] [--no-build] [--runs N]
set -uo pipefail
repo="$(cd "$(dirname "$0")/.." && pwd)"
serial=""; build=true; runs=5
while [[ $# -gt 0 ]]; do
  case "$1" in
    -s) serial="$2"; shift 2 ;;
    --no-build) build=false; shift ;;
    --runs) runs="$2"; shift 2 ;;
    *) echo "unknown argument $1" >&2; exit 2 ;;
  esac
done
command -v adb >/dev/null || export PATH="$ANDROID_HOME/platform-tools:$PATH"
adb_() { if [[ -n "$serial" ]]; then adb -s "$serial" "$@" </dev/null; else adb "$@" </dev/null; fi; }
out="${MAUI_BENCH_OUT:-$repo/artifacts/maui-bench}"; mkdir -p "$out"
raw="$out/raw.tsv"; : > "$raw"

if $build; then
  for cb in true false; do
    dotnet build "$repo/perf/MauiBench" -c Release -p:ComposeBackend=$cb -p:AndroidPackageFormat=apk -v minimal </dev/null \
      | grep -E " error |Build succeeded" | sort -u
  done
fi
for v in compose stock; do
  adb_ install -r "$repo/perf/MauiBench/bin/Release/$v/net11.0-android/net.compose.bench.$v-Signed.apk" | tail -1
done

model="$(adb_ shell getprop ro.product.model | tr -d '\r')"
sdk="$(adb_ shell getprop ro.build.version.sdk | tr -d '\r')"
echo "device: $model (API $sdk), runs: $runs"

activity() { adb_ shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$1" | tail -1 | tr -d '\r'; }

for v in compose stock; do
  pkg="net.compose.bench.$v"; act="$(activity "$pkg")"
  for sc in feed-stack feed-grid form; do
    # Cold starts: TotalTime (first frame) and Fully drawn (content shown).
    for ((i = 1; i <= runs; i++)); do
      adb_ shell am force-stop "$pkg"; sleep 1
      adb_ logcat -c
      total="$(adb_ shell am start -W -n "$act" -e scenario "$sc" | grep -o 'TotalTime: [0-9]*' | grep -o '[0-9]*')"
      sleep 3
      drawn="$(adb_ logcat -d | grep -o "Fully drawn $pkg[^+]*+[0-9ms]*" | tail -1 | sed -E 's/.*\+//')"
      printf '%s\t%s\tstart\t%s\t%s\n' "$v" "$sc" "${total:-NA}" "${drawn:-NA}" >> "$raw"
    done
    # Scroll: reset frame stats, fling 15 times, read janky % and percentiles.
    adb_ shell dumpsys gfxinfo "$pkg" reset >/dev/null
    for ((i = 0; i < 15; i++)); do adb_ shell input swipe 540 1900 540 500 120; sleep 0.4; done
    adb_ shell dumpsys gfxinfo "$pkg" > "$out/gfx-$v-$sc.txt"
    adb_ shell dumpsys meminfo "$pkg" > "$out/mem-$v-$sc.txt"
  done
  # Navigation loop: JNI global references and memory growth per push/pop.
  adb_ shell am force-stop "$pkg"; adb_ logcat -c
  adb_ shell am start -n "$act" -e scenario nav >/dev/null
  for ((t = 0; t < 120; t++)); do
    adb_ logcat -d -s MauiBench:I | grep -q "nav loop done" && break; sleep 2
  done
  adb_ logcat -d -s MauiBench:I > "$out/nav-$v.txt"
done

python3 -I - "$out" "$runs" <<'PY'
import os, re, statistics, sys
out, runs = sys.argv[1], int(sys.argv[2])
rows = [l.rstrip("\n").split("\t") for l in open(os.path.join(out, "raw.tsv")) if l.strip()]
def ms(v):
    # "752" (am start) or "1s989ms" / "781ms" (Fully drawn).
    m = re.fullmatch(r"(?:(\d+)s)?(\d+)(?:ms)?", v.strip())
    return int(m.group(1) or 0) * 1000 + int(m.group(2)) if m else None
def med(vals):
    nums = [n for n in (ms(v) for v in vals) if n is not None]
    return f"{statistics.median(nums):.0f}" if nums else "NA"
def gfx(v, sc):
    t = open(os.path.join(out, f"gfx-{v}-{sc}.txt"), errors="replace").read()
    jank = re.search(r"Janky frames: \d+ \(([\d.]+)%\)", t)
    p = {k: re.search(rf"{k}th percentile: (\d+)ms", t) for k in ("50", "90", "99")}
    total = re.search(r"Total frames rendered: (\d+)", t)
    return (jank.group(1) if jank else "NA", *(p[k].group(1) if p[k] else "NA" for k in ("50", "90", "99")),
            total.group(1) if total else "NA")
def pss(v, sc):
    t = open(os.path.join(out, f"mem-{v}-{sc}.txt"), errors="replace").read()
    m = re.search(r"TOTAL PSS:\s+(\d+)", t) or re.search(r"\n\s+TOTAL\s+(\d+)", t)
    return f"{int(m.group(1)) // 1024}" if m else "NA"
print(f"\n| Scenario | Backend | First frame ms (median of {runs}) | Content shown ms | Janky % | p50 / p90 / p99 ms | Frames | PSS MB |")
print("|---|---|---|---|---|---|---|---|")
for sc in ("feed-stack", "feed-grid", "form"):
    for v in ("compose", "stock"):
        sel = [r for r in rows if r[0] == v and r[1] == sc]
        j, p50, p90, p99, n = gfx(v, sc)
        print(f"| {sc} | {v} | {med([r[3] for r in sel])} | {med([r[4] for r in sel])} | {j} | {p50} / {p90} / {p99} | {n} | {pss(v, sc)} |")
print("\nNavigation loop (push/pop):")
for v in ("compose", "stock"):
    t = open(os.path.join(out, f"nav-{v}.txt"), errors="replace").read()
    for line in t.splitlines():
        if "MauiBench" in line and ("growth" in line or "after" in line or "before" in line):
            print(f"  {v}: {line.split('MauiBench: ', 1)[-1]}")
PY
