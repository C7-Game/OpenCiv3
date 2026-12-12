#!/usr/bin/env bash
#
# Import a base64-encoded .p12 Developer ID certificate into a temporary
# keychain and export the signing identity as MACOS_SIGN_IDENTITY.
# Intended for CI; never commit the certificate or its password.
#
# Env: MACOS_CERTIFICATE_P12       base64 of the .p12 file (required)
#      MACOS_CERTIFICATE_PASSWORD  password for the .p12 (required)
#      MACOS_KEYCHAIN_PATH         keychain to create (default $RUNNER_TEMP/build.keychain-db)

set -euo pipefail

: "${MACOS_CERTIFICATE_P12:?MACOS_CERTIFICATE_P12 is not set}"
: "${MACOS_CERTIFICATE_PASSWORD:?MACOS_CERTIFICATE_PASSWORD is not set}"

KEYCHAIN="${MACOS_KEYCHAIN_PATH:-${RUNNER_TEMP:-/tmp}/build.keychain-db}"
KEYCHAIN_PASSWORD="$(openssl rand -hex 24)"
P12_PATH="$(mktemp -d)/certificate.p12"

printf '%s' "${MACOS_CERTIFICATE_P12}" | base64 -d > "${P12_PATH}"

echo "==> Creating temporary keychain ${KEYCHAIN}"
security delete-keychain "${KEYCHAIN}" 2>/dev/null || true
security create-keychain -p "${KEYCHAIN_PASSWORD}" "${KEYCHAIN}"
security set-keychain-settings -lut 21600 "${KEYCHAIN}"
security unlock-keychain -p "${KEYCHAIN_PASSWORD}" "${KEYCHAIN}"

security import "${P12_PATH}" -k "${KEYCHAIN}" -P "${MACOS_CERTIFICATE_PASSWORD}" \
	-A -t cert -f pkcs12
security set-key-partition-list -S apple-tool:,apple:,codesign: -s \
	-k "${KEYCHAIN_PASSWORD}" "${KEYCHAIN}" >/dev/null
rm -rf "$(dirname "${P12_PATH}")"

# Prepend the temporary keychain while keeping the existing search list.
EXISTING="$(security list-keychains -d user | tr -d '"' | xargs)"
# shellcheck disable=SC2086
security list-keychains -d user -s "${KEYCHAIN}" ${EXISTING}
security default-keychain -d user -s "${KEYCHAIN}"

IDENTITY="$(security find-identity -v -p codesigning "${KEYCHAIN}" \
	| sed -n 's/.*"\(.*\)"/\1/p' | head -n1)"

if [[ -z "${IDENTITY}" ]]; then
	echo "error: no code-signing identity found in ${KEYCHAIN}" >&2
	security find-identity -v -p codesigning "${KEYCHAIN}" >&2 || true
	exit 1
fi

echo "==> Using identity: ${IDENTITY}"
if [[ -n "${GITHUB_ENV:-}" ]]; then
	printf 'MACOS_SIGN_IDENTITY=%s\n' "${IDENTITY}" >> "${GITHUB_ENV}"
	printf 'MACOS_KEYCHAIN_PATH=%s\n' "${KEYCHAIN}" >> "${GITHUB_ENV}"
fi
