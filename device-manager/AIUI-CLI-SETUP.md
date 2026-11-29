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

## Scope distinction

- `aix install` installs a local project or `.aix` package over ADB.
- It is not the same as publishing an agent in AIUI Studio or downloading the cloud resource package through Hi Rokid.
- The Windows application must never report a cloud resource update as completed based on a local ADB install.

Official documentation: https://open.rokid.com/aiui/tools/cli?lang=en-US&version=latest
