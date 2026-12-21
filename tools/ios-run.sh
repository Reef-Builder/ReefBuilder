#!/usr/bin/env bash
# Build Reef Builder and run it on a USB- or Wi-Fi-paired iPhone.
#
#   tools/ios-run.sh            Unity build + Xcode build + install + launch
#   tools/ios-run.sh --xcode    skip the Unity step (native/Xcode-only change, or a rerun)
#
# Needs: a current Xcode (selected with xcode-select, or DEVELOPER_DIR), signed in to an Apple
# account (Xcode > Settings > Accounts), and REEF_APPLE_TEAM_ID set to that account's team ID.
# The iPhone needs Developer Mode on (Settings > Privacy & Security) and must trust this Mac.
# Optional: REEF_IPHONE=<device name or identifier> when more than one device is connected.
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
UNITY="${UNITY:-$HOME/.unity/bin/unity}"
XCPROJ="$ROOT/Builds/iOS/Unity-iPhone.xcodeproj"
DERIVED="$ROOT/Builds/iOS-derived"
BUNDLE_ID="com.reef.reefbuilder"

: "${REEF_APPLE_TEAM_ID:?Set REEF_APPLE_TEAM_ID to your Apple team ID (Xcode > Settings > Accounts)}"

step() { printf '\n==> %s\n' "$*"; }

if [[ "${1:-}" != "--xcode" ]]; then
  step "Unity: writing Xcode project to Builds/iOS"
  if "$UNITY" status --project-path "$ROOT" >/dev/null 2>&1; then
    # An Editor has this project open: build through it (the project can't be opened twice).
    out="$("$UNITY" command script eval --caller plugin --skill unity-cli --timeout 1800 \
      'return ReefBuilder.Builds.BuildIOS();')"
    echo "$out"
    [[ "$out" == *"iOS build Succeeded"* ]] || { echo "Unity build failed"; exit 1; }
  else
    "$UNITY" build --target iOS --execute-method ReefBuilder.Builds.BuildIOSBatch "$ROOT"
  fi
fi

step "Xcode: building Unity-iPhone (Debug)"
xcodebuild -project "$XCPROJ" -scheme Unity-iPhone -configuration Debug \
  -destination 'generic/platform=iOS' -derivedDataPath "$DERIVED" \
  -allowProvisioningUpdates DEVELOPMENT_TEAM="$REEF_APPLE_TEAM_ID" CODE_SIGN_STYLE=Automatic \
  -quiet build

APP="$DERIVED/Build/Products/Debug-iphoneos/ReefBuilder.app"
[[ -d "$APP" ]] || APP="$(ls -d "$DERIVED"/Build/Products/Debug-iphoneos/*.app | head -1)"

DEVICE="${REEF_IPHONE:-}"
if [[ -z "$DEVICE" ]]; then
  DEVICE="$(xcrun devicectl list devices 2>/dev/null | awk '/iPhone/ && /(available|connected)/ {print $3; exit}')"
fi
[[ -n "$DEVICE" ]] || { echo "No iPhone found. Connect one, or set REEF_IPHONE."; xcrun devicectl list devices; exit 1; }

step "Installing on $DEVICE"
xcrun devicectl device install app --device "$DEVICE" "$APP"

step "Launching $BUNDLE_ID"
xcrun devicectl device process launch --device "$DEVICE" --terminate-existing "$BUNDLE_ID"
