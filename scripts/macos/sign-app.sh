#!/usr/bin/env bash
#
# Step 2: sign the exported .app with a Developer ID Application certificate.
#
# Every Mach-O in the bundle (the game binary, the .NET runtime dylibs and
# createdump) is signed inside-out with the hardened runtime and a secure
# timestamp, then the bundle itself is signed with the entitlements .NET needs.
#
# Usage: scripts/macos/sign-app.sh [app path]
# Env:   MACOS_SIGN_IDENTITY       certificate name or SHA-1 hash (required)
#        MACOS_CODESIGN_TIMESTAMP  set to "none" to skip the timestamp server

source "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/common.sh"

require_macos

APP="${1:-${DEFAULT_BUILD_DIR}/${APP_NAME}.app}"
IDENTITY="${MACOS_SIGN_IDENTITY:-}"
TIMESTAMP="--timestamp"
if [[ "${MACOS_CODESIGN_TIMESTAMP:-}" == "none" ]]; then
	TIMESTAMP=""
fi

[[ -n "${IDENTITY}" ]] || die "MACOS_SIGN_IDENTITY is not set (e.g. 'Developer ID Application: Name (TEAMID)')"
[[ -d "${APP}" ]] || die "no app bundle at ${APP} (run build-app.sh first)"
[[ -f "${ENTITLEMENTS}" ]] || die "missing entitlements file: ${ENTITLEMENTS}"

MAIN_EXECUTABLE="${APP}/Contents/MacOS/$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "${APP}/Contents/Info.plist")"
[[ -x "${MAIN_EXECUTABLE}" ]] || die "cannot find bundle executable at ${MAIN_EXECUTABLE}"

log "Signing identity: ${IDENTITY}"
log "Timestamp option: ${TIMESTAMP}"

MACHO_LIST="$(mktemp)"
trap 'rm -f "${MACHO_LIST}"' EXIT
collect_macho_files "${APP}" "${MACHO_LIST}"

# The bundle signature covers Contents/MacOS/<executable>, so sign everything
# else first and let the final bundle sign handle the main binary.
grep -v -x -F "${MAIN_EXECUTABLE}" "${MACHO_LIST}" | sort_deepest_first > "${MACHO_LIST}.sorted"

SIGNED=0
while IFS= read -r binary; do
	[[ -n "${binary}" ]] || continue
	codesign --force ${TIMESTAMP} --options runtime --sign "${IDENTITY}" "${binary}"
	SIGNED=$((SIGNED + 1))
done < "${MACHO_LIST}.sorted"
rm -f "${MACHO_LIST}.sorted"

log "Signed ${SIGNED} nested Mach-O files"

codesign --force ${TIMESTAMP} --options runtime \
	--entitlements "${ENTITLEMENTS}" --sign "${IDENTITY}" "${APP}"

log "Verifying signature"
codesign --verify --deep --strict --verbose=2 "${APP}"
codesign -dv --verbose=4 "${APP}" 2>&1 | grep -E '^(Identifier|Authority|TeamIdentifier|Runtime Version|Timestamp)=' || true

TEAM_ID="$(codesign -dv "${APP}" 2>&1 | sed -n 's/^TeamIdentifier=//p')"
[[ -n "${TEAM_ID}" && "${TEAM_ID}" != "not set" ]] || die "signature has no team identifier; is this a Developer ID certificate?"

log "Signed ${APP} with team ${TEAM_ID}"
