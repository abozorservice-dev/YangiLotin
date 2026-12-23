#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROOT_DIR="$(cd "$SCRIPT_DIR/.." && pwd)"
BUILD_DIR="$SCRIPT_DIR/build"
DIST_DIR="$ROOT_DIR/dist"
APP_NAME="YangiLotin"
APP_BUNDLE="$BUILD_DIR/$APP_NAME.app"
DMG_PATH="$DIST_DIR/$APP_NAME-macOS.dmg"

rm -rf "$BUILD_DIR"
mkdir -p "$BUILD_DIR" "$DIST_DIR"
mkdir -p "$APP_BUNDLE/Contents/MacOS" "$APP_BUNDLE/Contents/Resources"

SOURCES=(
  "$SCRIPT_DIR/Sources/ConverterEngine.swift"
  "$SCRIPT_DIR/Sources/AppSettings.swift"
  "$SCRIPT_DIR/Sources/KeyboardTap.swift"
  "$SCRIPT_DIR/Sources/OSDWindowController.swift"
  "$SCRIPT_DIR/Sources/GuideWindowController.swift"
  "$SCRIPT_DIR/Sources/AppDelegate.swift"
  "$SCRIPT_DIR/Sources/main.swift"
)

# main.swift has top-level entry code, so compile without -parse-as-library
SWIFT_FLAGS=(
  -O
  -framework Cocoa
  -framework Carbon
  -framework ApplicationServices
  -framework ServiceManagement
)

echo "==> Compiling arm64 (Apple Silicon)..."
swiftc -target arm64-apple-macos12.0 "${SWIFT_FLAGS[@]}" "${SOURCES[@]}" -o "$BUILD_DIR/${APP_NAME}-arm64"

echo "==> Compiling x86_64 (Intel)..."
swiftc -target x86_64-apple-macos12.0 "${SWIFT_FLAGS[@]}" "${SOURCES[@]}" -o "$BUILD_DIR/${APP_NAME}-x86_64"

echo "==> Creating Universal Binary..."
lipo -create "$BUILD_DIR/${APP_NAME}-arm64" "$BUILD_DIR/${APP_NAME}-x86_64" -output "$APP_BUNDLE/Contents/MacOS/$APP_NAME"
chmod +x "$APP_BUNDLE/Contents/MacOS/$APP_NAME"

echo "==> Packaging $APP_NAME.app bundle..."
cp "$SCRIPT_DIR/Info.plist" "$APP_BUNDLE/Contents/Info.plist"
cp "$ROOT_DIR/assets/macos/AppIcon.icns" "$APP_BUNDLE/Contents/Resources/AppIcon.icns"
cp "$ROOT_DIR/assets/macos/logo_256.png" "$APP_BUNDLE/Contents/Resources/logo_256.png"

echo "==> Ad-hoc code signing..."
codesign --force --deep --sign - "$APP_BUNDLE"

echo "==> Building DMG installer..."
DMG_STAGE="$BUILD_DIR/dmg-stage"
rm -rf "$DMG_STAGE"
mkdir -p "$DMG_STAGE"
cp -R "$APP_BUNDLE" "$DMG_STAGE/"
ln -s /Applications "$DMG_STAGE/Applications"

rm -f "$DMG_PATH"
hdiutil create \
  -volname "$APP_NAME" \
  -srcfolder "$DMG_STAGE" \
  -ov \
  -format UDZO \
  "$DMG_PATH"

echo "==> Done!"
echo "    App: $APP_BUNDLE"
echo "    DMG: $DMG_PATH"
