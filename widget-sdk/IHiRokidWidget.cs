using System.Windows.Forms;

namespace RGRV101DC.WidgetSdk;

/// <summary>Stable contract implemented by native Windows widgets hosted by RGRV101DC.</summary>
public interface IHiRokidWidget
{
    string Id { get; }
    string Name { get; }
    string Version { get; }
    string Description { get; }
    Control CreateView(HiRokidWidgetContext context);
}

/// <summary>Host services exposed to a widget. Widgets execute with the current user's privileges.</summary>
public sealed class HiRokidWidgetContext
{
    private readonly Func<string[], CancellationToken, Task<HiRokidCommandResult>> _runAdb;
    private readonly Action<string> _log;
    public string? DeviceSerial { get; }
    public string DataDirectory { get; }

    public HiRokidWidgetContext(string? deviceSerial, string dataDirectory,
        Func<string[], CancellationToken, Task<HiRokidCommandResult>> runAdb, Action<string> log)
    {
        DeviceSerial = deviceSerial;
        DataDirectory = dataDirectory;
        _runAdb = runAdb;
        _log = log;
    }

    /// <summary>Runs an argument-safe ADB command against the selected glasses.</summary>
    public Task<HiRokidCommandResult> RunAdbAsync(CancellationToken cancellationToken = default, params string[] arguments)
        => _runAdb(arguments, cancellationToken);

    public void Log(string message) => _log(message ?? string.Empty);
}

public sealed record HiRokidCommandResult(int ExitCode, string Output)
{
    public bool Success => ExitCode == 0;
}
