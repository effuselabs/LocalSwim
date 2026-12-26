#!/bin/bash
# For GitHub's throwaway Macs only. Gives or takes away LocalSwim's Accessibility permission by editing the system's list,
# which a real Mac does not allow. People turn it on in System Settings.
# ci-permission.sh certificate | grant | revoke
set -euo pipefail
[ "${GITHUB_ACTIONS:-}" = true ] || { echo "Only for GitHub's Macs."; exit 1; }
cd "$(dirname "$0")/.."
id=io.github.effuselabs.localswim.prototype
edit() { sudo sqlite3 -cmd ".timeout 20000" "/Library/Application Support/com.apple.TCC/TCC.db" "$1"; sudo killall tccd || true; sleep 2; }
case "$1" in
  certificate) # A made-up certificate, so the app has an identity that lasts from one build to the next.
    d=$(mktemp -d)
    openssl req -x509 -newkey rsa:2048 -nodes -keyout "$d/k.pem" -out "$d/c.pem" -days 2 -subj "/CN=LocalSwim CI" \
      -addext "keyUsage=critical,digitalSignature" -addext "extendedKeyUsage=critical,codeSigning" 2>/dev/null
    /usr/bin/openssl pkcs12 -export -inkey "$d/k.pem" -in "$d/c.pem" -out "$d/c.p12" -passout pass:ci
    security create-keychain -p ci ci.keychain
    security unlock-keychain -p ci ci.keychain
    security set-keychain-settings ci.keychain # No time limit. A locked keychain would wait for a password.
    security import "$d/c.p12" -k ci.keychain -P ci -T /usr/bin/codesign
    security set-key-partition-list -S apple-tool:,apple: -s -k ci ci.keychain >/dev/null
    security list-keychains -d user -s ci.keychain login.keychain
    rm -r "$d" ;;
  grant)
    pkill -x universalAccessAuthWarn || true # The request from the test without permission may still be open.
    d=$(mktemp -d)
    codesign -d -r- LocalSwim.app 2>/dev/null | sed 's/^# //; s/^designated => //' > "$d/r.txt"
    csreq -r "$d/r.txt" -b "$d/r.bin"
    edit "INSERT OR REPLACE INTO access(service,client,client_type,auth_value,auth_reason,auth_version,csreq,indirect_object_identifier,flags,last_modified) VALUES('kTCCServiceAccessibility','$id',0,2,4,1,X'$(xxd -p "$d/r.bin" | tr -d '\n')','UNUSED',0,$(date +%s));"
    rm -r "$d" ;;
  revoke) sudo tccutil reset Accessibility "$id" ;; # Apple's own tool, so running programs are told, as they are by System Settings.
esac
