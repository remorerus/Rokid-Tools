# RGRV101DC — AIUI CLI setup

The AIUI inventory and local AIX operations use Rokid's official AIX CLI. This is a developer tool and is not bundled into the Windows application.

## Requirements

- Windows 10/11 x64
- Node.js 20 or later (npm is included with the Node.js installer)
- Android Debug Bridge (the RGRV101DC preview package includes platform-tools)
- USB or network ADB authorization for the glasses; Developer Mode is required for some development operations

## Install

In a terminal:

```powershell
node --version
npm --version
npm install -g @yodaos-pkg/aix-cli
aix --help
```

Or open RGRV101DC → AIUI-агенты → **Проверить / установить AIX CLI**. The application checks Node.js/npm, asks before installing the official CLI, runs the npm installation, and verifies `aix --help`.

If Node.js is missing, install Node.js 20+ from https://nodejs.org/, restart RGRV101DC, and run the check again.

## Device inventory

Select the authorized glasses in the device list and run **Обновить список агентов**. The official `aix device --serial <serial>` command reports Developer Mode, Widget readiness/layout, and installed AIX agents. The complete CLI output remains visible for diagnosis if its format changes.

## Hi Rokid cloud-resource diagnostics

In RGRV101DC → AIUI-агенты, use **Диагностика облачного AIUI**. This is a separate, read-only collection and does not confuse the local AIX inventory with the resource package downloaded through Hi Rokid.

The report includes:
- AssistServer package version metadata, APK path, a read-only APK copy with SHA-256, services and registered ContentProviders;
- registered ActivityManager providers/services;
- Android build identity and installed package paths;
- read-only root queries against the two provider authorities observed on the device;
- the official `aix device` output, AIX CLI version and selected local runtime version;
- complete Logcat plus a filtered AIUI/AssistServer/DevelopAgent/AIX extract;
- TXT files, `manifest.json`, interpretation notes and a ZIP archive.

A provider `SecurityException` is recorded as an access restriction, never interpreted as an empty agent list. AssistServer's APK version is not the cloud agent version. The tool reports an Agent ID or cloud version only when the device output or logs explicitly contain it. It does not guess provider methods/URIs, bypass signature permissions, or trigger a cloud update.

The regular **Полный пакет диагностики** also includes AssistServer/provider metadata and the filtered AIUI Logcat extract.

## Scope distinction

- `aix install` installs a local project or `.aix` package over ADB.
- It is not the same as publishing an agent in AIUI Studio or downloading the cloud resource package through Hi Rokid.
- The Windows application must never report a cloud resource update as completed based on a local ADB install.

Official documentation: https://open.rokid.com/aiui/tools/cli?lang=en-US&version=latest
