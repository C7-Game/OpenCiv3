#!/usr/bin/env bash
#
# Step 3: notarize the signed .app with Apple and staple the ticket.
#
# Credentials can be supplied in one of three ways:
#   1. App Store Connect API key (recommended for CI):
#        APPLE_NOTARY_KEY_PATH  path to AuthKey_XXXXXXXXXX.p8
#        APPLE_NOTARY_KEY_ID    key ID
#        APPLE_NOTARY_ISSUER_ID issuer ID
#   2. Apple ID + app-specific password:
#        APPLE_ID, APPLE_APP_PASSWORD, APPLE_TEAM_ID
#   3. A stored notarytool keychain profile:
#        APPLE_NOTARY_PROFILE   profile name from `notarytool store-credentials`
#
# Usage: scripts/macos/notarize-app.sh [app path]
# Env:   APPLE_NOTARY_TIMEOUT  seconds to wait for Apple (default 1800)

source "$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)/common.sh"

require_macos

APP="${1:-${DEFAULT_BUILD_DIR}/${APP_NAME}.app}"
TIMEOUT="${APPLE_NOTARY_TIMEOUT:-1800}"

[[ -d "${APP}" ]] || die "no app bundle at ${APP} (run build-app.sh and sign-app.sh first)"

notary_args=()
if [[ -n "${APPLE_NOTARY_PROFILE:-}" ]]; then
	notary_args=(--keychain-profile "${APPLE_NOTARY_PROFILE}")
elif [[ -n "${APPLE_NOTARY_KEY_PATH:-}" ]]; then
	[[ -f "${APPLE_NOTARY_KEY_PATH}" ]] || die "APPLE_NOTARY_KEY_PATH does not exist: ${APPLE_NOTARY_KEY_PATH}"
	[[ -n "${APPLE_NOTARY_KEY_ID:-}" ]] || die "APPLE_NOTARY_KEY_ID is not set"
	[[ -n "${APPLE_NOTARY_ISSUER_ID:-}" ]] || die "APPLE_NOTARY_ISSUER_ID is not set"
	notary_args=(--key "${APPLE_NOTARY_KEY_PATH}" --key-id "${APPLE_NOTARY_KEY_ID}" --issuer "${APPLE_NOTARY_ISSUER_ID}")
elif [[ -n "${APPLE_ID:-}" ]]; then
	[[ -n "${APPLE_APP_PASSWORD:-}" ]] || die "APPLE_APP_PASSWORD is not set"
	[[ -n "${APPLE_TEAM_ID:-}" ]] || die "APPLE_TEAM_ID is not set"
	notary_args=(--apple-id "${APPLE_ID}" --password "${APPLE_APP_PASSWORD}" --team-id "${APPLE_TEAM_ID}")
else
	die "no notarization credentials; set APPLE_NOTARY_KEY_PATH/KEY_ID/ISSUER_ID, APPLE_ID/APP_APP_PASSWORD/TEAM_ID, or APPLE_NOTARY_PROFILE"
fi

log "Verifying the signature before submitting"
codesign --verify --deep --strict --verbose=2 "${APP}"

SUBMIT_ZIP="$(mktemp -d)/${APP_NAME}.zip"
trap 'rm -rf "$(dirname "${SUBMIT_ZIP}")"' EXIT

log "Creating upload archive with ditto"
ditto -c -k --keepParent --norsrc --noextattr "${APP}" "${SUBMIT_ZIP}"

log "Submitting to Apple (this usually takes a few minutes)"
ERR_LOG="$(mktemp)"
set +e
RESULT="$(xcrun notarytool submit "${SUBMIT_ZIP}" "${notary_args[@]}" \
	--wait --timeout "${TIMEOUT}" --output-format json 2>"${ERR_LOG}")"
STATUS=$?
set -e
cat "${ERR_LOG}" >&2
rm -f "${ERR_LOG}"

printf '%s\n' "${RESULT}"

if [[ ${STATUS} -ne 0 ]]; then
	die "notarytool submit failed (exit ${STATUS})"
fi

STATUS_VALUE="$(printf '%s' "${RESULT}" | /usr/bin/python3 -c 'import json,sys; print(json.load(sys.stdin)["status"])' 2>/dev/null || true)"
SUBMISSION_ID="$(printf '%s' "${RESULT}" | /usr/bin/python3 -c 'import json,sys; print(json.load(sys.stdin)["id"])' 2>/dev/null || true)"

if [[ -z "${STATUS_VALUE}" ]]; then
	# Fall back to the human-readable output if JSON parsing failed.
	STATUS_VALUE="$(printf '%s\n' "${RESULT}" | sed -n 's/^ *status: //p' | tail -n1)"
	SUBMISSION_ID="$(printf '%s\n' "${RESULT}" | sed -n 's/^ *id: //p' | head -n1)"
fi

if [[ "${STATUS_VALUE}" != "Accepted" ]]; then
	if [[ -n "${SUBMISSION_ID}" ]]; then
		warn "fetching notarization log for ${SUBMISSION_ID}"
		xcrun notarytool log "${SUBMISSION_ID}" "${notary_args[@]}" || true
	fi
	die "notarization status was '${STATUS_VALUE:-unknown}', expected 'Accepted'"
fi

log "Stapling the notarization ticket"
xcrun stapler staple "${APP}"
xcrun stapler validate "${APP}"

log "Assessing with Gatekeeper"
spctl --assess --type execute --verbose=4 "${APP}"

log "Notarized and stapled ${APP}"
