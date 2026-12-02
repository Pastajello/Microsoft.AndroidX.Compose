#!/usr/bin/env bash
# Layout conformance: renders perf/MauiBench's "layout" page with the Compose
# backend and with stock MAUI on a connected device, dumps both accessibility
# trees and compares element bounds by AutomationId (relative to the "anchor"
# element, in dp). See docs/maui-performance.md#layout-conformance.
#
# Usage: scripts/maui-layout-diff.sh [-s <adb serial>] [--build] [--tolerance DP]
set -uo pipefail
repo="$(cd "$(dirname "$0")/.." && pwd)"
serial=""; build=false; tolerance=1.0
while [[ $# -gt 0 ]]; do
  case "$1" in
    -s) serial="$2"; shift 2 ;;
    --build) build=true; shift ;;
    --tolerance) tolerance="$2"; shift 2 ;;
    *) echo "unknown argument $1" >&2; exit 2 ;;
  esac
done
command -v adb >/dev/null || export PATH="$ANDROID_HOME/platform-tools:$PATH"
adb_() { if [[ -n "$serial" ]]; then adb -s "$serial" "$@" </dev/null; else adb "$@" </dev/null; fi; }
out="${MAUI_LAYOUT_OUT:-$repo/artifacts/maui-layout}"; mkdir -p "$out"

if $build; then
  for cb in true false; do
    dotnet build "$repo/perf/MauiBench" -c Release -p:ComposeBackend=$cb -p:AndroidPackageFormat=apk -v minimal </dev/null \
      | grep -E " error |Build succeeded" | sort -u
    v=$([[ $cb == true ]] && echo compose || echo stock)
    adb_ install -r "$repo/perf/MauiBench/bin/Release/$v/net11.0-android/net.compose.bench.$v-Signed.apk" | tail -1
  done
fi

density="$(adb_ shell wm density | grep -o '[0-9]*' | tail -1)"
for v in compose stock; do
  pkg="net.compose.bench.$v"
  act="$(adb_ shell cmd package resolve-activity --brief -c android.intent.category.LAUNCHER "$pkg" | tail -1 | tr -d '\r')"
  adb_ shell am force-stop "$pkg"
  adb_ shell am start -W -n "$act" -e scenario layout >/dev/null
  sleep 3
  adb_ shell uiautomator dump /sdcard/maui-layout.xml >/dev/null
  adb_ shell cat /sdcard/maui-layout.xml > "$out/$v.xml"
done

python3 -I - "$out" "$density" "$tolerance" <<'PY'
import os, re, sys, xml.etree.ElementTree as ET
out, density, tol = sys.argv[1], int(sys.argv[2]), float(sys.argv[3])
scale = density / 160.0
idpat = re.compile(r"^(anchor|[A-Z]\.[\w.]+)$")
def load(v):
    nodes = {}
    for n in ET.parse(os.path.join(out, f"{v}.xml")).iter("node"):
        for key in ("resource-id", "content-desc"):
            val = (n.get(key) or "").split("/")[-1]
            if idpat.match(val):
                b = list(map(int, re.findall(r"\d+", n.get("bounds", ""))))
                if len(b) == 4 and val not in nodes:
                    nodes[val] = b
    return nodes
c, s = load("compose"), load("stock")
if "anchor" not in c or "anchor" not in s:
    print("anchor element not found in one of the dumps", file=sys.stderr); sys.exit(1)
def rel(nodes, k):
    ax, ay = nodes["anchor"][0], nodes["anchor"][1]
    x1, y1, x2, y2 = nodes[k]
    return ((x1 - ax) / scale, (y1 - ay) / scale, (x2 - x1) / scale, (y2 - y1) / scale)
keys = sorted((set(c) | set(s)) - {"anchor"})
rows, bad = [], 0
for k in keys:
    if k not in c or k not in s:
        rows.append((k, "missing in " + ("compose" if k not in c else "stock"), "", "")); bad += 1; continue
    a, b = rel(c, k), rel(s, k)
    diff = [round(x - y, 1) for x, y in zip(a, b)]
    ok = all(abs(d) <= tol for d in diff)
    bad += not ok
    fmt = lambda t: f"x={t[0]:.0f} y={t[1]:.0f} w={t[2]:.0f} h={t[3]:.0f}"
    rows.append((k, "ok" if ok else "DIFF", fmt(a), fmt(b)))
print(f"| Element | Result | Compose (dp) | Stock (dp) |\n|---|---|---|---|")
for r in rows: print("| " + " | ".join(r) + " |")
print(f"\n{len(keys) - bad}/{len(keys)} elements match within {tol} dp (density {density})")
sys.exit(1 if bad else 0)
PY
