# RGRV101DC companion bridge protocol (draft 1)

This contract is shared by the iPhone and Android-tablet companions. It is part of RGRV101DC only.

## Discovery and trust

1. The Windows app advertises `_rgrv101dc._tcp.local` over Bonjour/mDNS and shows a one-time pairing code.
2. A companion discovers the desktop and the user confirms the same code on both screens.
3. Pairing exchanges a short-lived nonce and a per-companion random token. The desktop stores only a token hash; the companion stores its token in Keychain (iOS) or Android Keystore.
4. Session traffic uses TLS with certificate pinning. Do not fall back silently to plaintext HTTP/WebSocket.
5. Tokens, pairing codes, SDK secrets, and raw account credentials are never written to diagnostics.

## Session model

- Companions identify themselves as `ios` or `android` and have independent IDs.
- Both may be registered at once and shown in the Windows UI.
- A single glasses-control lease is active at a time. The user can switch the lease between iPhone and Android tablet; the bridge must not issue simultaneous conflicting control commands.
- Disconnecting one companion must not unpair the glasses or invalidate the other companion.
- Mobile background execution is best-effort. The desktop reports stale/offline state instead of claiming the phone is still connected.

## Message envelope

All messages are UTF-8 JSON objects with these required fields:

```json
{
  "protocol": "rgrv101dc.bridge/1",
  "messageId": "uuid",
  "kind": "request",
  "operation": "session.status",
  "payload": {},
  "sentAtUtc": "2026-11-29T00:00:00Z"
}
```

Responses echo `messageId`, set `kind` to `response`, and include `ok`, `payload` or a structured `error`. Events use `kind: "event"`.

## Initial allowlisted operations

- `bridge.hello`: platform, companion version, SDK version, Hi Rokid installed/running state.
- `session.status`: SDK authorization state, CXR link state, glasses session state.
- `session.start` / `session.stop`: user-approved CXR-L session lifecycle.
- `glasses.capabilities`: explicit capability flags with evidence/version.
- `glasses.capture.photo`: only if the installed CXR-L version documents and enables it.
- `glasses.audio.start` / `glasses.audio.stop`: only if documented and user-authorized.
- `glasses.view.open` / `glasses.view.close`: only if documented and implemented.
- `diagnostics.snapshot`: sanitized state and last error codes.

No arbitrary shell, ADB, file-system, or account-management operation is exposed over this channel.

## Capability states

Each capability is reported as one of:
- `supported` — implemented and verified against the matching SDK documentation.
- `requires_user_action` — the official Hi Rokid app must be opened or the user must approve.
- `unsupported_by_public_sdk` — no public API has been established.
- `not_verified` — implementation or physical-device behavior is not yet verified.

## Important separation

This companion protocol does not claim to implement Hi Rokid's private pairing, cloud account, Agent Store, or cloud resource-update APIs. AIUI cloud resource refresh remains the official AIUI Studio publication + Hi Rokid resource update flow unless Rokid publishes a supported API.
