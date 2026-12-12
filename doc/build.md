## macOS Build

The macOS build is split into four independent steps under `scripts/macos/`,
so each one can be run and debugged on its own:

| Step | Script | Result |
|------|--------|--------|
| Build | `build-app.sh` | `Exports/MacOSNative/OpenCiv3.app` |
| Sign | `sign-app.sh` | Developer ID signature on every binary in the bundle |
| Notarize | `notarize-app.sh` | Apple ticket stapled to the `.app` |
| Package | `package-zip.sh` | `Exports/MacOSNative/OpenCiv3-macos.zip` |

### Prerequisites

- macOS with Xcode command line tools (`xcode-select --install`)
- .NET 8 SDK
- Godot 4.4.1 Mono (`Godot_mono.app`) and its export templates

`build-app.sh` looks for Godot in `$GODOT_BIN`, `godot-mono`, and
`/Applications/Godot_mono.app`. On a machine without Godot, run
`scripts/macos/install-godot.sh` first; it downloads the official editor and
export templates into `~/godot` and
`~/Library/Application Support/Godot/export_templates/`.

### Unsigned local build

```bash
scripts/macos/build-app.sh
scripts/macos/package-zip.sh
```

`build-app.sh` exports a universal (x86_64 + arm64) app and leaves it ad-hoc
signed, which is enough to run it on the machine that built it. The zip contains
one folder with `OpenCiv3.app` and the `Assets`, `Text`, and `Lua` directories
next to it. That layout is what `GamePaths` expects: a Finder-launched app finds
its data by walking out of `Contents/MacOS`.

The `.app` is not self-contained. Keep it in that folder; if it cannot find
`Lua/civ3/behaviors.lua` it shows an error dialog and exits instead of starting
without a ruleset. The zip includes a `README.txt` with the same note for
players.

The game also needs the artwork and rules from the original Civilization III.
Set the install folder in Preferences on first launch. Until then the main menu
opens but most Civilization III artwork is missing.

### Signed and notarized build

Notarization needs a paid Apple Developer Program membership. A free Apple ID
cannot create a `Developer ID Application` certificate.

1. Create a **Developer ID Application** certificate. In Xcode:
   Settings → Accounts → select the team → Manage Certificates → `+` →
   Developer ID Application. Alternatively create it in the developer portal
   with a CSR from Keychain Access.
2. Export the certificate and private key as a password-protected `.p12`:
   Keychain Access → right-click the certificate → Export Items.
3. Create an App Store Connect API key for notarization:
   App Store Connect → Users and Access → Integrations → Team Keys → `+`.
   Record the Key ID and Issuer ID and download the `.p8` file once.

Then run:

```bash
export MACOS_SIGN_IDENTITY="Developer ID Application: Your Name (TEAMID)"
export APPLE_NOTARY_KEY_PATH="$HOME/private_keys/AuthKey_XXXXXXXXXX.p8"
export APPLE_NOTARY_KEY_ID="XXXXXXXXXX"
export APPLE_NOTARY_ISSUER_ID="00000000-0000-0000-0000-000000000000"

scripts/macos/build-app.sh
scripts/macos/sign-app.sh
scripts/macos/notarize-app.sh
scripts/macos/package-zip.sh
```

`notarize-app.sh` also accepts `APPLE_ID`, `APPLE_APP_PASSWORD`, and
`APPLE_TEAM_ID`, or a stored `notarytool` keychain profile in
`APPLE_NOTARY_PROFILE`.

To sign without contacting Apple's timestamp server (offline debugging), set
`MACOS_CODESIGN_TIMESTAMP=none`. The resulting signature is not notarizable.

### Release builds in CI

`.github/workflows/release-macos.yml` runs the same scripts on a native Apple
Silicon runner. It is triggered manually or by a `v*` tag and is deliberately
separate from `export-c7.yml`, so pull request builds never receive secrets.
It uses the `macos-release` environment and these repository secrets:

| Secret | Contents |
|--------|----------|
| `MACOS_CERTIFICATE_P12` | base64 of the Developer ID `.p12` |
| `MACOS_CERTIFICATE_PASSWORD` | password for the `.p12` |
| `MACOS_NOTARY_KEY_P8` | base64 of the App Store Connect `.p8` key |
| `MACOS_NOTARY_KEY_ID` | App Store Connect key ID |
| `MACOS_NOTARY_ISSUER_ID` | App Store Connect issuer ID |

Base64-encode files without line wrapping, for example:

```bash
base64 -i certificate.p12 | pbcopy
```
