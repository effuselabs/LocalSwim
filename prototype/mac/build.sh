#!/bin/bash
# Builds prototype/LocalSwim.app on a Mac. Needs the .NET 10 SDK and Apple's command line tools (xcode-select --install).
# SIGN_AS can name a certificate. Without one, macOS forgets the Accessibility permission after every build.
set -euo pipefail
cd "$(dirname "$0")/.."
app=LocalSwim.app
rm -rf "$app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
xcrun swiftc -swift-version 5 -O -target arm64-apple-macos26.0 mac/*.swift -o "$app/Contents/MacOS/LocalSwim"
cat > "$app/Contents/Info.plist" <<'PLIST'
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0"><dict>
  <key>CFBundleIdentifier</key><string>io.github.effuselabs.localswim.prototype</string>
  <key>CFBundleName</key><string>LocalSwim</string>
  <key>CFBundleExecutable</key><string>LocalSwim</string>
  <key>CFBundlePackageType</key><string>APPL</string>
  <key>CFBundleShortVersionString</key><string>0.0.1</string>
  <key>LSMinimumSystemVersion</key><string>26.0</string>
  <key>LSUIElement</key><true/>
</dict></plist>
PLIST
dotnet publish src/LocalSwim.Agent -c Release -r osx-arm64 --self-contained -o "$app/Contents/Resources/controller" --nologo -v quiet
codesign --force --sign "${SIGN_AS:--}" "$app/Contents/Resources/controller/localswim"
codesign --force --sign "${SIGN_AS:--}" "$app"
echo "Built $app"
