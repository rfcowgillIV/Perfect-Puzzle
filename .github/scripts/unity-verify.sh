#!/usr/bin/env bash
# Runs the project's CI entry point inside a GameCI image, then always hands the
# license seat back. Used by .github/workflows/ci.yml.
#   unity-verify.sh <image>
#
# The license is returned even when the build fails. Personal licenses allow a
# small number of simultaneous activations, so a run that dies holding a seat
# costs the next one.
set -u
image="$1"
mkdir -p unity-logs Builds

docker pull -q "$image"

docker run --rm \
  -e UNITY_SERIAL -e UNITY_EMAIL -e UNITY_PASSWORD -e UNITY_LICENSE \
  -e HOST_UID="$(id -u)" -e HOST_GID="$(id -g)" \
  -v "$GITHUB_WORKSPACE":/work -w /work \
  "$image" \
  bash -c '
    mkdir -p /BlankProject/Assets /root/.local/share/unity3d/Unity
    printf "%s" "$UNITY_LICENSE" > /root/.local/share/unity3d/Unity/Unity_lic.ulf

    act=1
    if [ -n "${UNITY_SERIAL:-}" ]; then
      unity-editor -batchmode -nographics -quit -serial "$UNITY_SERIAL" \
        -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
        -projectPath /BlankProject -logFile /work/unity-logs/activate.log
      act=$?
    fi
    if [ $act -ne 0 ]; then
      unity-editor -batchmode -nographics -quit \
        -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
        -projectPath /BlankProject -logFile /work/unity-logs/activate.log
    fi

    echo "== Verifying and building"
    timeout --signal=KILL 5400 unity-editor -batchmode -nographics -accept-apiupdate \
      -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
      -projectPath /work \
      -executeMethod PerfectPuzzle.EditorTools.ContinuousIntegration.VerifyAndBuild \
      -logFile /work/unity-logs/verify.log
    code=$?
    echo "$code" > /work/unity-logs/verify.code

    unity-editor -batchmode -nographics -quit -returnlicense \
      -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
      -logFile /work/unity-logs/return.log
    rm -f /root/.local/share/unity3d/Unity/Unity_lic.ulf
    chown -R "$HOST_UID:$HOST_GID" /work
  '

code=$(cat unity-logs/verify.code 2>/dev/null || echo 98)

# Always surface what the project itself said, pass or fail: the [CI] lines are
# the readable summary and are far easier to scan than 40k lines of Unity log.
grep -E "\[CI\]" unity-logs/verify.log 2>/dev/null | sed 's/^.*\[CI\]/[CI]/' | head -60 || true

if [ "$code" != "0" ]; then
  msg=$(grep -E "error CS[0-9]+|\[CI\] error|BuildFailedException|Exception:|licens|Failed to" \
        unity-logs/verify.log 2>/dev/null | sort -u | head -60 | sed 's/%/%25/g' | awk '{printf "%s%%0A", $0}')
  echo "::error title=Verify failed (exit $code)::${msg:0:60000}"
  exit 1
fi
