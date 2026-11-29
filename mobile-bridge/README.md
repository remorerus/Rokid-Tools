# RGRV101DC mobile bridge — iPhone + Android tablet

This directory belongs to **RGRV101DC (Windows Rokid Control Center)**. It is not part of the separate RE:Vision WOL application or its agent.

## Required topology

- Windows RGRV101DC is the desktop control center.
- iPhone companion and Android-tablet companion are both supported endpoints.
- Either mobile device may be used with the same Rokid glasses; neither platform is a replacement for the other.
- The official Hi Rokid / Rokid AI app remains installed and owns the user's normal glasses pairing.
- Mobile SDK sessions are an additional integration path. They must not silently take over, unpair, or rewrite the native Hi Rokid pairing.

## SDK boundary confirmed from Rokid's public documentation

- CXR-L is the public mobile SDK for Android and iOS, version 1.1.2 on the official SDK overview (updated 2026-09-08). It requires the Rokid AI / Hi Rokid app and exposes supported glasses I/O through that app.
- CXR-M is a separate business SDK for Android only; it is not the default route for this project and is documented as incompatible with running Rokid AI App alongside it on the same phone.
- The older Rokid Mobile SDK documentation also exists for Android/iOS. Do not mix its APIs or version numbers with CXR-L.
- The linked GitHub repositories named mobile-sdk-ios-docs and mobile-sdk-android-docs document the older Rokid Mobile SDK (account/binder/skill/device APIs); they are not sufficient CXR-L API references. Do not copy their API names, credentials, or pairing flows into CXR-L adapters.
- The official overview currently lists CXR-L 1.1.2 for Android + iOS, but the detailed readable API snapshot located is older (Android 1.0.3 / iOS 1.0.1). Obtain the matching current platform samples and verify exact API signatures before implementation. Validate compatibility against the actual global Hi Rokid app version and glasses firmware; do not infer it from the overview alone.

## CXR-L capability research

See [CXR-L capability matrix and integration research](CXR-L-CAPABILITY-MATRIX.md). Key boundary: CXR-L is a mobile-side extension through the official Hi Rokid / Rokid AI app, not a full replacement for its pairing, cloud account, Agent Store, resource update, or all-settings interface. Keep pairing in Hi Rokid. Do not enable photo/audio until both link and scene-ready callbacks have been verified. Android and iOS have separate native SDK integrations and must be tested independently.

## Planned companion responsibilities

Both clients implement the same desktop bridge contract, with platform-specific Rokid adapters:

1. Discover/pair with the RGRV101DC desktop endpoint on the local network.
2. Establish a user-approved, authenticated session.
3. Report the companion platform, SDK version, Hi Rokid availability, glasses authorization/session state, and capability flags.
4. Forward only explicitly supported CXR-L operations and normalized results.
5. Expose connection/session diagnostics without collecting Rokid account secrets or exporting credentials to Windows.
6. Reconnect only while the user has the companion app active; do not promise unrestricted iOS background execution.

## Capability honesty

The desktop UI must distinguish:
- **Supported by CXR-L** — verified in the matching SDK documentation and adapter.
- **Available through Hi Rokid only** — user is handed off to the official app for that action.
- **Not exposed by public SDK** — unavailable through this bridge unless Rokid provides another supported API.
- **Not verified** — SDK call or device behavior still needs hardware testing.

In particular, AIUI cloud resource refresh is not equivalent to local `.aix` installation. Keep the official AIUI Studio publication + Hi Rokid "Update glasses resource" flow separate unless Rokid documents a public API for it.

## Credentials and signing

- Never commit AppSecret, accessKey, provisioning profiles, signing certificates, or private keys.
- Read SDK credentials from local developer configuration / secure platform storage.
- iOS builds and signing require macOS + Xcode and a valid Apple signing identity.
- Android builds can be produced with the Android Gradle toolchain.
- No real-glasses test is implied by a successful Windows compile.
- Current branch status (2026-11-29): this directory contains planning documents only; Android/iOS companion applications and their CXR-L adapters are not yet implemented.

## Official references

- https://developerdoc.rokid.com/sdk?lang=en
- https://github.com/rokid/mobile-sdk-ios-docs
- https://github.com/rokid/mobile-sdk-android-docs
- https://open.rokid.com/aiui/tools/cli?lang=en-US&version=latest
