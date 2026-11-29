# Hi Rokid integration — RGRV101DC

This module is part of **RGRV101DC**. It is not part of the separate RE:Vision WOL application.

## Workspace separation

The Windows application has two top-level workspaces:

- **Hi Rokid** — Hi Rokid-specific device, AIUI, media, resource, service, mobile and diagnostic panels.
- **RGRV101DC** — the existing device manager. Its existing screen, applications, AIUI/AIX, files, controls, diagnostics, ADB and scrcpy functions remain in this workspace.

Hi Rokid has its own active-device selector. It uses the same discovered ADB device inventory without moving or rewriting saved device profiles.

## Capability status

| Area | Current implementation | Boundary |
|---|---|---|
| Device selection | Independent selector populated from live authorized ADB devices | ADB authorization is not proof of Hi Rokid cloud binding |
| Device state | Reads model, Android build, battery, Wi-Fi, Bluetooth and power diagnostics | Only reports fields returned by Android |
| Pairing | Official pairing instructions and Android Bluetooth settings handoff | Native Hi Rokid account binding remains in the official app |
| AIUI / AIX | Uses the official AIX CLI for local inventory/Developer Mode/Widget layout/local install; adds read-only Hi Rokid cloud diagnostics for AssistServer, provider registration, package metadata and AIUI Logcat | Local AIX install is not cloud publication or cloud resource refresh; cloud Agent ID/version inventory still requires a documented vendor interface |
| Local media | Lists accessible device-side media directories and pulls selected files over ADB | Not the phone app's cloud media library |
| AI services / translation | Official Hi Rokid app handoff | No unsupported cloud endpoint is called or simulated |
| Cloud resources | Documents the AIUI Studio publication + Hi Rokid resource-update path; collects local traces and provider metadata after a cloud resource download | No public cloud-update or cloud-inventory API has been established; diagnostics do not trigger updates or bypass provider permissions |
| Mobile clients | CXR-L Android/iOS integration boundary documented | Companion apps and authenticated desktop transport are not yet implemented |
| Diagnostics | Exports local TXT/JSON/ZIP snapshots including AssistServer/provider metadata and filtered AIUI/DevelopAgent Logcat | Does not upload logs or credentials; provider access denials are preserved as limitations, not interpreted as missing agents |

## SDK constraints

Rokid's public SDK overview describes CXR-L as an Android/iOS phone SDK that works through the Rokid AI / Hi Rokid app and exposes glasses image, audio, display and command capabilities. The overview does not establish public APIs for Hi Rokid account binding, Agent Store management, AI service selection, translation-service orchestration or cloud resource package refresh.

Do not substitute the older Rokid Mobile SDK documentation or business-only CXR-M APIs for CXR-L. Do not infer current CXR-L 1.1.2 method signatures from an older 1.0.1 sample. The Android and iOS adapters must be implemented against the matching official CXR-L release artifacts and their headers/API docs.

## Validation still required

- Windows CI build of the current branch.
- Launch and navigation test on Windows.
- Physical glasses tests for ADB state, AIX inventory, media listing/pull and diagnostics.
- Android CXR-L authorization/session/callback tests.
- iOS CXR-L authorization/session/callback tests on macOS/Xcode.
- Verify that the native Hi Rokid pairing remains intact while companion sessions connect and disconnect.

A successful Windows build alone is not evidence that cloud operations or mobile SDK sessions work on physical glasses.
