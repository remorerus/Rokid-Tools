# RGRV101DC native Windows widget SDK

This is a native Windows extension point for the Hi Rokid workspace. It is separate from Rokid AIUI Widgets that run on the glasses.

## Package format

Create a ZIP with widget.json in its root, the widget assembly, and any private dependency files.

Example widget.json:

    {
      "id": "example.clock",
      "name": "Clock widget",
      "version": "1.0.0",
      "description": "A sample clock panel",
      "entryAssembly": "Example.ClockWidget.dll",
      "entryType": "Example.ClockWidget.ClockWidget"
    }

The entry type must implement RGRV101DC.WidgetSdk.IHiRokidWidget and have a public parameterless constructor. Reference RGRV101DC.WidgetSdk.dll from the SDK project. Implement CreateView and return a WinForms Control.

## Host services

- DeviceSerial — currently selected authorized glasses, if any.
- DataDirectory — the installed widget's own folder.
- RunAdbAsync(token, "shell", "getprop", "ro.product.model") — argument-safe ADB call to the currently selected glasses.
- Log(message) — writes to the RGRV101DC application log.

The host re-reads the selected device for each ADB call. Do not cache device serials. Respect cancellation tokens and keep long operations asynchronous.

## Install

RGRV101DC → Hi Rokid → Widgets → Установить виджет (.zip).

The host validates the manifest and rejects archive path traversal. Widgets are loaded into a separate collectible .NET AssemblyLoadContext. Their private dependencies should be included in the package; reference the shared SDK contract from the host output.

## Trust and scope

A Windows widget is executable .NET code and runs with the current Windows user's privileges. Only install packages from sources you trust. The SDK is an extension contract, not a sandbox.

These Windows widgets are not Rokid glasses AIUI widgets. For widgets displayed on the glasses, use the official AIUI AIX project format, declare entries in app.json, build a .aix package, and use the AIUI/AIX inventory and launch commands. A local AIX install is not a cloud resource publication.
