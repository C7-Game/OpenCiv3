#!/usr/bin/env bash
#
# Step 4: package the notarized .app together with the game data.
#
# The zip contains one top-level folder with the .app and the Assets/Text/Lua
# directories next to it, which is the layout GamePaths expects on macOS.
# Always package after notarize-app.sh so the stapled ticket is included.
#
# Usage: scripts/macos/package-zip.sh [app path] [output.zip]
# Env:   BUILD_FOLDER_NAME  name of the top-level folder inside the zip

source "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/common.sh"

APP="${1:-${DEFAULT_BUILD_DIR}/${APP_NAME}.app}"
OUT_ZIP="${2:-${DEFAULT_BUILD_DIR}/${APP_NAME}-macos.zip}"
FOLDER_NAME="${BUILD_FOLDER_NAME:-${APP_NAME}-macos}"

[[ -d "${APP}" ]] || die "no app bundle at ${APP}"
[[ -d "${APP}/Contents/MacOS" ]] || die "${APP} is not an .app bundle"

xcrun stapler validate "${APP}" >/dev/null 2>&1 || warn "app is not stapled; the zip will not open cleanly on other Macs"

STAGE_ROOT="$(mktemp -d)"
trap 'rm -rf "${STAGE_ROOT}"' EXIT
STAGE="${STAGE_ROOT}/${FOLDER_NAME}"
mkdir -p "${STAGE}"

log "Staging ${APP}"
ditto "${APP}" "${STAGE}/${APP_NAME}.app"

log "Generating asset credits"
if [[ -f "${REPO_ROOT}/.github/scripts/generate_asset_credits.py" ]]; then
	python3 "${REPO_ROOT}/.github/scripts/generate_asset_credits.py" "${PROJECT_DIR}" \
		|| die "could not generate Text/asset_credits.md"
else
	die "asset credits generator not found"
fi

log "Copying game data next to the app bundle"
for entry in Assets Text Lua; do
	[[ -d "${PROJECT_DIR}/${entry}" ]] || die "missing ${PROJECT_DIR}/${entry}"
	ditto "${PROJECT_DIR}/${entry}" "${STAGE}/${entry}"
done
rm -rf "${STAGE}/Assets/.git" "${STAGE}/Assets/.gitignore" "${STAGE}/Assets/.gitattributes"
find "${STAGE}" -name '.DS_Store' -delete

cp "${REPO_ROOT}/LICENSE" "${STAGE}/LICENSE"
if [[ -f "${REPO_ROOT}/NOTICE.md" ]]; then
	cp "${REPO_ROOT}/NOTICE.md" "${STAGE}/Text/NOTICE.md"
fi

cat >"${STAGE}/README.txt" <<'EOF'
OpenCiv3 for macOS
==================

Keep this folder together. OpenCiv3.app needs the Assets, Text and Lua
folders next to it:

    OpenCiv3-macos/
      OpenCiv3.app
      Assets/
      Lua/
      Text/

Start the game by double-clicking OpenCiv3.app inside this folder. If you
move the .app on its own (for example to /Applications), it will not find
its game data and will not start.

OpenCiv3 uses the artwork and rules from the original Civilization III.
Set your Civilization III install folder in Preferences on first launch.

Requires macOS 11 or newer on Apple Silicon, or macOS 10.15 or newer on
Intel Macs.
EOF

log "Creating ${OUT_ZIP}"
mkdir -p "$(dirname "${OUT_ZIP}")"
rm -f "${OUT_ZIP}"
ditto -c -k --keepParent --norsrc --noextattr "${STAGE}" "${OUT_ZIP}"

log "Packaged $(du -sh "${OUT_ZIP}" | cut -f1): ${OUT_ZIP}"
unzip -l "${OUT_ZIP}" | sed -n '1,12p'
