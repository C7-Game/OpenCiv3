#!/usr/bin/env bash
#
# Step 1: build the C# solution and export a macOS .app bundle.
#
# Usage: scripts/macos/build-app.sh [output.app]
# Env:   GODOT_BIN  path to the Godot 4.4 Mono executable

source "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/common.sh"

require_macos

OUT_APP="${1:-${DEFAULT_BUILD_DIR}/${APP_NAME}.app}"
GODOT="$(find_godot)"
GODOT_VERSION="$("${GODOT}" --version | head -n1)"

log "Using Godot: ${GODOT} (${GODOT_VERSION})"
log "Building C# solution"
dotnet build "${PROJECT_DIR}/C7.sln" -c Debug

log "Exporting macOS bundle to ${OUT_APP}"
mkdir -p "$(dirname "${OUT_APP}")"
rm -rf "${OUT_APP}"

(
	cd "${PROJECT_DIR}"
	"${GODOT}" --headless --verbose --export-release "macOS" "${OUT_APP}"
) >"${TMPDIR:-/tmp}/openciv3-macos-export.log" 2>&1 || {
	tail -n 50 "${TMPDIR:-/tmp}/openciv3-macos-export.log" >&2
	die "Godot export failed (full log: ${TMPDIR:-/tmp}/openciv3-macos-export.log)"
}

[[ -d "${OUT_APP}" ]] || die "export finished but ${OUT_APP} does not exist"
log "Exported $(du -sh "${OUT_APP}" | cut -f1) bundle: ${OUT_APP}"
