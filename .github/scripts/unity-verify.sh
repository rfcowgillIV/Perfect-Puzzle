#!/usr/bin/env bash
# Runs the project's CI entry point inside a GameCI image, then hands back a
# license seat if it took one. Used by .github/workflows/ci.yml.
#   unity-verify.sh <image>
#
# Licensing, in the order the paths are tried.
#
# 1. The .ulf file on its own, no network. 2. A serial plus credentials.
# 3. Credentials alone. 4. Unity's own licensing client, which is the only
#    path that can still take a *Personal* seat: Unity retired offline/manual
#    activation for Personal licences, so license.unity3d.com/manual now
#    answers "offline activation is available only for Enterprise and
#    Industry seats" and a fresh .ulf cannot be obtained for a free account.
#
# ACTIVATION IS JUDGED BY THE LOG, NOT BY THE EXIT CODE. Unity exits 0 from
# an activation that got nothing: on Dec 15 it logged
#   Error: Code 404 ... Found 0 entitlement groups and 0 free entitlements
# and returned success, so this script set licensed=1, skipped all three
# fallbacks, and the build died at the verify step claiming the file was
# machine-bound and the account had 2FA. Neither was true - no login was ever
# attempted. An exit code that can be 0 while the thing failed is not a check.
#
# A seat is only returned if one was actually taken. Personal licences allow a
# small number of simultaneous activations, so a run that dies holding a seat
# costs the next one - and so does a developer machine left signed in to Unity
# Hub, which holds a Personal seat until it signs out.
set -u
image="$1"
mkdir -p unity-logs Builds

# Docker Hub rate-limits anonymous pulls per IP, and GitHub runners share
# addresses, so a second pull of a multi-gigabyte Unity image within the hour
# can come back 429 and kill the run before Unity is even reached. That is a
# queueing problem, not a broken build: wait and ask again.
for attempt in 1 2 3 4; do
  if docker pull -q "$image"; then break; fi
  if [ "$attempt" -eq 4 ]; then
    echo "::error title=Could not pull the Unity image::Docker Hub refused four times (usually 429 Too Many Requests, a shared-runner rate limit). Re-run the job in a little while."
    exit 1
  fi
  pause=$((attempt * 90))
  echo "== Could not pull $image (attempt $attempt of 4). Waiting ${pause}s."
  sleep "$pause"
done

docker run --rm \
  -e UNITY_SERIAL -e UNITY_EMAIL -e UNITY_PASSWORD -e UNITY_LICENSE \
  -e UNITY_METHOD="${UNITY_METHOD:-PerfectPuzzle.EditorTools.ContinuousIntegration.VerifyAndBuild}" \
  -e UNITY_GFX="${UNITY_GFX:--nographics}" \
  -e HOST_UID="$(id -u)" -e HOST_GID="$(id -g)" \
  -v "$GITHUB_WORKSPACE":/work -w /work \
  "$image" \
  bash -c '
    client=/opt/unity/Editor/Data/Resources/Licensing/Client/Unity.Licensing.Client
    mkdir -p /BlankProject/Assets /root/.local/share/unity3d/Unity
    printf "%s" "$UNITY_LICENSE" > /root/.local/share/unity3d/Unity/Unity_lic.ulf

    # A licence attempt counts only if the log shows no refusal. Unity exits 0
    # while holding nothing, so the exit code on its own proves very little.
    refused="No valid Unity Editor license|Found 0 entitlement groups|license activation failed|Failed to login|serial invalid"
    worked() {
      [ "$1" -eq 0 ] || return 1
      [ -f "$2" ] || return 1
      grep -qiE "$refused" "$2" && return 1
      return 0
    }

    try_for_a_seat() {
      echo "== Checking whether the licence file works on its own"
      licensed=0
      unity-editor -batchmode -nographics -quit \
        -projectPath /BlankProject -logFile /work/unity-logs/activate.log
      worked $? /work/unity-logs/activate.log && licensed=1
      [ "$licensed" -eq 1 ] || echo "   the file got no entitlement; trying the other paths"

      :
      if [ "$licensed" -ne 1 ] && [ -n "${UNITY_EMAIL:-}" ] && [ -n "${UNITY_PASSWORD:-}" ]; then
        if [ -n "${UNITY_SERIAL:-}" ]; then
          echo "== Trying the serial from the licence file, with credentials"
          unity-editor -batchmode -nographics -quit -serial "$UNITY_SERIAL" \
            -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
            -projectPath /BlankProject -logFile /work/unity-logs/activate-credentials.log
          worked $? /work/unity-logs/activate-credentials.log && took_a_seat=1
        fi
        if [ "$took_a_seat" -ne 1 ]; then
          echo "== Trying credentials on their own"
          unity-editor -batchmode -nographics -quit \
            -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
            -projectPath /BlankProject -logFile /work/unity-logs/activate-login.log
          worked $? /work/unity-logs/activate-login.log && took_a_seat=1
        fi

        # The Unity licensing client is the only route left to a Personal seat.
        # Its flags are undocumented and Unity has changed them without notice,
        # so read them out of --help rather than assuming they are there.
        if [ "$took_a_seat" -ne 1 ] && [ -x "$client" ]; then
          echo "== Trying the Unity licensing client for a Personal seat"
          help=$("$client" --help 2>&1 || true)
          flags="--activate-ulf --username $UNITY_EMAIL --password $UNITY_PASSWORD"
          case "$help" in *--include-personal*) flags="$flags --include-personal";; esac
          # shellcheck disable=SC2086
          "$client" $flags > /work/unity-logs/activate-personal.log 2>&1
          rc=$?
          cat /work/unity-logs/activate-personal.log
          if [ $rc -eq 0 ] && ! grep -qiE "$refused|error" /work/unity-logs/activate-personal.log; then
            took_a_seat=1
            case "$help" in *--return-ulf*) echo "personal" > /work/unity-logs/seat.kind;; esac
          fi
        fi
      fi

      [ "$licensed" -eq 1 ] || [ "$took_a_seat" -eq 1 ]
    }

    # Unity Hub on a developer machine renews the account Personal activation
    # about every two hours, and for a short window around that renewal there
    # is no free seat for anyone else. On Dec 15 the build that failed landed
    # 17 minutes after one such renewal; the build 19 minutes BEFORE it, on the
    # same image with the same licence file, was green. So a refusal here is
    # usually a moment rather than a state, and the right response is to wait
    # and ask again - not to fail the run and send somebody to read a log.
    licensed=0
    took_a_seat=0
    attempt=1
    while : ; do
      try_for_a_seat && break
      [ "$attempt" -ge 4 ] && break
      pause=$((attempt * 60))
      echo "== No seat free (attempt $attempt of 4). Waiting ${pause}s in case a machine is renewing its activation."
      sleep "$pause"
      attempt=$((attempt + 1))
    done

    echo "== Verifying and building"
    timeout --signal=KILL 5400 unity-editor -batchmode $UNITY_GFX -accept-apiupdate \
      -projectPath /work \
      -executeMethod "$UNITY_METHOD" \
      -logFile /work/unity-logs/verify.log
    code=$?
    echo "$code" > /work/unity-logs/verify.code

    if [ "$took_a_seat" -eq 1 ]; then
      # A seat taken by the licensing client has to be given back the same way;
      # -returnlicense does not know about it. Leaving one held costs the next run.
      if [ -s /work/unity-logs/seat.kind ]; then
        "$client" --return-ulf --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" \
          > /work/unity-logs/return.log 2>&1 || true
      else
        unity-editor -batchmode -nographics -quit -returnlicense \
          -username "$UNITY_EMAIL" -password "$UNITY_PASSWORD" \
          -logFile /work/unity-logs/return.log
      fi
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
  if grep -qiE "No valid Unity Editor license|Failed to login|license activation failed|Found 0 entitlement groups" \
       unity-logs/verify.log unity-logs/activate*.log 2>/dev/null; then
    # Say what the log actually said. The previous version of this message
    # asserted machine binding and two-factor auth without checking either,
    # and sent the next person to a page Unity has since retired.
    why=$(grep -hoiE "Found 0 entitlement groups[^\"]*|serial invalid|Machine bindings don.t match|Failed to login[^\"]*" \
          unity-logs/verify.log unity-logs/activate*.log 2>/dev/null | sort -u | head -3 | tr '\n' ' ')
    echo "::error title=Unity could not get a licence::Unity refused every activation path. What it said: ${why:-see unity-logs/*.log}. Most likely causes, in order: (1) the account's Personal seat is held somewhere else - signing out of Unity Hub on your Macs returns it, and is free; (2) the UNITY_LICENSE .ulf has lapsed - note that Unity has retired offline activation for Personal licences, so license.unity3d.com/manual can no longer issue a replacement for a free account; (3) UNITY_EMAIL / UNITY_PASSWORD are wrong, or the account has two-factor auth, which blocks headless login. Check unity-logs/activate*.log for which path got closest."
  fi

  msg=$(grep -E "error CS[0-9]+|\[CI\] error|BuildFailedException|Exception:|licens|Failed to" \
        unity-logs/verify.log 2>/dev/null | sort -u | head -60 | sed 's/%/%25/g' | awk '{printf "%s%%0A", $0}')
  echo "::error title=Verify failed (exit $code)::${msg:0:60000}"
  exit 1
fi
