# RGRV101DC Assistant Bridge — ChatGPT-facing control plane

This bridge is a separate interface from the iPhone/Android CXR-L companions. It belongs to RGRV101DC and must never be placed in the separate RE:Vision WOL application.

## Purpose

Expose a narrow, auditable set of RGRV101DC capabilities to an authorized assistant through Model Context Protocol (MCP). The assistant talks to the Windows control center; it does not connect directly to Bluetooth, ADB, the glasses, or the mobile SDK.

## Intended topology

    ChatGPT / supported OpenAI client
                |
       authenticated MCP session
                |
       OpenAI Secure MCP Tunnel
       (outbound-only tunnel client)
                |
       Windows MCP host (localhost)
                |
       RGRV101DC command broker
          /             \
      local ADB       mobile bridge
                         /      \
                      Android   iOS
                       CXR-L    CXR-L
                          \      /
                         Rokid AI / Hi Rokid
                                |
                              glasses

The tunnel is optional for other MCP-capable clients; ChatGPT's supported connection path and plan/workspace permissions must be verified before deployment. Do not expose an unauthenticated public HTTP listener or open inbound router ports.

## Important ChatGPT availability constraint

OpenAI's current Help Center documentation says custom MCP server connections with full MCP support are available for Business and Enterprise/Edu workspaces; Pro can connect with read/fetch permissions. Free is not listed as having custom MCP server connections. Therefore:
- Build and test the MCP host independently of ChatGPT.
- Do not claim this ChatGPT account can connect to it until the actual account UI permits adding a custom MCP server.
- A separate OpenAI API / Responses API integration is another route, but requires its own API project, credentials, implementation and billing; it is not automatically included with ChatGPT.
- OpenAI Secure MCP Tunnel can connect a private local MCP server without exposing it publicly, but tunnel setup and product/account permissions are separate prerequisites.

## Tool groups — planned allowlist

### Read-only first
- `rgrv.status`: application, ADB server, connected device and selected transport status.
- `glasses.snapshot`: model, firmware/build, battery, Wi-Fi/Bluetooth and supported state values.
- `aiui.inventory`: installed AIX agents and widget layout, preserving raw output when parsing is uncertain.
- `bridge.companions`: registered iOS/Android companions, last-seen timestamps, SDK versions, session state and lease holder.
- `diagnostics.collect`: sanitized diagnostic snapshot and recent application errors.
- `logs.read`: bounded, redacted log excerpts.

### Explicitly confirmed write operations
- `glasses.settings.open`: open a named Android settings screen.
- `aiui.widget.launch`: launch a named installed AIUI widget using validated arguments.
- `device.action`: only individually allowlisted, low-risk operations with explicit user approval.
- `bridge.lease.switch`: transfer the single active control lease to a selected companion after confirmation.

Do not expose arbitrary shell, arbitrary ADB, filesystem access, process execution, package installation, account credentials, or unrestricted device commands as generic MCP tools.

## Safety and authorization

- Pair the Windows host with the assistant connector using a strong, revocable credential.
- Prefer OAuth or a short-lived scoped token where supported. Never embed a long-lived secret in source code or logs.
- Keep all secrets in Windows secure storage or environment-backed local configuration.
- Separate read-only tools from write tools. Mark read-only tools accurately in MCP metadata.
- Require explicit confirmation for device changes, installation, deletion, account-sensitive actions, or anything with side effects.
- Validate every argument against strict enums/ranges and selected device identity.
- Use a single command broker so ADB, CXR-L, and any future transport share policy, logging and device selection.
- Record action, caller, target device, result and timestamp; redact tokens, account identifiers and private media.
- Disconnect/revoke a companion without affecting the other companion or the official Hi Rokid pairing.
- The assistant bridge must not take over or rewrite native Hi Rokid pairing.

## Relationship to mobile CXR-L bridge

The mobile bridge remains a separate transport adapter. CXR-L is a public Android/iOS mobile SDK that operates through the Rokid AI application. Exact API signatures, authorization requirements and supported capabilities must be taken from the matching CXR-L release documentation and tested with the actual global Hi Rokid app and glasses firmware.

The GitHub repositories named `mobile-sdk-ios-docs` and `mobile-sdk-android-docs` describe the older Rokid Mobile SDK (account/binder/skill/device APIs). Do not treat those legacy APIs as CXR-L documentation or mix their credentials and API names into CXR-L adapters.

## Local Windows smoke test

After extracting the RGRV101DC preview ZIP, open the `assistant-bridge` subfolder and run `Test-AssistantBridge.cmd`. It launches the packaged MCP server as a child process, verifies MCP handshake and tool discovery, calls the read-only `rgrv_status` tool, and—if an authorized ADB device is visible—calls `glasses_snapshot` using fixed read-only queries. The summary omits device serials. It does not change glasses settings or issue control commands. For the most useful result, start RGRV101DC first so its bundled ADB/platform-tools path and ADB server are available.

## Current implementation status (2026-11-29)

- Added `RGRV101DC.AssistantBridge.csproj` and `Program.cs`: a standalone .NET 8 MCP stdio server using the official Model Context Protocol C# SDK 2.4.0.
- Phase-one tools are read-only: `rgrv_status`, `glasses_snapshot`, and `diagnostics_collect`. They do not accept arbitrary shell commands or arbitrary ADB arguments.
- Device snapshots require the exact serial from `rgrv_status` and re-check that ADB currently reports that exact endpoint as authorized before issuing fixed read-only queries.
- CI run 46297652908 passed: the Windows widget sample, MCP server build, MCP client handshake/tool discovery/status call, application publish, and artifact upload all succeeded. The MCP host is included under `publish/assistant-bridge` in the preview artifact.
- Windows RGRV101DC UI has a "Мобильные мосты" page, but it explicitly reports that Android and iOS SDK adapters are not connected.
- `mobile-bridge/README.md` and `mobile-bridge/PROTOCOL.md` remain architecture/protocol drafts; no companion apps or CXR-L adapters are implemented yet.
- The MCP protocol smoke test passed in CI (three tools discovered and `rgrv_status` called). The preview includes `Test-AssistantBridge.cmd` for a safe handshake/status check and optional read-only glasses snapshot on the user's Windows PC. No live glasses snapshot, tunnel profile, or end-to-end ChatGPT tool call has been verified.

### ChatGPT account constraint

OpenAI's current Help Center documentation lists custom MCP server connections for Business and Enterprise/Edu; Pro is limited to read/fetch permissions. Free is not listed as eligible for custom MCP server connections. Secure MCP Tunnel does not remove this workspace/account eligibility requirement. A separate Responses API integration is possible but requires an OpenAI API project/key and separate API billing.

### Next implementation sequence

1. Pass CI build and inspect the published artifact.
2. Run the MCP stdio host locally and validate tool discovery/calls with an MCP inspector/client.
3. Add the companion-independent command broker and scoped approval model.
4. Implement Android CXR-L adapter and test on the user's Android tablet.
5. Implement iOS CXR-L adapter on macOS/Xcode and test on the user's iPhone.
6. Choose the actual assistant connection path: eligible ChatGPT MCP workspace, or a separate Responses API client.
