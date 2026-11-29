# AIUI Widget sample for Rokid glasses

This is a starter **on-glasses AIUI Widget**, not a Windows dashboard plugin.

- Widget entry: widgets/clock/index
- Size family: 1x1
- Placement: persistent
- The widget refreshes its time while attached and stops its timer when detached.

## Build and install

Use the official Rokid AIX CLI with Node.js 20+ and an authorized ADB connection:

1. Enable AIUI Developer Mode on the glasses.
2. From this folder, use the official AIX CLI build/package workflow documented by Rokid.
3. Install the generated local .aix package with RGRV101DC → Hi Rokid → AIUI и агенты → Установить локальный .aix.
4. Select the agent/project and use Запустить AIUI-виджет на очках. Enter widgets/clock/index.
5. Inspect the actual glasses display and refresh Widget layout in the app.

A successful CLI exit means the command was accepted; verify that the Widget is visibly rendered on the glasses. Publishing cloud resources remains a separate AIUI Studio / Hi Rokid operation.

Official references:
- https://open.rokid.com/aiui/tutorials/framework/create-a-widget?lang=en-US&version=latest
- https://open.rokid.com/aiui/tools/cli?lang=en-US&version=latest
