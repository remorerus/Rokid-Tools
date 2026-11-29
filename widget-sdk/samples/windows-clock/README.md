# Native Windows clock widget sample

Build on Windows with the .NET 8 SDK:

    dotnet publish WindowsClockWidget.csproj -c Release -o publish

Create a ZIP package whose root contains:
- widget.json
- Example.ClockWidget.dll
- Example.ClockWidget.deps.json (if generated)
- any private dependency DLLs required by the widget

Then install the ZIP in RGRV101DC → Hi Rokid → Windows-виджеты.

The widget uses a WinForms timer and requires no device connection. It demonstrates the host contract and can be extended with context.RunAdbAsync(...) to read data from the currently selected glasses.
