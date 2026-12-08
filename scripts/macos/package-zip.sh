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

log "Copying game data next to the app bundle"
for entry in Assets Text Lua; do
	[[ -d "${PROJECT_DIR}/${entry}" ]] || die "missing ${PROJECT_DIR}/${entry}"
	ditto "${PROJECT_DIR}/${entry}" "${STAGE}/${entry}"
done
rm -rf "${STAGE}/Assets/.git" "${STAGE}/Assets/.gitignore" "${STAGE}/Assets/.gitattributes"

cp "${REPO_ROOT}/LICENSE" "${STAGE}/LICENSE"
if [[ -f "${REPO_ROOT}/NOTICE.md" ]]; then
	cp "${REPO_ROOT}/NOTICE.md" "${STAGE}/Text/NOTICE.md"
fi

log "Creating ${OUT_ZIP}"
mkdir -p "$(dirname "${OUT_ZIP}")"
rm -f "${OUT_ZIP}"
ditto -c -k --keepParent --norsrc --noextattr "${STAGE}" "${OUT_ZIP}"

log "Packaged $(du -sh "${OUT_ZIP}" | cut -f1): ${OUT_ZIP}"
unzip -l "${OUT_ZIP}" | sed -n '1,12p'
