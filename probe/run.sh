set -x
sw_vers; sysctl hw.memsize hw.ncpu; csrutil status
cd probe; swiftc -O probe.swift -o probe 2>&1 | grep -E "error|warning: unre" ; ls -la probe
s() { echo "::group::$*"; "$@"; echo "::endgroup::"; }
s ./probe front; s ./probe trust; s ./probe pointer
s ./probe leak
s ./probe --seatbelt leak
# App Sandbox, no network permission
mkdir -p SB.app/Contents/MacOS; cp probe SB.app/Contents/MacOS/SB
cat > SB.app/Contents/Info.plist <<'P'
<plist version="1.0"><dict><key>CFBundleIdentifier</key><string>io.localswim.sb</string><key>CFBundleExecutable</key><string>SB</string><key>CFBundlePackageType</key><string>APPL</string></dict></plist>
P
cat > sb.ent <<'P'
<plist version="1.0"><dict><key>com.apple.security.app-sandbox</key><true/></dict></plist>
P
codesign -f -s - --entitlements sb.ent SB.app
s SB.app/Contents/MacOS/SB leak
# Own app identity, not granted
mkdir -p PL.app/Contents/MacOS; cp probe PL.app/Contents/MacOS/PL
sed 's/io.localswim.sb/io.localswim.pl/;s/>SB</>PL</' SB.app/Contents/Info.plist > PL.app/Contents/Info.plist
codesign -f -s - PL.app
open -W -n --stdout /tmp/o1 PL.app --args trust; cat /tmp/o1
s ./probe textedit
s ./probe --seatbelt textedit
mkdir -p /tmp/work; echo a > /tmp/work/report-1.txt; echo b > /tmp/work/report-2.txt
s ./probe finder /tmp/work
printf '<title>T</title><label for=a>Full name</label><input id=a><label for=d>Day</label><select id=d><option value="">Choose one<option>Monday<option>Friday</select><label for=c>Comments</label><textarea id=c></textarea><button>Submit</button>' > /tmp/work/f.html
(cd /tmp/work && python3 -m http.server 8123 --bind 127.0.0.1 >/dev/null 2>&1 &) ; sleep 1
s ./probe chrome http://127.0.0.1:8123/f.html
s ./probe --seatbelt chrome http://127.0.0.1:8123/f.html
screencapture -x /tmp/s.png; ls -la /tmp/s.png
exit 0
