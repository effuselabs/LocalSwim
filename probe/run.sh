cd probe; swiftc probe.swift -o probe
s() { echo "== $*"; "$@"; }
mkdir -p /tmp/work; echo a > /tmp/work/report-1.txt; echo b > /tmp/work/report-2.txt
printf '<title>T</title><label for=a>Full name</label><input id=a><button>Submit</button>' > /tmp/work/f.html
(cd /tmp/work && python3 -m http.server 8123 --bind 127.0.0.1 >/tmp/http.log 2>&1 &)
app() { mkdir -p $1.app/Contents/MacOS; cp probe $1.app/Contents/MacOS/$1
echo "<plist version=\"1.0\"><dict><key>CFBundleIdentifier</key><string>io.localswim.$1</string><key>CFBundleExecutable</key><string>$1</string><key>CFBundlePackageType</key><string>APPL</string><key>LSUIElement</key><true/></dict></plist>" > $1.app/Contents/Info.plist; }
echo '<plist version="1.0"><dict><key>com.apple.security.app-sandbox</key><true/></dict></plist>' > sb.ent
app SB; codesign -f -s - --entitlements sb.ent SB.app
s ./probe --seatbelt leak
SB=SB.app/Contents/MacOS/SB
s $SB files /tmp/work/report-1.txt
s $SB textedit
s $SB finder /tmp/work
s $SB openurl http://127.0.0.1:8123/leak-from-appsandbox
s ./probe --seatbelt openurl http://127.0.0.1:8123/leak-from-seatbelt
sleep 6; cat /tmp/http.log
s ./probe chrome http://127.0.0.1:8123/f.html
s $SB chrome http://127.0.0.1:8123/f.html
ls -d /tmp/prof-*
# Permission across an update: ad-hoc against a self-signed certificate
P=pw; openssl req -x509 -newkey rsa:2048 -nodes -keyout k.pem -out c.pem -days 30 -subj "/CN=LocalSwim Test" -addext "keyUsage=critical,digitalSignature" -addext "extendedKeyUsage=critical,codeSigning" 2>/dev/null
/usr/bin/openssl pkcs12 -export -inkey k.pem -in c.pem -out c.p12 -passout pass:$P
security create-keychain -p $P t.keychain; security unlock-keychain -p $P t.keychain; security import c.p12 -k t.keychain -P $P -T /usr/bin/codesign
security set-key-partition-list -S apple-tool:,apple: -s -k $P t.keychain >/dev/null; security list-keychains -d user -s t.keychain login.keychain
security find-identity t.keychain
upd() { # name identity
 app $1; codesign -f -s "$2" $1.app; codesign -d -r- $1.app 2>&1 | tail -1
 codesign -d -r- $1.app 2>/dev/null | sed 's/^# //;s/designated => //' > r.txt; csreq -r r.txt -b r.bin; X=$(xxd -p r.bin | tr -d '\n')
 sudo sqlite3 -cmd ".timeout 10000" "/Library/Application Support/com.apple.TCC/TCC.db" "INSERT OR REPLACE INTO access(service,client,client_type,auth_value,auth_reason,auth_version,csreq,indirect_object_identifier,flags,last_modified) VALUES('kTCCServiceAccessibility','io.localswim.$1',0,2,4,1,X'$X','UNUSED',0,$(date +%s));"
 sudo killall tccd; sleep 2; open -n --stdout /tmp/$1.1 $1.app --args trust; sleep 3; echo "$1 version 1: $(cat /tmp/$1.1)"
 echo 'print("")' > /dev/null; sed 's/print("?")/print("version 2")/' probe.swift > p2.swift; [ -f probe2 ] || swiftc p2.swift -o probe2; cp probe2 $1.app/Contents/MacOS/$1; codesign -f -s "$2" $1.app
 open -n --stdout /tmp/$1.2 $1.app --args trust; sleep 3; echo "$1 version 2: $(cat /tmp/$1.2)"; }
upd adhoc -; upd certd "LocalSwim Test"
exit 0
