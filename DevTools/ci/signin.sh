#!/bin/sh
# signs in to Unity with the repository secrets; the logs are public, so long numbers (the seat) are blanked
CLIENT=$(find /opt/unity -type f -name Unity.Licensing.Client | head -1)
[ -n "$CLIENT" ] && [ -n "$UNITY_EMAIL" ] && [ -n "$UNITY_PASSWORD" ] || { echo "::error::no licensing client or empty secrets"; exit 1; }
rc=0
"$CLIENT" --activate-all --include-personal --username "$UNITY_EMAIL" --password "$UNITY_PASSWORD" > /tmp/lic.txt 2>&1 || rc=$?
sed -E 's/[0-9]{8,}/***/g' /tmp/lic.txt
rm -f /tmp/lic.txt
exit $rc
