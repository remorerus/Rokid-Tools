# CXR-L capability and integration research

Research date: 2026-11-29
Project: RGRV101DC only. This document does not apply to the separate RE:Vision WOL application.

## Executive conclusion

CXR-L is a phone-side extension SDK that uses the installed Rokid AI / Hi Rokid application as the authorized bridge to the glasses. It is not a replacement for Hi Rokid, does not own normal glasses pairing, and is not a complete public API for cloning every Hi Rokid screen or cloud feature.

The mobile companion must be treated as an additional authenticated session endpoint. Keep the official Hi Rokid application installed and paired. Do not try to take over or recreate its pairing flow.

## Evidence levels

### Confirmed by Rokid's current public SDK overview

Rokid's SDK overview currently lists CXR-L as public, Android + iOS, latest version 1.1.2, updated 2026-09-08. It describes access to glasses image, audio, display, key-interaction and command capabilities through the Rokid AI App.

Official overview:
- https://developerdoc.rokid.com/sdk?lang=en
- https://open.rokid.com/

### Detailed API behavior documented in a third-party snapshot

The most detailed readable CXR-L API documentation found during this research is a community-maintained snapshot labelled v1.0.3 (2026-06-02); its iOS chapters remain labelled v1.0.1. It is useful for architecture and API discovery, but it is not a substitute for the current 1.1.2 release package, official sample, or vendor confirmation.

Reference:
- https://marcinmiazga.com/cxr-l-sdk/introduction
- https://marcinmiazga.com/cxr-l-sdk/version-history
- Android auth: https://marcinmiazga.com/cxr-l-sdk/feature-development/android/authentication
- Android session: https://marcinmiazga.com/cxr-l-sdk/feature-development/android/connection-and-session
- iOS integration: https://marcinmiazga.com/cxr-l-sdk/feature-development/ios/sdk-integration
- iOS auth: https://marcinmiazga.com/cxr-l-sdk/feature-development/ios/authentication

Do not assume every 1.0.3 signature remains unchanged in 1.1.2.

## Capability matrix for architecture

| Capability | CXR-L route | Current project decision |
|---|---|---|
| Official Hi Rokid authorization | SDK asks the official app to authorize and return a token | User-driven consent; never forge, scrape, or export token |
| Normal glasses pairing | Owned by official Hi Rokid | Keep official pairing; CXR-L is not a pairing replacement |
| Session state | CXR-L callbacks and session state | Report link-connected and scene-ready as separate states |
| Custom view on glasses | CUSTOMVIEW session, open/update/close | Candidate for custom cards/widgets on glasses, not a clone of Hi Rokid display settings |
| Glasses-side custom app | CUSTOMAPP session; install/start/stop a target app | Requires a separately built glasses-side app and CXR-S integration for app messaging |
| Photo capture | After session and scene are ready; camera permission | Supported only after actual SDK/hardware test and explicit user consent |
| Glasses microphone/audio stream | After session and scene are ready; microphone permission | Supported only after actual SDK/hardware test and explicit user consent |
| Custom command channel | CUSTOMAPP only | Requires a glasses-side app; not a generic system shell |
| Full installed AIUI agent inventory | No public all-agent inventory has been established from CXR-L | Keep using official AIX CLI/ADB; preserve raw output and unknown state |
| Hi Rokid cloud account / Agent Store | No public CXR-L API established | Official-app handoff only |
| Cloud resource refresh / OTA | No public CXR-L API established | Official AIUI Studio + Hi Rokid workflow only |
| Display calibration / all Hi Rokid settings | Not established by CXR-L overview/API snapshot | Must be researched separately; do not map to Android brightness or CustomView |
| Media library / full file browser | CXR-L photo/audio callbacks do not establish full Hi Rokid media-library parity | Use ADB/local transfer only where supported; otherwise official-app handoff |
| Firmware update | No public CXR-L API established | Official-app handoff only |

## Session state machine: never collapse these states

The detailed API snapshot describes two distinct milestones:

1. Authorization: the official app grants permissions and returns a token.
2. Link ready: both `onCXRLConnected(true)` and `onGlassBtConnected(true)` are observed.
3. Scene ready:
   - CUSTOMVIEW: open succeeds and `onCustomViewOpened` is received.
   - CUSTOMAPP: target app install/start succeeds and the app is resumed/interactive.
4. Capabilities become available:
   - Photo and audio only after the scene is ready.
   - Custom commands only in CUSTOMAPP with a glasses-side app.

A `connect(token)` return value only means the request was initiated; it is not proof that the glasses are connected or the scene is running.

For each mobile companion report these separately:
- official app detected/version;
- authorization state (without exposing token);
- CXR service link state;
- glasses Bluetooth state;
- session type;
- scene state;
- granted camera/microphone permissions;
- last callback/error and timestamp;
- last successful hardware operation.

## Android-specific constraints to verify

- Public Maven repository: `https://maven.rokid.com/repository/maven-public/`
- Current official overview version: CXR-L 1.1.2.
- Detailed older integration snapshot uses `com.rokid.cxr:client-l`, `CXRLink`, `CUSTOMVIEW`, `CUSTOMAPP`, `AuthorizationHelper`, and explicit callback-based state.
- The third-party 1.1.2 audit reports native libraries for ARM ABIs only; do not validate on an x86 emulator and assume the Android tablet will work. Verify the actual tablet ABI before build/test.
- Keep one CXRLink/session manager per process; do not create parallel sessions from separate pages.
- The official app must remain installed and signed in/paired. Authorization consent is distinct from normal pairing.

## iOS-specific constraints and risks

- iOS uses a separate native SDK integration (RGCxrClient / CocoaPods), not the Android AAR/API.
- iOS build, signing and device testing require macOS + Xcode and an Apple signing identity.
- Detailed readable iOS docs found are older than the current generic CXR-L 1.1.2 overview; obtain the exact current iOS Pod/sample and verify its version before implementation.
- Community reports document an iOS BLE/GATT reconnect race on particular Hi Rokid / firmware / SDK combinations. Treat this as a test risk, not a universal defect; capture auth, BLE state, callbacks, firmware and app versions during validation.
- iOS background execution is constrained. The bridge must publish offline/stale status when iOS suspends the app; no always-on promise.

## Important negative findings

- Do not confuse CXR-L with CXR-M. CXR-M is a separate business SDK; the current Rokid overview says business access and Android-only, and warns it cannot run alongside the Rokid AI App on the same phone.
- The GitHub repositories `rokid/mobile-sdk-android-docs` and `rokid/mobile-sdk-ios-docs` document the older Rokid Mobile SDK (account/device/network/skill APIs), not CXR-L.
- CXR-L CustomView is a way to render a custom view on the glasses. It is not the same thing as changing the original Hi Rokid display alignment/calibration settings.
- A successful SDK authorization or link callback does not prove the glasses-side scene is ready.
- A successful local AIX install does not prove cloud resource publication/update.

## Hardware validation plan

Before claiming a mobile capability supported:
1. Record tablet/iPhone model, OS version, ABI (Android), Hi Rokid version, glasses firmware and current pairing status.
2. Confirm Hi Rokid remains normally paired and connected before opening the companion.
3. Authorize with the minimum permissions required; never log the token.
4. Create exactly one CXR-L session and record all link callbacks.
5. Confirm scene-ready callback before enabling photo/audio/custom-command controls.
6. Test one operation at a time; record callback, elapsed time, error and whether Hi Rokid remains healthy.
7. Disconnect the companion and verify official pairing remains intact.
8. Reconnect, test sleep/wake, app background/foreground and switching between iPhone and Android.
9. Mark each capability supported only after repeatable real-device tests.

## Sources

Official:
- https://developerdoc.rokid.com/sdk?lang=en
- https://open.rokid.com/

Detailed community snapshot (v1.0.3 Android / v1.0.1 iOS; verify against current binaries):
- https://marcinmiazga.com/cxr-l-sdk/introduction
- https://marcinmiazga.com/cxr-l-sdk/version-history

Community implementation/compatibility reports (risk signals only, not vendor guarantees):
- https://github.com/Anezium/RokidBrew
- https://gist.github.com/KzoNag/ce89b783a3c65e8f6f472cc7810a4e4d
