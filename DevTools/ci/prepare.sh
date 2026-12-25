#!/bin/sh
# puts the helpers the GitHub machine needs into Assets (never committed there). "play" adds the self-playing test.
set -e
mkdir -p Assets/CiOnly/Editor
cp DevTools/ci/CiBuild.cs Assets/CiOnly/Editor/
[ "$1" = play ] && cp DevTools/ci/PlayCheck.cs Assets/CiOnly/
# the iOS image has no Android module; PawRelease.cs only names this one Android type
echo 'namespace UnityEditor.Android { public static class AndroidPlatformIconKind { public static readonly UnityEditor.PlatformIconKind Adaptive = null; } }' > Assets/CiOnly/Editor/AndroidStandIn.cs
