#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
case "${1:-apk}" in
    apk) method=BuildAndroid; output=Builds/Spades.apk ;;
    aab) method=BuildAndroidBundle; output=Builds/Spades.aab ;;
    *) echo "Usage: bash scripts/build-android.sh [apk|aab]" >&2; exit 2 ;;
esac
version=$(awk '/^m_EditorVersion:/{print $2}' ProjectSettings/ProjectVersion.txt)
unity="${UNITY_EDITOR:-$HOME/Unity/Hub/Editor/$version/Editor/Unity}"
if [[ ! -x "$unity" ]]; then
    echo "Set UNITY_EDITOR to the Unity $version executable." >&2
    exit 1
fi
mkdir -p Builds
results="$PWD/Builds/editmode.xml"
rm -f "$results"
args=(-batchmode -nographics -projectPath "$PWD" -buildTarget Android)
"$unity" "${args[@]}" -runTests -testPlatform EditMode -assemblyNames Spades.Tests.EditMode \
    -testResults "$results" -logFile "$PWD/Builds/tests.log"
python3 - "$results" <<'PY'
import sys
from xml.etree import ElementTree
root = ElementTree.parse(sys.argv[1]).getroot()
if not root.findall(".//test-case") or root.get("result") != "Passed":
    sys.exit("EditMode tests did not pass. See Builds/editmode.xml.")
PY
"$unity" "${args[@]}" -quit -executeMethod Spades.Editor.SpadesSceneBuilder."$method" \
    -logFile "$PWD/Builds/android.log"
test -s "$output"
echo "Built $PWD/$output"
