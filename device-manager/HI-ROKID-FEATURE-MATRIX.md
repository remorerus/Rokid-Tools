# Hi Rokid — official feature inventory and RGRV101DC parity plan

Date checked: 2026-11-30  
Project: RGRV101DC Windows only. This document does not describe or modify the separate RE:Vision WOL application.

## Evidence and scope

This inventory is based on Rokid's public global support/Academy pages and the current public Hi Rokid / Rokid AI app listing. As checked on 2026-11-30, the App Store lists version 1.17.0 (released 2026-11-11); the official download page states that this build requires YodaOS-Sprite 1.29.013. The user's installed app, glasses model, region, firmware and account entitlements may expose a different subset. App Store release notes are version-specific; a feature being listed does not prove it is available on every device or region.

Primary sources:
- https://global.rokid.com/pages/faq
- https://global.rokid.com/blogs/academy-glasses
- https://global.rokid.com/pages/app-download
- https://apps.apple.com/kz/app/hi-rokid-rokid-glasses/id6749669942
- https://developerdoc.rokid.com/sdk?lang=en

## Official feature inventory

| Official Hi Rokid capability | Public evidence / known entry point | RGRV101DC status | Required implementation / validation |
|---|---|---|---|
| Account sign-in and cloud account | Hi Rokid account required; account-based setup | Official-app handoff only | Do not imitate login or store account credentials. A supported vendor auth/API is required for Windows-native account support. |
| Add/pair glasses | App add-device flow; triple-press function button enters blue-blinking pairing mode; pairing must be completed inside Hi Rokid | Manual official-app handoff; Windows ADB discovery is separate | Preserve native pairing. Do not treat Windows Bluetooth pairing as app binding. |
| Multiple device management | App release notes describe multi-device connection and management | Partial: Windows selector can choose currently ADB-authorized devices | Add user-facing device profiles only after stable device identity and pairing state are available. |
| Device overview / battery / connectivity | Device settings and FAQ | Partial: read-only ADB snapshot | Improve parsers and report unknown distinctly from false/offline. |
| Glasses display settings / global display height | App release notes explicitly place global display height under Glasses settings → Glasses display settings | Not implemented; read-only Android display diagnostics only | Identify the exact glasses-side service/config and reversible command. Do not substitute Android wm size/density or brightness. Requires hardware validation. |
| Translation / display settings | FAQ says Translation → Display Settings exposes font size, display area and display panel size | Not implemented as controls | Determine whether these are app-local/phone-side settings or glasses-side settings; only expose controls after protocol/API confirmation. |
| Teleprompter | App supports script management; display settings include font size, scrolling speed and text alignment | Not implemented | Windows script editor/sync requires supported app/SDK route; do not assume ADB can write the app's private data. |
| Media capture settings | Function button photo/video behavior can be changed in Hi Rokid; recent app notes add interval recording and photo preview | Not implemented | Need exact settings and device-side command contract. Physical capture remains available on glasses. |
| Gallery / media import | Gallery uses phone photo library with permission; import requires app connection and phone Wi-Fi; imported media is transferred to phone and automatically removed from glasses | Partial: ADB file listing, pull-to-PC and PC-to-glasses file copy | ADB transfer is not Gallery parity. Implement actual Wi-Fi transfer only with documented/authenticated protocol; preserve original files and verify import semantics. |
| Instant Sync | App release notes describe automatic sync of new photos to phone | Not implemented | Requires official sync protocol/app authorization; no fake background sync. |
| Device rename / audio recording management | App release notes describe customizable device names and audio recordings | Not implemented | Determine whether metadata is local to phone app or stored on glasses; do not write unknown preference stores. |
| System / firmware update | Hi Rokid Settings → Devices → System; app checks and installs updates | Official-app handoff only | No public Windows OTA API established. Must preserve vendor update validation, battery and recovery safeguards. The official 1.17.0 app download page states a YodaOS-Sprite 1.29.013 minimum. |
| AI model selection / Vision AI | Official app download page and release notes describe AI model selection and Vision AI | Official-app handoff only | Cloud/account/region-bound services need vendor-supported API. |
| AI assistant / calls / voice notifications | Official app pages and release notes describe assistant, call management, notification and voice-assistant settings | Not implemented | Map each control from the actual installed app version; distinguish phone-side permissions from glasses-side settings. |\n| Meeting recording / transcription / summaries | FAQ documents voice recording, meeting transcription, AI summaries and photo capture during meetings; recent release notes add multilingual transcription and multimodal meeting notes | Not implemented | Requires authorized audio/camera and cloud processing paths; do not create a fake local transcription control. |\n| Live subtitles | Official FAQ documents subtitles for calls, app calls, face-to-face conversations and meetings | Not implemented | Identify supported language and audio routing; requires the appropriate live audio session. |\n| Live streaming | Official FAQ documents RTMP streaming with Wi-Fi, URL and stream key configuration | Not implemented | Implement only with secure credential storage and documented camera/stream access; never log stream keys. |\n| Toolbox / phone remote control | Official FAQ describes app installation and phone-button/touchpad remote control | Partial: AIX CLI developer operations exist; full phone remote-control surface is not implemented | Separate public AIX developer tooling from the consumer Toolbox. Map the actual commands and permission prompts. |
| Translation services | Live translation, offline model download, bilingual display and optional audio; Bluetooth audio translation features vary by release | Official-app handoff only | CXR-L does not establish entitlement to private translation/cloud APIs. A future companion can expose only verified CXR-L capabilities. |
| Navigation / maps / addresses | Official app page describes navigation; release notes mention maps, Home/Work and travel mode | Official-app handoff only | Requires supported account/location/maps service APIs. |
| Agent Store / AIUI agents | App download page describes Agent Store; AIX CLI exposes developer inventory and local package operations | Partial: AIX CLI inventory/install/launch plus new read-only Hi Rokid cloud diagnostics (AssistServer/provider metadata, AIX/runtime versions, AIUI Logcat extract); exact cloud Agent ID/version inventory is still not exposed by a documented public API | Keep installed AIX packages distinct from built-in agents and cloud catalog. Continue investigating a supported cloud inventory/API or documented provider contract; never bypass signature permissions or infer cloud version from AssistServer version. |
| Glass-side widgets | Official app release notes mention customizable widgets; AIUI CLI supports widget layout/launch | Partial: AIX CLI widget layout/launch and Windows widgets are separate | Verify on-glasses rendering and distinguish Windows dashboard widgets from glasses widgets. |
| Cloud resource package refresh | Hi Rokid developer/resource workflow | Official-app handoff only | Local `.aix` install is not cloud resource refresh. Need documented cloud API or handoff. |
| User guide / tutorials / Discover | App listing describes User Guide/Discover content | Not implemented | Could add links/content only where publicly accessible; app-personalized content remains official-app handoff. |
| App services / imaging / head-up display | Recent release notes list imaging settings, interval capture, Head-Up Display and Instant Sync | Not implemented | Version/model/region dependent; obtain the user's app version and hardware evidence before implementing device commands. |
| Head-Up Display / wear detection | Version 1.17.0 adds a Head-Up Display guide; release notes also refine wear-detection setup | Not implemented | Model/firmware-specific; map triggers and supported settings before implementation. |
| Camera / imaging controls | Settings > App Services > Imaging; interval recording, voice controls, photo preview and Instant Sync | Not implemented | Need the exact imaging controls and a supported camera command API. |
| Glasses app order / permissions | Version 1.14.0 adds app-order customization and third-party app permission management | Not implemented | Need vendor-supported app manager interfaces; do not edit private settings files. |
| Translation audio sources / DuoTalk | Version 1.12.0 adds Podcasts audio source and phone audio playback for two-way translation | Official-app handoff only | Audio routing and translation service state must be authorized and hardware-tested. |
| Vision / AI interaction | Version 1.11.3 adds Vision for real-time scene descriptions; version 1.15 adds phone text input to AI Assistant | Official-app handoff only | Cloud/model/region entitlements are not exposed by the current Windows integration. |
| Shortcuts / helmet mode | Release notes describe custom voice shortcuts and Helmet Mode | Not implemented | Need exact settings schema, wake-word behavior and device-side API. |
| Audio modes / voice notifications | Release notes describe audio routing, selectable audio modes and voice notifications | Not implemented | Separate Bluetooth routing, glasses volume and app notification preferences. |
| Live subtitles / translation audio | Release notes describe subtitles, spoken translation and language-specific controls | Official-app handoff only | Use a verified live audio session; no synthetic translation status. |
| Audio routing / gestures / touchpad actions | Release notes describe audio routing and customizable two-finger gestures | Not implemented | Need exact menu schema and supported device command path. |
| Diagnostics | Android/ADB system diagnostics | Partial: ADB snapshot, display report, logs | Add app/service version, package/activity and transport diagnostics without collecting secrets. |

## Publicly evidenced Hi Rokid menu map

The public release notes and FAQ expose the following menu entries and feature surfaces. This is a source-backed menu map, not a claim that every item appears in every regional build.

### Home
- Quick controls for common glasses actions.
- Translation.
- Teleprompter.
- Call Management.
- Imaging / camera controls.
- AI Assistant.
- Agent Store (Rokid Glasses).
- Navigation.
- Recording / Meeting Minutes.
- Subtitles and Live Streaming (availability depends on app/device/region).

### Glasses settings
- Device settings and device management.
- Glasses display settings, including global display height.
- Glasses app order.
- Audio routing.
- Customizable two-finger gestures and touchpad actions.
- Helmet Mode.
- Wear Detection.
- Device name and audio recording management.
- System / firmware update.

### Translation
- Source and target languages / translation model selection.
- Online and downloaded offline language models.
- DuoTalk two-way translation.
- Audio Sources, including Podcasts on supported glasses.
- Spoken translation / audio playback settings.
- Translation display settings: font size, display area and display panel size.

### App Services / Imaging
- Imaging settings.
- Interval recording with voice controls.
- Photo preview.
- Instant Sync.
- Capture settings and import behavior.

### Toolbox / developer surfaces
- Local app installation for supported glasses.
- Phone-based remote control / touchpad.
- Text input for glasses apps.
- Third-party app permission management.
- AIUI Developer options and agent debugging.
- Glass-side widgets and app management.

### User Guide / Discover
- Head-Up Display guide.
- Touchpad gesture and swipe guides.
- Single-tap Home behavior.
- Playbook / tutorials and product guidance.

### Account, region and service surfaces
- Rokid account registration/sign-in and consent.
- Region-specific service nodes and feature availability.
- AI model selection / Vision.
- Feedback and support ticketing.

## Current RGRV101DC implementation (verified in source)

- Separate top-level Hi Rokid workspace; the existing RGRV101DC workspace remains separate.
- Overview and device pages: read-only Android/ADB state.
- Pairing page: explains native in-app pairing and links to official instructions; no false cloud-bound status.
- Display page: read-only diagnostics only; no global display-height control.
- AIUI page: official AIX CLI inventory, Developer Mode, Widget layout, local AIX install and widget launch.
- Windows widgets: independent Windows dashboard widgets; not the same as glasses-side widgets.
- Media: ADB scans common public storage folders, pulls a selected file to PC, and now pushes a selected file from PC into a media folder on glasses. This is file transfer, not Hi Rokid Gallery/Instant Sync parity.
- Resources: documents official cloud resource workflow; no private cloud API is claimed.
- AI services: official-app handoff; no fabricated cloud controls.
- Mobile bridges: iPhone and Android companion architecture is documented, but native CXR-L clients/adapters are not yet implemented.
- Diagnostics: read-only ADB report.
- BLE channel page: active BLE advertisement scan and read-only GATT service/characteristic enumeration through Windows Bluetooth APIs. It does not pair/bond, write characteristics, perform Hi Rokid account binding, or claim proprietary protocol compatibility.

## Implementation rules

1. Maintain separate states: discovered over ADB, Bluetooth paired, Hi Rokid account-bound, CXR-L authorized, CXR-L link connected, and session/scene ready. Never collapse them into one "connected" flag.
2. ADB shell access is not proof of official Hi Rokid app pairing or cloud login.
3. Never infer a setting's write command from its visible label. First locate a documented API, vendor command, or verified reversible device-side setting.
4. Do not claim Gallery, OTA, Agent Store, cloud resource refresh, translation, account binding or firmware support from a local file copy or CLI exit code.
5. Keep user data and credentials on their owning platform. Do not extract private app databases or tokens.
6. Test every mutating command on real glasses, verify read-back, and provide rollback before enabling it in the UI.
7. Keep the RGRV101DC project isolated from the separate RE:Vision WOL application.

## Immediate work order

1. Finish read-only device/package/service discovery needed to identify supported device-side settings.
2. Identify the exact display-height and display-panel control path before adding sliders or buttons.
3. Expand diagnostics to include Hi Rokid package/version, exported activities and service state where Android permits.
4. Complete safe two-way file transfer while keeping it clearly separate from Gallery import/Instant Sync.
5. Build a per-screen parity checklist against the user's installed Hi Rokid version; validate model/firmware-dependent features.
6. Implement Android and iOS CXR-L companions only against the current official SDK artifacts and real device tests.
7. Leave account, cloud Agent Store, OTA and private app settings as explicit official-app handoffs until Rokid provides supported APIs.
