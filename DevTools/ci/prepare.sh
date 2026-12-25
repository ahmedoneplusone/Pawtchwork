#!/bin/sh
# puts the helpers the GitHub machine needs into Assets (never committed there). "play" adds the self-playing test.
set -e
mkdir -p Assets/CiOnly/Editor
cp DevTools/ci/CiBuild.cs Assets/CiOnly/Editor/
[ "$1" = play ] && cp DevTools/ci/PlayCheck.cs Assets/CiOnly/
# the iOS image has no Android module; PawRelease.cs only names this one Android type
echo 'namespace UnityEditor.Android { public static class AndroidPlatformIconKind { public static readonly UnityEditor.PlatformIconKind Adaptive = null; } }' > Assets/CiOnly/Editor/AndroidStandIn.cs
# [concept] in the commit message: try an idea on this machine's copy only (now: smaller waiting cats, so the mat gets bigger)
if [ "$CONCEPT" = true ]; then
  sed -i 's/float\[\] scales = { 1f };/float[] scales = { 1f, 0.9f, 0.8f, 0.7f };/' Assets/Pawtchwork/Scripts/GameController.cs
  grep -n 'float\[\] scales' Assets/Pawtchwork/Scripts/GameController.cs
fi
