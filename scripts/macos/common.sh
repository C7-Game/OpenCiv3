#!/usr/bin/env bash
#
# Shared helpers for the macOS build/sign/notarize scripts.
# Source this file, do not execute it directly.

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "${SCRIPT_DIR}/../.." && pwd)"
PROJECT_DIR="${REPO_ROOT}/C7"
APP_NAME="${APP_NAME:-OpenCiv3}"
ENTITLEMENTS="${SCRIPT_DIR}/entitlements.plist"
DEFAULT_BUILD_DIR="${REPO_ROOT}/Exports/MacOSNative"

log() { printf '\n==> %s\n' "$*"; }
warn() { printf 'warning: %s\n' "$*" >&2; }
die() { printf 'error: %s\n' "$*" >&2; exit 1; }

require_macos() {
	if [[ "$(uname -s)" != "Darwin" ]]; then
		die "this step requires macOS (found $(uname -s))"
	fi
}

# Resolve the Godot 4.4 Mono binary. Override with GODOT_BIN if needed.
find_godot() {
	if [[ -n "${GODOT_BIN:-}" ]]; then
		[[ -x "${GODOT_BIN}" ]] || die "GODOT_BIN is set to '${GODOT_BIN}', which is not executable"
		printf '%s\n' "${GODOT_BIN}"
		return
	fi
	local candidate
	for candidate in \
		"$(command -v godot-mono 2>/dev/null || true)" \
		"/Applications/Godot_mono.app/Contents/MacOS/Godot" \
		"${HOME}/Applications/Godot_mono.app/Contents/MacOS/Godot" \
		"${HOME}/Downloads/Godot_mono.app/Contents/MacOS/Godot"; do
		if [[ -n "${candidate}" && -x "${candidate}" ]]; then
			printf '%s\n' "${candidate}"
			return
		fi
	done
	die "could not find Godot 4.4 Mono; set GODOT_BIN to its executable"
}

# Write the paths of all Mach-O files under a directory to a list file.
collect_macho_files() {
	local root="$1" out="$2" file_path
	: > "${out}"
	while IFS= read -r -d '' file_path; do
		if file -b "${file_path}" | grep -q 'Mach-O'; then
			printf '%s\n' "${file_path}" >> "${out}"
		fi
	done < <(find "${root}" -type f -print0)
}

# Sort a path list from stdin deepest-first so nested code is signed before
# its container.
sort_deepest_first() {
	awk '{ print gsub("/", "/") "\t" $0 }' | sort -rn | cut -f2-
}
