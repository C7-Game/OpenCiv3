#!/usr/bin/env bash
#
# Install the Godot 4.4 Mono editor and its export templates on macOS.
# Used by CI; safe to run locally too (it reuses an existing install).
#
# Env: GODOT_VERSION  Godot version to install (default 4.4.1)
#      GODOT_DEST     directory to install into (default ~/godot)

set -euo pipefail

VERSION="${GODOT_VERSION:-4.4.1}"
FLAVOR="stable"
DEST="${GODOT_DEST:-${HOME}/godot}"
BASE_URL="https://github.com/godotengine/godot/releases/download/${VERSION}-${FLAVOR}"
EDITOR_ZIP="Godot_v${VERSION}-${FLAVOR}_mono_macos.universal.zip"
TEMPLATES_TPZ="Godot_v${VERSION}-${FLAVOR}_mono_export_templates.tpz"
TEMPLATE_DIR="${HOME}/Library/Application Support/Godot/export_templates/${VERSION}.${FLAVOR}.mono"

log() { printf '\n==> %s\n' "$*"; }

log "Installing Godot ${VERSION} Mono to ${DEST}"
mkdir -p "${DEST}"

if ! find "${DEST}" -maxdepth 4 -path '*Godot*.app/Contents/MacOS/Godot' -print -quit | grep -q .; then
	log "Downloading ${EDITOR_ZIP}"
	curl -fL --retry 3 -o "${DEST}/${EDITOR_ZIP}" "${BASE_URL}/${EDITOR_ZIP}"
	unzip -q -o "${DEST}/${EDITOR_ZIP}" -d "${DEST}"
	rm -f "${DEST}/${EDITOR_ZIP}"
fi

GODOT_BIN="$(find "${DEST}" -maxdepth 4 -path '*Godot*.app/Contents/MacOS/Godot' -print -quit)"
[[ -x "${GODOT_BIN}" ]] || { echo "error: Godot executable not found in ${DEST}" >&2; exit 1; }
chmod +x "${GODOT_BIN}"

if [[ ! -f "${TEMPLATE_DIR}/version.txt" ]]; then
	log "Downloading ${TEMPLATES_TPZ}"
	curl -fL --retry 3 -o "${DEST}/${TEMPLATES_TPZ}" "${BASE_URL}/${TEMPLATES_TPZ}"
	TMP_DIR="$(mktemp -d)"
	unzip -q -o "${DEST}/${TEMPLATES_TPZ}" -d "${TMP_DIR}"
	mkdir -p "${TEMPLATE_DIR}"
	if [[ -d "${TMP_DIR}/templates" ]]; then
		cp -R "${TMP_DIR}/templates/." "${TEMPLATE_DIR}/"
	else
		cp -R "${TMP_DIR}/." "${TEMPLATE_DIR}/"
	fi
	rm -rf "${TMP_DIR}" "${DEST}/${TEMPLATES_TPZ}"
fi

log "Godot: ${GODOT_BIN}"
"${GODOT_BIN}" --version
log "Export templates: ${TEMPLATE_DIR}"

if [[ -n "${GITHUB_ENV:-}" ]]; then
	printf 'GODOT_BIN=%s\n' "${GODOT_BIN}" >> "${GITHUB_ENV}"
fi
