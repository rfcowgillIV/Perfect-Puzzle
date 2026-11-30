#!/usr/bin/env bash
# Runs the project's CI entry point inside a GameCI image, then hands back a
# license seat if it took one. Used by .github/workflows/ci.yml.
#   unity-verify.sh <image>
#
# Licensing order matters here, and it is the opposite of what it was.
#
# The license file is tried ON ITS OWN first, with no username or password.
# That is the path that works for a license obtained for CI (see
# .github/workflows/license-request.yml): Unity reads Unity_lic.ulf from disk
# and never touches the network. Credentials are only a fallback, because
# batchmode login fails outright on any Unity account with two-factor
# authentication, and failing there used to mask a licence that was fine.
#
# A seat is only returned if one was actually taken. Personal licenses allow a
# small number of simultaneous activations, so a run that dies holding a seat
# costs the next one - but a file-based licence takes no seat, and
# -returnlicense needs the very credentials that may have failed above.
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

    echo "== Checking whether the licence file works on its own"
    licensed=0
    unity-editor -batchmode -nographics -quit \
      -projectPath /BlankProject -logFile /work/unity-logs/activate.log && licensed=1

    took_a_seat=0
    if [ "$licensed" -ne 1 ] && [ -n "${UNITY_EMAIL:-}" ] && [ -n "${UNITY_PASSWORD:-}" ]; then
      echo "== Licence file was not accepted on its own; falling back to credentials"
      if [ -n "${UNITY_SERIAL:-}" ]; then
        unity-editor -batchmode -nographics -quit -serial "$UNITY_SERIAL" \
          -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
          -projectPath /BlankProject -logFile /work/unity-logs/activate-credentials.log \
          && took_a_seat=1
      fi
      if [ "$took_a_seat" -ne 1 ]; then
        unity-editor -batchmode -nographics -quit \
          -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
          -projectPath /BlankProject -logFile /work/unity-logs/activate-credentials.log \
          && took_a_seat=1
      fi
    fi

    echo "== Verifying and building"
    timeout --signal=KILL 5400 unity-editor -batchmode -nographics -accept-apiupdate \
      -projectPath /work \
      -executeMethod PerfectPuzzle.EditorTools.ContinuousIntegration.VerifyAndBuild \
      -logFile /work/unity-logs/verify.log
    code=$?
    echo "$code" > /work/unity-logs/verify.code

    if [ "$took_a_seat" -eq 1 ]; then
      unity-editor -batchmode -nographics -quit -returnlicense \
        -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
        -logFile /work/unity-logs/return.log
    fi
    rm -f /root/.local/share/unity3d/Unity/Unity_lic.ulf
    chown -R "$HOST_UID:$HOST_GID" /work
  '

code=$(cat unity-logs/verify.code 2>/dev/null || echo 98)

# Always surface what the project itself said, pass or fail: the [CI] lines are
# the readable summary and are far easier to scan than 40k lines of Unity log.
grep -E "\[CI\]" unity-logs/verify.log 2>/dev/null | sed 's/^.*\[CI\]/[CI]/' | head -60 || true

if [ "$code" != "0" ]; then
  # A licensing failure has a specific remedy, and saying so beats making the
  # next person work it out from a wall of Unity log a second time.
  if grep -qiE "No valid Unity Editor license|Failed to login|license activation failed" \
       unity-logs/verify.log unity-logs/activate.log unity-logs/activate-credentials.log 2>/dev/null; then
    echo "::error title=Unity could not get a licence::The UNITY_LICENSE file was not accepted in the container and credential login did not work either. A licence copied from a developer's own machine is bound to that machine, and batchmode login fails on accounts with two-factor auth. Run the 'Request a CI licence file' workflow, upload the .alf it produces at https://license.unity3d.com/manual, and paste the .ulf you get back over the UNITY_LICENSE secret."
  fi

  msg=$(grep -E "error CS[0-9]+|\[CI\] error|BuildFailedException|Exception:|licens|Failed to" \
        unity-logs/verify.log 2>/dev/null | sort -u | head -60 | sed 's/%/%25/g' | awk '{printf "%s%%0A", $0}')
  echo "::error title=Verify failed (exit $code)::${msg:0:60000}"
  exit 1
fi
