using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;

namespace RGRV101DC;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class SavedDevice
{
    public string Name { get; set; } = "";
    public string Serial { get; set; } = "";
    public string ConnectEndpoint { get; set; } = "";
    public string PairEndpoint { get; set; } = "";
    public string Transport { get; set; } = "Wi-Fi";
    public string Model { get; set; } = "";
}

internal sealed record Device(string Serial, string State, string Model, string Product, string Transport);

internal sealed partial class MainForm : Form
{
    readonly string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RGRV101DC", "DeviceManager");
    readonly List<SavedDevice> saved = new();
    readonly List<Device> devices = new();
    readonly List<string> mdnsEndpoints = new();
    readonly DataGridView grid = new();
    readonly ListBox savedList = new();
    readonly TextBox log = new();
    readonly Label status = new();
    readonly string adb;
    string powershellWorkingDirectory = @"C:\platform-tools";
    int remoteControlScalePercent = 125;
    Process? logcatProcess;
    Process? scrcpyProcess;
    IntPtr scrcpyWindow = IntPtr.Zero;
    long scrcpyOriginalStyle;
    Rectangle preScrcpyBounds;
    Form? detachedScrcpyForm;
    Panel? detachedScrcpyHost;
    bool movingScrcpyWindow;
    bool closingDetachedScrcpyForm;
    readonly TabControl workspaceTabs = new();
    readonly TabControl shellTabs = new();
    TabPage? hiRokidPage;
    readonly Panel screenHost = new();
    SplitContainer? contentAndMirror;
    readonly TextBox apkPathBox = new();

    public MainForm()
    {
        Text = "RGRV101DC — Rokid Control Center";
        Width = 1180; Height = 820; MinimumSize = new Size(1100, 760); WindowState = FormWindowState.Normal;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(12, 12, 12); ForeColor = Color.White;
        Font = new Font("Segoe UI", 9F);
        Directory.CreateDirectory(dataDir);
        LoadAppSettings();
        var legacyDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "REVision", "DeviceManager");
        var legacyProfiles = Path.Combine(legacyDataDir, "devices.json");
        var currentProfiles = Path.Combine(dataDir, "devices.json");
        if (!File.Exists(currentProfiles) && File.Exists(legacyProfiles)) File.Copy(legacyProfiles, currentProfiles);
        adb = new[] {
            Path.Combine(AppContext.BaseDirectory, "platform-tools", "adb.exe"),
            Path.Combine(AppContext.BaseDirectory, "adb.exe"),
            @"C:\platform-tools\adb.exe"
        }.FirstOrDefault(File.Exists) ?? Path.Combine(AppContext.BaseDirectory, "platform-tools", "adb.exe");
        LoadSaved();
        BuildUi();
        Shown += async (_, _) => await RefreshDevices();
        FormClosing += (_, _) =>
        {
            StopLogcat(false);
            StopScrcpy(false);
            CloseDetachedScrcpyWindow();
            // Stop the shared ADB server explicitly before the process exits.
            StopAdbServerOnExit();
        };
    }

    void SetInitialSplitterDistance(SplitContainer split, int desiredDistance, int panel1MinSize = 0, int panel2MinSize = 0)
    {
        void ApplyDistance()
        {
            var available = (split.Orientation == Orientation.Vertical ? split.ClientSize.Width : split.ClientSize.Height)
                - split.SplitterWidth;

            // A SplitContainer can receive its final size only after its parent layout runs.
            // Do not assign either minimum size until both panels can physically fit.
            if (available < panel1MinSize + panel2MinSize) return;

            if (panel1MinSize > 0) split.Panel1MinSize = panel1MinSize;
            if (panel2MinSize > 0) split.Panel2MinSize = panel2MinSize;

            var maximum = available - split.Panel2MinSize;
            if (maximum < split.Panel1MinSize) return;
            split.SplitterDistance = Math.Clamp(desiredDistance, split.Panel1MinSize, maximum);
            split.SizeChanged -= OnSizeChanged;
            split.HandleCreated -= OnHandleCreated;
        }

        void OnSizeChanged(object? sender, EventArgs e) => ApplyDistance();
        void OnHandleCreated(object? sender, EventArgs e)
        {
            if (split.IsHandleCreated)
                split.BeginInvoke((Action)ApplyDistance);
        }

        split.SizeChanged += OnSizeChanged;
        split.HandleCreated += OnHandleCreated;
        if (split.IsHandleCreated) split.BeginInvoke((Action)ApplyDistance);
    }

    void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 1, RowCount = 5 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 126));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 34));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        shellTabs.Dock = DockStyle.Fill;
        shellTabs.Appearance = TabAppearance.Normal;
        shellTabs.SizeMode = TabSizeMode.Fixed;
        shellTabs.ItemSize = new Size(150, 28);
        hiRokidPage = new TabPage("Hi Rokid") { BackColor = Color.FromArgb(12, 12, 12), ForeColor = Color.White };
        var managerPage = new TabPage("RGRV101DC") { BackColor = Color.FromArgb(12, 12, 12), ForeColor = Color.White };
        shellTabs.TabPages.Add(managerPage);
        shellTabs.TabPages.Add(hiRokidPage);
        managerPage.Controls.Add(root);
        Controls.Add(shellTabs);

        var header = new Panel { Dock = DockStyle.Fill };
        header.Controls.Add(new Label { Text = "RGRV101DC — Rokid Control Center", Font = new Font("Segoe UI Semibold", 16), AutoSize = true, ForeColor = Color.White, Location = new Point(0, 4) });
        header.Controls.Add(new Label { Text = "Rokid  •  ADB  •  scrcpy  •  APK  •  диагностика", AutoSize = true, ForeColor = Color.Silver, Location = new Point(330, 15) });
        var openHiRokid = new Button { Text = "ОТКРЫТЬ HI ROKID", Width = 180, Height = 34, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(Width - 230, 4), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(35, 75, 110), ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 9) };
        openHiRokid.FlatAppearance.BorderColor = Color.FromArgb(90, 130, 165);
        openHiRokid.Click += (_, _) => { if (hiRokidPage != null) shellTabs.SelectedTab = hiRokidPage; };
        header.Controls.Add(openHiRokid);
        root.Controls.Add(header, 0, 0);

        var workspace = new SplitContainer
        {
            Size = new Size(1200, 700),
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 7,
            Panel1MinSize = 250,
            Panel2MinSize = 420,
            SplitterDistance = Math.Max(280, (int)(ClientSize.Width * 0.31)),
            BackColor = Color.FromArgb(55, 55, 55)
        };
        root.Controls.Add(workspace, 0, 1);

        var left = new SplitContainer
        {
            Size = new Size(360, 600),
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 7,
            Panel1MinSize = 150,
            Panel2MinSize = 100,
            SplitterDistance = 340,
            BackColor = Color.FromArgb(55, 55, 55)
        };
        workspace.Panel1.Controls.Add(left);

        var found = Section("Устройства");
        left.Panel1.Controls.Add(found);
        grid.Dock = DockStyle.Fill; grid.BackgroundColor = Color.FromArgb(18, 18, 18);
        grid.BorderStyle = BorderStyle.None; grid.GridColor = Color.FromArgb(60, 60, 60);
        grid.EnableHeadersVisualStyles = false; grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(38, 38, 38);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White; grid.DefaultCellStyle.BackColor = Color.FromArgb(18, 18, 18);
        grid.DefaultCellStyle.ForeColor = Color.White; grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(45, 75, 105);
        grid.DefaultCellStyle.SelectionForeColor = Color.White; grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false; grid.ReadOnly = true; grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        foreach (var c in new[] { "Устройство", "Сост.", "Тип" }) grid.Columns.Add(c, c);
        ((Panel)found.Tag!).Controls.Add(grid);

        var savedBox = Section("Сохранённые");
        left.Panel2.Controls.Add(savedBox);
        savedList.Dock = DockStyle.Fill; savedList.BackColor = Color.FromArgb(18, 18, 18);
        savedList.ForeColor = Color.White; savedList.BorderStyle = BorderStyle.None;
        ((Panel)savedBox.Tag!).Controls.Add(savedList);

        contentAndMirror = new SplitContainer
        {
            Size = new Size(840, 600),
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 7,
            Panel1MinSize = 300,
            Panel2MinSize = 260,
            SplitterDistance = Math.Max(420, (int)(workspace.Panel2.Width * 0.62)),
            BackColor = Color.FromArgb(55, 55, 55),
            Panel2Collapsed = true
        };
        workspace.Panel2.Controls.Add(contentAndMirror);
        workspaceTabs.Dock = DockStyle.Fill;
        workspaceTabs.Appearance = TabAppearance.Normal;
        contentAndMirror.Panel1.Controls.Add(workspaceTabs);
        screenHost.Dock = DockStyle.Fill;
        screenHost.BackColor = Color.Black;
        contentAndMirror.Panel2.Controls.Add(screenHost);
        BuildAppsTab();
        BuildRemoteControlTab();
        BuildAiuiTab();
        BuildFilesTab();
        BuildControlsTab();
        BuildDiagnosticsTab();
        BuildHiRokidWorkspace(hiRokidPage);
        shellTabs.SelectedTab = managerPage;

        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, BackColor = BackColor, Padding = new Padding(0, 3, 0, 0), AutoScroll = false };
        root.Controls.Add(bar, 0, 2);
        Button(bar, "Обновить устройства", async () => await RefreshDevices());
        Button(bar, "Подключить сохранённое", async () => await ConnectSaved());
        Button(bar, "Сохранить выбранное", SaveCurrent);
        Button(bar, "Новое сопряжение", PairNew);
        Button(bar, "Забыть профиль", Forget);
        Button(bar, "Открыть экран", StartScrcpy);
        Button(bar, "Открепить экран", DetachScrcpy);
        Button(bar, "Закрепить экран", AttachScrcpy);
        Button(bar, "Закрыть экран", () => StopScrcpy(true));
        Button(bar, "Запустить Logcat", StartLogcat);
        Button(bar, "Остановить Logcat", () => StopLogcat(true));
        Button(bar, "Выделить журнал", SelectAllLog);
        Button(bar, "Копировать журнал", CopyLog);
        Button(bar, "Сохранить TXT", ExportText);
        Button(bar, "Экспорт JSON", ExportJson);
        Button(bar, "Быстрые команды", ShowQuickCommands);
        Button(bar, "Системные настройки", async () => await RunQuickCommand("Системные настройки", "android.settings.SETTINGS"));
        Button(bar, "PowerShell", OpenPowerShell);
        Button(bar, "Путь PowerShell", ChoosePowerShellDirectory);

        var logSection = Section("Консоль и журнал работы");
        root.Controls.Add(logSection, 0, 3);
        log.Dock = DockStyle.Fill; log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical;
        log.BackColor = Color.FromArgb(5, 5, 5); log.ForeColor = Color.Gainsboro;
        log.BorderStyle = BorderStyle.None; log.Font = new Font("Consolas", 9);
        ((Panel)logSection.Tag!).Controls.Add(log);

        status.Dock = DockStyle.Fill; status.ForeColor = Color.Silver; status.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(status, 0, 4);
        RefreshSaved();
        WriteLog(File.Exists(adb) ? "ADB найден: " + adb : "ADB не найден. Ожидается platform-tools рядом с программой.");
        WriteLog("Профили устройств хранятся локально в " + dataDir);
        WriteLog("scrcpy встраивается в правую панель; его можно открепить в отдельное окно и закрепить обратно.");
        WriteLog("Кнопка «Системные настройки» открывает системные настройки непосредственно на выбранных очках.");
    }

    Panel Section(string title)
    {
        var outer = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(17, 17, 17), Padding = new Padding(9), Margin = new Padding(5) };
        var heading = new Label { Text = title, Dock = DockStyle.Top, Height = 26, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 10) };
        var inner = new Panel { Dock = DockStyle.Fill, BackColor = outer.BackColor, Padding = new Padding(0, 5, 0, 0) };
        outer.Controls.Add(inner);
        outer.Controls.Add(heading);
        outer.Tag = inner;
        return outer;
    }

    void Button(FlowLayoutPanel p, string caption, Action action)
    {
        var b = new Button { Text = caption, AutoSize = true, Height = 32, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(38, 38, 38), ForeColor = Color.White, Margin = new Padding(0, 0, 6, 5) };
        b.FlatAppearance.BorderColor = Color.FromArgb(75, 75, 75);
        b.Click += (_, _) => action();
        p.Controls.Add(b);
    }

    async Task<(int Code, string Output)> Adb(params string[] args)
    {
        if (!File.Exists(adb)) return (-1, "Не найден adb.exe: " + adb);
        var psi = new ProcessStartInfo(adb) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = new Process { StartInfo = psi };
        var output = new StringBuilder();
        p.OutputDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
        try
        {
            p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
            await p.WaitForExitAsync(cts.Token);
            return (p.ExitCode, output.ToString().Trim());
        }
        catch (OperationCanceledException) { try { p.Kill(true); } catch { } return (-2, "ADB timeout: 25 секунд."); }
        catch (Exception ex) { return (-3, ex.Message); }
    }

    async Task RefreshDevices()
    {
        status.Text = "Поиск устройств...";
        var start = await Adb("start-server");
        var list = await Adb("devices", "-l");
        var mdns = await Adb("mdns", "services");
        devices.Clear();

        // A single pair of Rokid glasses can appear twice in ADB: once as a
        // classic host:port connection and once as an mDNS TLS connection.
        // Resolve a device-side identity before populating the physical-device list.
        async Task<string> PhysicalIdentity(string serial)
        {
            foreach (var property in new[] { "ro.serialno", "ro.boot.serialno" })
            {
                var value = await Adb("-s", serial, "shell", "getprop", property);
                var candidate = value.Output.Trim();
                if (value.Code == 0 && !string.IsNullOrWhiteSpace(candidate) &&
                    !candidate.Equals("unknown", StringComparison.OrdinalIgnoreCase) &&
                    candidate != "0")
                    return "serial:" + candidate;
            }

            // Some builds do not expose ro.serialno; Android ID is a fallback
            // that is shared by simultaneous ADB transports to the same device.
            var androidId = await Adb("-s", serial, "shell", "settings", "get", "secure", "android_id");
            var id = androidId.Output.Trim();
            if (androidId.Code == 0 && !string.IsNullOrWhiteSpace(id) &&
                !id.Equals("null", StringComparison.OrdinalIgnoreCase) &&
                !id.Equals("unknown", StringComparison.OrdinalIgnoreCase))
                return "android-id:" + id;

            // Never merge two devices solely because their model/product match.
            return "adb:" + serial;
        }

        var physicalDevices = new Dictionary<string, Device>(StringComparer.OrdinalIgnoreCase);
        var activeIdentityBySerial = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in list.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Skip(1))
        {
            var parts = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || parts[0].StartsWith("*")) continue;
            string Attr(string key) => parts.FirstOrDefault(x => x.StartsWith(key + ":", StringComparison.Ordinal))?.Substring(key.Length + 1) ?? "";
            var serial = parts[0];
            var isNetworkAdb = serial.StartsWith("adb-", StringComparison.OrdinalIgnoreCase) ||
                serial.Contains("_adb-tls-connect", StringComparison.OrdinalIgnoreCase) ||
                serial.Contains(":", StringComparison.Ordinal);
            // Keep the internal value "Wi-Fi" because saved-profile logic uses it.
            var transport = isNetworkAdb ? "Wi-Fi" : "USB";
            var candidate = new Device(serial, parts[1], Attr("model"), Attr("product"), transport);
            var identity = parts[1] == "device" ? await PhysicalIdentity(serial) : "adb:" + serial;
            if (parts[1] == "device") activeIdentityBySerial[serial] = identity;

            if (!physicalDevices.TryGetValue(identity, out var existing) ||
                (serial.Contains("_adb-tls-connect", StringComparison.OrdinalIgnoreCase) &&
                 !existing.Serial.Contains("_adb-tls-connect", StringComparison.OrdinalIgnoreCase)))
                physicalDevices[identity] = candidate;
        }

        // Reconcile saved profiles only when both transports are currently online
        // and device-side identity proves they are the same physical glasses.
        // Keep one profile and prefer the TLS transport; never delete offline profiles.
        var savedGroups = saved
            .Where(p => activeIdentityBySerial.ContainsKey(p.Serial))
            .GroupBy(p => activeIdentityBySerial[p.Serial], StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .ToList();
        var savedChanged = false;
        foreach (var group in savedGroups)
        {
            var keep = group.OrderByDescending(p => p.Serial.Contains("_adb-tls-connect", StringComparison.OrdinalIgnoreCase)).First();
            var active = physicalDevices[group.Key];
            keep.Serial = active.Serial;
            keep.Transport = active.Transport;
            if (active.Transport == "Wi-Fi") keep.ConnectEndpoint = Endpoint(active.Serial);
            foreach (var duplicate in group.Where(p => !ReferenceEquals(p, keep)).ToList())
                saved.Remove(duplicate);
            savedChanged = true;
            WriteLog($"[DEVICES] Объединены сохранённые профили одного устройства: {group.Count()} → 1 ({keep.Name}).");
        }
        if (savedChanged)
        {
            var path = Path.Combine(dataDir, "devices.json");
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(saved, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, path, true);
        }

        devices.AddRange(physicalDevices.Values);
        grid.Rows.Clear();
        foreach (var d in devices)
        {
            var profile = saved.FirstOrDefault(x => x.Serial == d.Serial || (!string.IsNullOrEmpty(x.ConnectEndpoint) && d.Serial.Contains(x.ConnectEndpoint, StringComparison.OrdinalIgnoreCase)));
            var transportLabel = d.Transport == "Wi-Fi" ? "Wi-Fi / TCP-IP" : "USB";
            grid.Rows.Add(profile?.Name ?? (d.Model.Length > 0 ? d.Model : d.Product.Length > 0 ? d.Product : d.Serial), d.State, transportLabel);
        }
        var endpoints = MdnsEndpoints(mdns.Output);
        mdnsEndpoints.Clear(); mdnsEndpoints.AddRange(endpoints);
        foreach (var endpoint in endpoints) WriteLog("Найден Wi-Fi endpoint: " + endpoint);
        WriteLog($"Поиск завершён. Физических устройств: {devices.Count}; Wi-Fi endpoints: {endpoints.Count}; исходных ADB-подключений: {Math.Max(0, list.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length - 1)}.");
        status.Text = $"Устройств: {devices.Count}   •   Wi-Fi endpoints: {endpoints.Count}";
        RefreshSaved();
        RefreshHiDeviceSelector();
    }

    static List<string> MdnsEndpoints(string text)
    {
        var found = new List<string>();
        foreach (var line in text.Split('\n'))
        {
            if (!line.Contains("adb-tls-connect", StringComparison.OrdinalIgnoreCase)) continue;
            var m = Regex.Matches(line, @"(?:\[[0-9a-fA-F:]+\]|[A-Za-z0-9._-]+):\d+");
            if (m.Count > 0 && !found.Contains(m[m.Count - 1].Value, StringComparer.OrdinalIgnoreCase)) found.Add(m[m.Count - 1].Value);
        }
        return found;
    }

    void LoadAppSettings()
    {
        try
        {
            var path = Path.Combine(dataDir, "settings.json");
            if (!File.Exists(path)) return;
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            if (document.RootElement.TryGetProperty("powershellWorkingDirectory", out var value))
            {
                var candidate = value.GetString();
                if (!string.IsNullOrWhiteSpace(candidate)) powershellWorkingDirectory = candidate;
            }
            if (document.RootElement.TryGetProperty("remoteControlScalePercent", out var scaleValue) &&
                scaleValue.TryGetInt32(out var scale))
                remoteControlScalePercent = Math.Clamp(scale, 100, 160);
        }
        catch { powershellWorkingDirectory = @"C:\platform-tools"; }
    }

    void SaveAppSettings()
    {
        var path = Path.Combine(dataDir, "settings.json");
        var tmp = path + ".tmp";
        var settings = new { powershellWorkingDirectory, remoteControlScalePercent };
        File.WriteAllText(tmp, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, path, true);
    }

    void OpenPowerShell()
    {
        try
        {
            if (!Directory.Exists(powershellWorkingDirectory))
            {
                MessageBox.Show(this,
                    "Папка не найдена:\r\n" + powershellWorkingDirectory + "\r\n\r\nНажмите «Путь PowerShell» и укажите актуальную папку.",
                    "RGRV101DC — PowerShell", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var psi = new ProcessStartInfo("powershell.exe")
            {
                UseShellExecute = true,
                WorkingDirectory = powershellWorkingDirectory
            };
            psi.ArgumentList.Add("-NoLogo");
            psi.ArgumentList.Add("-NoExit");
            Process.Start(psi);
            WriteLog("[PowerShell] Открыто окно в папке: " + powershellWorkingDirectory);
        }
        catch (Exception ex)
        {
            WriteLog("[PowerShell] Ошибка запуска: " + ex.Message);
            MessageBox.Show(this, ex.Message, "Не удалось открыть PowerShell", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void ChoosePowerShellDirectory()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Выберите папку, в которой должно открываться окно PowerShell.",
            UseDescriptionForTitle = true,
            SelectedPath = Directory.Exists(powershellWorkingDirectory) ? powershellWorkingDirectory : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        };
        if (dialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.SelectedPath)) return;
        powershellWorkingDirectory = Path.GetFullPath(dialog.SelectedPath);
        try
        {
            SaveAppSettings();
            WriteLog("[PowerShell] Рабочая папка сохранена: " + powershellWorkingDirectory);
            status.Text = "Путь PowerShell сохранён: " + powershellWorkingDirectory;
        }
        catch (Exception ex)
        {
            WriteLog("[PowerShell] Не удалось сохранить путь: " + ex.Message);
            MessageBox.Show(this, ex.Message, "Ошибка сохранения пути", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void LoadSaved()
    {
        try
        {
            var file = Path.Combine(dataDir, "devices.json");
            if (File.Exists(file)) saved.AddRange(JsonSerializer.Deserialize<List<SavedDevice>>(File.ReadAllText(file)) ?? new());
        }
        catch (Exception ex) { WriteLog("Ошибка чтения профилей: " + ex.Message); }
    }

    void Persist()
    {
        var path = Path.Combine(dataDir, "devices.json");
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(saved, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, path, true);
        RefreshSaved();
    }

    void RefreshSaved()
    {
        if (savedList.IsDisposed) return;
        var old = savedList.SelectedIndex;
        savedList.Items.Clear();
        foreach (var d in saved) savedList.Items.Add($"{d.Name}  [{d.Transport}]");
        if (old >= 0 && old < savedList.Items.Count) savedList.SelectedIndex = old;
    }

    async Task ConnectSaved()
    {
        var i = savedList.SelectedIndex;
        if (i < 0 || i >= saved.Count) { MessageBox.Show(this, "Выберите сохранённое устройство."); return; }
        var d = saved[i];
        if (d.Transport == "Wi-Fi")
        {
            if (string.IsNullOrWhiteSpace(d.ConnectEndpoint)) { MessageBox.Show(this, "Нет сохранённого connect IP:port. Запустите повторное сопряжение."); return; }
            var r = await Adb("connect", d.ConnectEndpoint);
            WriteLog("Подключение " + d.Name + ": " + r.Output);
            if (!r.Output.Contains("connected to", StringComparison.OrdinalIgnoreCase))
            {
                var scan = await Adb("mdns", "services");
                var endpoints = MdnsEndpoints(scan.Output);
                var replacement = ChooseEndpoint(endpoints, "Сохранённый адрес недоступен. Выберите обнаруженный connect endpoint для " + d.Name + ".");
                if (!string.IsNullOrWhiteSpace(replacement))
                {
                    var retry = await Adb("connect", replacement);
                    WriteLog("Повторное подключение: " + retry.Output);
                    if (retry.Code == 0 && (retry.Output.Contains("connected", StringComparison.OrdinalIgnoreCase) || retry.Output.Contains("already", StringComparison.OrdinalIgnoreCase)))
                        d.ConnectEndpoint = replacement;
                }
            }
        }
        else
        {
            var present = devices.Any(x => x.Serial == d.Serial && x.State == "device");
            if (!present) WriteLog("USB-профиль не найден. Подключите кабель, подтвердите USB debugging на устройстве и обновите поиск.");
            else WriteLog("USB-устройство уже подключено.");
        }
        await RefreshDevices();
        Persist();
    }

    void SaveCurrent()
    {
        var i = grid.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= devices.Count) { MessageBox.Show(this, "Выберите подключённое устройство."); return; }
        var d = devices[i];
        var name = Ask("Имя устройства:", d.Model.Length > 0 ? d.Model : d.Product);
        if (string.IsNullOrWhiteSpace(name)) return;
        var item = saved.FirstOrDefault(x => x.Serial == d.Serial) ?? new SavedDevice();
        item.Name = name.Trim(); item.Serial = d.Serial; item.Model = d.Model; item.Transport = d.Transport;
        if (d.Transport == "Wi-Fi")
        {
            item.ConnectEndpoint = Endpoint(d.Serial);
            if (string.IsNullOrWhiteSpace(item.ConnectEndpoint))
                item.ConnectEndpoint = ChooseEndpoint(mdnsEndpoints, "Выберите connect endpoint этого Wi-Fi устройства.");
        }
        if (!saved.Contains(item)) saved.Add(item);
        Persist(); WriteLog("Сохранён профиль: " + item.Name);
    }

    static string Endpoint(string serial)
    {
        var m = Regex.Match(serial, @"(?:\[[0-9a-fA-F:]+\]|[A-Za-z0-9._-]+):\d+");
        return m.Success ? m.Value : "";
    }

    async void PairNew()
    {
        using var f = new PairForm();
        if (f.ShowDialog(this) != DialogResult.OK) return;
        status.Text = "Выполняется ADB pairing...";
        var pair = await Adb("pair", f.PairAddress, f.PairCode);
        WriteLog("ADB pair: " + pair.Output);
        if (pair.Code != 0 || !pair.Output.Contains("Successfully paired", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "Сопряжение не подтверждено. Проверьте адрес и код на очках.\n\n" + pair.Output, "Ошибка сопряжения");
            return;
        }
        var scan = await Adb("mdns", "services");
        var endpoints = MdnsEndpoints(scan.Output);
        var endpoint = ChooseEndpoint(endpoints, "Сопряжение прошло. Выберите connect endpoint (это другой порт, не pairing port).");
        if (string.IsNullOrWhiteSpace(endpoint))
            endpoint = Ask("Введите connect IP:port из Wireless debugging (это другой порт):", "");
        if (string.IsNullOrWhiteSpace(endpoint)) { WriteLog("Сопряжение есть, подключение отложено: connect endpoint не указан."); return; }
        var connect = await Adb("connect", endpoint);
        WriteLog("ADB connect: " + connect.Output);
        await RefreshDevices();
        var current = devices.FirstOrDefault(x => x.Serial.Contains(endpoint, StringComparison.OrdinalIgnoreCase));
        var name = Ask("Имя для сохранения:", current?.Model ?? "Rokid Glasses");
        if (!string.IsNullOrWhiteSpace(name))
        {
            saved.RemoveAll(x => x.ConnectEndpoint.Equals(endpoint, StringComparison.OrdinalIgnoreCase));
            saved.Add(new SavedDevice { Name = name.Trim(), Serial = current?.Serial ?? endpoint, ConnectEndpoint = endpoint, PairEndpoint = f.PairAddress, Transport = "Wi-Fi", Model = current?.Model ?? "" });
            Persist();
        }
        status.Text = "Сопряжение завершено.";
    }

    static string ChooseEndpoint(List<string> endpoints, string caption)
    {
        if (endpoints.Count == 1) return endpoints[0];
        if (endpoints.Count == 0) return "";
        using var f = new Form { Text = "Выбор ADB endpoint", Width = 520, Height = 175, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(18, 18, 18), ForeColor = Color.White, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        f.Controls.Add(new Label { Text = caption, Left = 12, Top = 12, Width = 480, Height = 38, ForeColor = Color.White });
        var combo = new ComboBox { Left = 12, Top = 55, Width = 480, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.FromArgb(35, 35, 35), ForeColor = Color.White };
        combo.Items.AddRange(endpoints.Cast<object>().ToArray());
        combo.SelectedIndex = 0;
        var ok = new Button { Text = "Выбрать", Left = 330, Top = 92, Width = 75, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Отмена", Left = 417, Top = 92, Width = 75, DialogResult = DialogResult.Cancel };
        f.Controls.Add(combo); f.Controls.Add(ok); f.Controls.Add(cancel); f.AcceptButton = ok; f.CancelButton = cancel;
        return f.ShowDialog() == DialogResult.OK ? combo.SelectedItem?.ToString() ?? "" : "";
    }

    void Forget()
    {
        var i = savedList.SelectedIndex;
        if (i < 0 || i >= saved.Count) { MessageBox.Show(this, "Выберите профиль."); return; }
        var d = saved[i];
        if (MessageBox.Show(this, $"Удалить профиль «{d.Name}» с этого компьютера?\nADB-сопряжение на очках не удаляется.", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        saved.RemoveAt(i); Persist(); WriteLog("Удалён локальный профиль: " + d.Name);
    }

    void ShowQuickCommands()
    {
        var menu = new ContextMenuStrip();
        void AddSetting(string caption, string action) =>
            menu.Items.Add(caption, null, async (_, _) => await RunQuickCommand(caption, action));

        // Здесь остаются только быстрые команды, которые открывают разделы настроек Rokid.
        AddSetting("Отладка по Wi-Fi (Wireless debugging)", "__OPEN_WIRELESS_DEBUGGING__");
        AddSetting("Параметры разработчика", "android.settings.APPLICATION_DEVELOPMENT_SETTINGS");
        AddSetting("Специальные возможности", "android.settings.ACCESSIBILITY_SETTINGS");
        AddSetting("Приложения", "android.settings.MANAGE_APPLICATIONS_SETTINGS");
        AddSetting("Wi-Fi", "android.settings.WIFI_SETTINGS");
        AddSetting("Bluetooth", "android.settings.BLUETOOTH_SETTINGS");
        AddSetting("Энергосбережение", "android.settings.BATTERY_SAVER_SETTINGS");
        AddSetting("Информация об устройстве", "android.settings.DEVICE_INFO_SETTINGS");
        AddSetting("Экран", "android.settings.DISPLAY_SETTINGS");
        AddSetting("Звук", "android.settings.SOUND_SETTINGS");
        AddSetting("Способы ввода", "android.settings.INPUT_METHOD_SETTINGS");
        AddSetting("Дата и время", "android.settings.DATE_SETTINGS");
        menu.Show(Cursor.Position);
    }

    async Task RunQuickCommand(string caption, string action)
    {
        var i = grid.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= devices.Count)
        {
            MessageBox.Show(this, "Сначала выберите подключённое устройство.");
            return;
        }
        var d = devices[i];
        if (d.State != "device")
        {
            MessageBox.Show(this, "Устройство не авторизовано или недоступно. Текущее состояние: " + d.State);
            return;
        }
        status.Text = "Открывается раздел: " + caption;
        (int Code, string Output) r;
        if (action == "__OPEN_WIRELESS_DEBUGGING__")
        {
            // RGRV101DC: open the Wireless debugging tile preferences directly
            // through the Settings developer dashboard Activity. Do not fall back
            // to the general Settings or Developer Options screens.
            // Pass the same single shell command string as in the manually verified PowerShell command.
            // Quoted component names protect the literal '
            WriteLog($"Быстрая команда [{d.Serial}] {caption} — direct Wireless debugging screen: exit={r.Code}; {r.Output}");
            if (r.Code != 0)
                WriteLog("Не удалось открыть именно Wireless debugging. Общие параметры разработчика намеренно НЕ открываются как ложный резервный переход.");
        }
        else
        {
            r = await Adb("-s", d.Serial, "shell", "am", "start", "-a", action);
            WriteLog($"Быстрая команда [{d.Serial}] {caption}: exit={r.Code}; {r.Output}");
        }
        status.Text = r.Code == 0
            ? "Команда отправлена; проверьте, что раздел действительно открылся."
            : "Не удалось открыть раздел: " + r.Output;
    }

    void StartLogcat()
    {
        if (logcatProcess is { HasExited: false })
        {
            status.Text = "Logcat уже запущен.";
            return;
        }
        var i = grid.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= devices.Count)
        {
            MessageBox.Show(this, "Сначала выберите подключённое устройство.");
            return;
        }
        var d = devices[i];
        if (d.State != "device")
        {
            MessageBox.Show(this, "Устройство не авторизовано или недоступно: " + d.State);
            return;
        }
        if (!File.Exists(adb))
        {
            MessageBox.Show(this, "Не найден adb.exe: " + adb);
            return;
        }

        try
        {
            var psi = new ProcessStartInfo(adb)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("-s");
            psi.ArgumentList.Add(d.Serial);
            psi.ArgumentList.Add("logcat");
            psi.ArgumentList.Add("-v");
            psi.ArgumentList.Add("time");

            var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            process.OutputDataReceived += (_, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data)) WriteLog("[LOGCAT " + d.Serial + "] " + e.Data);
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data)) WriteLog("[LOGCAT stderr " + d.Serial + "] " + e.Data);
            };
            process.Exited += (_, _) =>
            {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke(new Action(() =>
                    {
                        if (ReferenceEquals(logcatProcess, process)) logcatProcess = null;
                        WriteLog("[LOGCAT] Процесс завершён, exit=" + process.ExitCode);
                        status.Text = "Logcat остановлен.";
                    }));
            };

            if (!process.Start())
            {
                WriteLog("[LOGCAT] Не удалось запустить процесс.");
                return;
            }
            logcatProcess = process;
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            WriteLog("[LOGCAT] Запущен для " + d.Serial + ". Полный поток сохраняется в журнал.");
            status.Text = "Logcat активен: " + d.Serial;
        }
        catch (Exception ex)
        {
            logcatProcess = null;
            WriteLog("[LOGCAT] Ошибка запуска: " + ex.Message);
            status.Text = "Не удалось запустить Logcat.";
        }
    }

    void StopLogcat(bool writeStatus)
    {
        var process = logcatProcess;
        logcatProcess = null;
        if (process == null) return;
        try
        {
            if (!process.HasExited) process.Kill(true);
            process.Dispose();
        }
        catch (Exception ex)
        {
            if (writeStatus) WriteLog("[LOGCAT] Ошибка остановки: " + ex.Message);
        }
        if (writeStatus)
        {
            WriteLog("[LOGCAT] Остановка запрошена.");
            status.Text = "Logcat остановлен.";
        }
    }

    void BrowseApk()
    {
        using var dialog = new OpenFileDialog { Filter = "Android package (*.apk)|*.apk|Все файлы (*.*)|*.*", Title = "Выбрать APK для установки" };
        if (dialog.ShowDialog(this) == DialogResult.OK) apkPathBox.Text = dialog.FileName;
    }

    void ApkDragEnter(object? sender, DragEventArgs e)
    {
        e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
    }

    void ApkDragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;
        var apk = files.FirstOrDefault(x => string.Equals(Path.GetExtension(x), ".apk", StringComparison.OrdinalIgnoreCase));
        if (apk == null) { status.Text = "Перетащите APK-файл."; return; }
        apkPathBox.Text = apk;
        _ = InstallApk();
    }

    async Task InstallApk()
    {
        var apk = apkPathBox.Text.Trim().Trim('"');
        if (!File.Exists(apk) || !string.Equals(Path.GetExtension(apk), ".apk", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "Укажите существующий файл .apk.");
            return;
        }
        var i = grid.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= devices.Count) { MessageBox.Show(this, "Сначала выберите устройство слева."); return; }
        var d = devices[i];
        if (d.State != "device") { MessageBox.Show(this, "Устройство не авторизовано или недоступно: " + d.State); return; }
        status.Text = "Установка APK на " + d.Serial + "...";
        WriteLog("[APK] Начата установка " + apk + " → " + d.Serial);
        var result = await Adb("-s", d.Serial, "install", "-r", apk);
        WriteLog("[APK] exit=" + result.Code + "; " + result.Output);
        if (result.Code == 0 && result.Output.Contains("Success", StringComparison.OrdinalIgnoreCase))
        {
            status.Text = "APK установлен: " + Path.GetFileName(apk);
        }
        else if (result.Output.Contains("INSTALL_FAILED_UPDATE_INCOMPATIBLE", StringComparison.OrdinalIgnoreCase))
        {
            status.Text = "Подпись APK не совпадает с установленной версией.";
            MessageBox.Show(this,
                "Android отклонил обновление: подпись нового APK отличается от подписи установленного приложения.\r\n\r\n" +
                "Безопасный вариант — собрать APK с исходным ключом подписи. Удаление старой версии может стереть её данные и настройки. " +
                "RGRV101DC не будет удалять приложение автоматически.",
                "Конфликт подписи APK", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        else
        {
            status.Text = "Установка APK не подтверждена. См. журнал.";
        }
    }

    async void StartScrcpy()
    {
        if (scrcpyProcess is { HasExited: false }) { status.Text = "scrcpy уже запущен."; AttachScrcpy(); return; }
        var i = grid.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= devices.Count) { MessageBox.Show(this, "Сначала выберите устройство слева."); return; }
        var d = devices[i];
        if (d.State != "device") { MessageBox.Show(this, "Устройство не авторизовано или недоступно: " + d.State); return; }
        var exe = Path.Combine(AppContext.BaseDirectory, "scrcpy", "scrcpy.exe");
        if (!File.Exists(exe))
        {
            MessageBox.Show(this, "Не найден scrcpy.exe. Проверьте комплектность папки scrcpy рядом с программой.");
            WriteLog("[SCRCPY] Не найден файл: " + exe);
            return;
        }
        try
        {
            preScrcpyBounds = Bounds;
            var title = "scrcpy — " + (string.IsNullOrWhiteSpace(d.Model) ? d.Serial : d.Model);
            var psi = new ProcessStartInfo(exe)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetDirectoryName(exe)!
            };
            psi.ArgumentList.Add("--serial"); psi.ArgumentList.Add(d.Serial);
            psi.ArgumentList.Add("--window-title"); psi.ArgumentList.Add(title);
            psi.ArgumentList.Add("--no-audio");
            var p = Process.Start(psi);
            if (p == null) { WriteLog("[SCRCPY] Не удалось запустить процесс."); return; }
            scrcpyProcess = p;
            p.EnableRaisingEvents = true;
            p.Exited += (_, _) =>
            {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke(new Action(() =>
                    {
                        if (ReferenceEquals(scrcpyProcess, p)) scrcpyProcess = null;
                        scrcpyWindow = IntPtr.Zero;
                        CloseDetachedScrcpyWindow();
                        WriteLog("[SCRCPY] Окно закрыто; процесс завершён, exit=" + p.ExitCode);
                        status.Text = "Окно scrcpy закрыто.";
                    }));
            };

            // Wait until scrcpy creates its native window, then embed it as a child of screenHost.
            for (var attempt = 0; attempt < 100 && !p.HasExited; attempt++)
            {
                p.Refresh();
                scrcpyWindow = FindScrcpyWindow(p.Id, title);
                if (scrcpyWindow != IntPtr.Zero) break;
                await Task.Delay(100);
            }
            if (scrcpyWindow == IntPtr.Zero)
            {
                WriteLog("[SCRCPY] Процесс запущен, но окно не найдено за 10 секунд.");
                status.Text = "Не удалось получить окно scrcpy.";
                return;
            }
            scrcpyOriginalStyle = GetWindowLongPtr(scrcpyWindow, GWL_STYLE).ToInt64();
            AttachScrcpy();
            contentAndMirror.Panel2Collapsed = false;
            contentAndMirror.SplitterDistance = Math.Clamp((int)(contentAndMirror.ClientSize.Width * 0.62), contentAndMirror.Panel1MinSize, Math.Max(contentAndMirror.Panel1MinSize, contentAndMirror.ClientSize.Width - contentAndMirror.Panel2MinSize - contentAndMirror.SplitterWidth));
            WriteLog("[SCRCPY] Окно встроено в правую панель RGRV101DC для " + d.Serial + ".");
            status.Text = "Экран очков открыт внутри RGRV101DC.";
        }
        catch (Exception ex)
        {
            scrcpyWindow = IntPtr.Zero;
            scrcpyProcess = null;
            WriteLog("[SCRCPY] Ошибка запуска/встраивания: " + ex);
            status.Text = "Ошибка scrcpy.";
        }
    }

    IntPtr FindScrcpyWindow(int processId, string expectedTitle)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((hWnd, _) =>
        {
            GetWindowThreadProcessId(hWnd, out uint ownerPid);
            if (ownerPid != (uint)processId || !IsWindowVisible(hWnd)) return true;
            var length = GetWindowTextLength(hWnd);
            if (length <= 0) return true;
            var title = new StringBuilder(length + 1);
            GetWindowText(hWnd, title, title.Capacity);
            if (string.Equals(title.ToString(), expectedTitle, StringComparison.Ordinal))
            {
                found = hWnd;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    void AttachScrcpy()
    {
        if (scrcpyWindow == IntPtr.Zero || !IsWindow(scrcpyWindow) || contentAndMirror == null) return;
        movingScrcpyWindow = true;
        try
        {
            ShowWindow(scrcpyWindow, SW_HIDE);
            SetParent(scrcpyWindow, screenHost.Handle);
            var childStyle = (scrcpyOriginalStyle & ~(WS_POPUP | WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX)) | WS_CHILD | WS_VISIBLE;
            SetWindowLongPtr(scrcpyWindow, GWL_STYLE, new IntPtr(childStyle));
            SetWindowPos(scrcpyWindow, IntPtr.Zero, 0, 0, Math.Max(1, screenHost.ClientSize.Width), Math.Max(1, screenHost.ClientSize.Height),
                SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED | SWP_SHOWWINDOW);
            ShowWindow(scrcpyWindow, SW_SHOW);
            screenHost.Resize -= ScreenHostResize;
            screenHost.Resize += ScreenHostResize;
            contentAndMirror.Panel2Collapsed = false;
            contentAndMirror.SplitterDistance = Math.Max(contentAndMirror.Panel1MinSize, (int)(contentAndMirror.ClientSize.Width * 0.62));
            screenHost.Invalidate();
            WriteLog("[SCRCPY] Закреплён справа внутри RGRV101DC; заголовок скрыт.");
            status.Text = "Экран закреплён справа в RGRV101DC.";
        }
        finally { movingScrcpyWindow = false; }
    }

    void DetachScrcpy()
    {
        if (scrcpyWindow == IntPtr.Zero || !IsWindow(scrcpyWindow))
        {
            status.Text = "Сначала откройте экран очков.";
            return;
        }

        movingScrcpyWindow = true;
        try
        {
            var rect = new RECT();
            GetWindowRect(scrcpyWindow, out rect);
            var width = Math.Max(520, rect.Right - rect.Left);
            var height = Math.Max(360, rect.Bottom - rect.Top);
            ShowWindow(scrcpyWindow, SW_HIDE);
            SetParent(scrcpyWindow, IntPtr.Zero);
            // Restore a real top-level, captioned Windows window. scrcpy is started
            // without --window-borderless; only the embedded state removes its frame.
            var detachedStyle = (scrcpyOriginalStyle & ~(WS_CHILD | WS_POPUP)) | WS_OVERLAPPEDWINDOW | WS_VISIBLE;
            SetWindowLongPtr(scrcpyWindow, GWL_STYLE, new IntPtr(detachedStyle));
            SetWindowPos(scrcpyWindow, IntPtr.Zero, Math.Max(40, rect.Left), Math.Max(40, rect.Top), width, height,
                SWP_NOZORDER | SWP_FRAMECHANGED | SWP_SHOWWINDOW);
            ShowWindow(scrcpyWindow, SW_RESTORE);
            SetForegroundWindow(scrcpyWindow);
            if (contentAndMirror != null) contentAndMirror.Panel2Collapsed = true;
            WriteLog("[SCRCPY] Откреплён как самостоятельное окно Windows с заголовком; процесс зеркалирования сохранён.");
            status.Text = "Экран откреплён. RGRV101DC вернулся к прежней компоновке.";
        }
        finally { movingScrcpyWindow = false; }
    }

    void ScreenHostResize(object? sender, EventArgs e) => ResizeScrcpyTo(screenHost);

    void ResizeScrcpyTo(Control host)
    {
        if (scrcpyWindow == IntPtr.Zero || !IsWindow(scrcpyWindow)) return;
        SetWindowPos(scrcpyWindow, IntPtr.Zero, 0, 0, Math.Max(1, host.ClientSize.Width), Math.Max(1, host.ClientSize.Height),
            SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW);
    }

    void CloseDetachedScrcpyWindow()
    {
        if (detachedScrcpyForm == null) return;
        var form = detachedScrcpyForm;
        detachedScrcpyForm = null;
        detachedScrcpyHost = null;
        closingDetachedScrcpyForm = true;
        try { if (!form.IsDisposed) { form.Close(); form.Dispose(); } }
        finally { closingDetachedScrcpyForm = false; }
    }

    void StopScrcpy(bool writeStatus)
    {
        var p = scrcpyProcess;
        scrcpyProcess = null;
        scrcpyWindow = IntPtr.Zero;
        try { if (p != null && !p.HasExited) p.Kill(true); p?.Dispose(); }
        catch (Exception ex) { if (writeStatus) WriteLog("[SCRCPY] Ошибка остановки: " + ex.Message); }
        CloseDetachedScrcpyWindow();
        if (contentAndMirror != null) contentAndMirror.Panel2Collapsed = true;
        if (writeStatus) { WriteLog("[SCRCPY] Остановка запрошена."); status.Text = "Экран закрыт; исходная компоновка восстановлена."; }
    }

    void StopAdbServerOnExit()
    {
        if (!File.Exists(adb)) return;
        try
        {
            var psi = new ProcessStartInfo(adb) { UseShellExecute = false, CreateNoWindow = true };
            psi.ArgumentList.Add("kill-server");
            using var process = Process.Start(psi);
            if (process != null && !process.WaitForExit(5000))
            {
                process.Kill(true);
                WriteLog("[ADB] Остановка сервера ADB принудительно завершена по тайм-ауту.");
            }
            else
            {
                WriteLog("[ADB] Сервер ADB остановлен при закрытии RGRV101DC.");
            }
        }
        catch (Exception ex) { WriteLog("[ADB] Не удалось остановить сервер при выходе: " + ex.Message); }
    }

    delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    const int GWL_STYLE = -16;
    const long WS_CHILD = 0x40000000L;
    const long WS_POPUP = unchecked((long)0x80000000);
    const long WS_CAPTION = 0x00C00000L;
    const long WS_THICKFRAME = 0x00040000L;
    const long WS_SYSMENU = 0x00080000L;
    const long WS_MINIMIZEBOX = 0x00020000L;
    const long WS_MAXIMIZEBOX = 0x00010000L;
    const long WS_VISIBLE = 0x10000000L;
    const long WS_OVERLAPPEDWINDOW = 0x00CF0000L;
    const uint SWP_NOZORDER = 0x0004;
    const uint SWP_NOACTIVATE = 0x0010;
    const uint SWP_FRAMECHANGED = 0x0020;
    const uint SWP_SHOWWINDOW = 0x0040;
    const int SW_HIDE = 0;
    const int SW_SHOW = 5;
    const int SW_RESTORE = 9;

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)]
    static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);
    [DllImport("user32.dll", SetLastError = true)]
    static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hWnd, int command);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")]
    static extern bool IsWindow(IntPtr hWnd);
    void SelectAllLog()
    {
        log.Focus();
        log.SelectAll();
        status.Text = "Журнал выделен полностью.";
    }

    void CopySelectedLog()
    {
        try
        {
            var value = log.SelectedText;
            if (string.IsNullOrEmpty(value)) { status.Text = "Сначала выделите фрагмент журнала."; return; }
            Clipboard.SetText(value);
            status.Text = "Выделенный фрагмент скопирован.";
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message); }
    }

    void CopyLog()
    {
        try { Clipboard.SetText(log.Text); status.Text = "Журнал скопирован."; }
        catch (Exception ex) { MessageBox.Show(this, ex.Message); }
    }

    void ExportText()
    {
        using var d = new SaveFileDialog { Filter = "Текстовый журнал (*.txt)|*.txt", FileName = "rgrv101dc.log.txt" };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        File.WriteAllText(d.FileName, log.Text, new UTF8Encoding(true));
        status.Text = "TXT сохранён.";
    }

    void ExportJson()
    {
        using var d = new SaveFileDialog { Filter = "JSON (*.json)|*.json", FileName = "rgrv101dc-diagnostics.json" };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        var report = new { createdUtc = DateTime.UtcNow, adbPath = adb, savedDevices = saved, connectedDevices = devices, log = log.Text };
        File.WriteAllText(d.FileName, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        status.Text = "JSON экспортирован.";
    }

    void WriteLog(string message)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
        try { File.AppendAllText(Path.Combine(dataDir, "device-manager.log"), line + Environment.NewLine); } catch { }
        if (log.IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(new Action(() => WriteLog(message))); return; }
        log.AppendText(line + Environment.NewLine);
        // Keep the visible UI buffer bounded; the complete journal remains on disk.
        if (log.TextLength > 1_000_000)
        {
            log.Select(0, Math.Min(250_000, log.TextLength));
            log.SelectedText = "";
            log.SelectionStart = log.TextLength;
            log.ScrollToCaret();
        }
    }

    static string Ask(string caption, string initial)
    {
        using var f = new Form { Text = "RGRV101DC", Width = 550, Height = 165, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(18, 18, 18), ForeColor = Color.White, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var l = new Label { Text = caption, Left = 12, Top = 12, Width = 510, Height = 30 };
        var t = new TextBox { Text = initial, Left = 12, Top = 48, Width = 510, BackColor = Color.FromArgb(35, 35, 35), ForeColor = Color.White };
        var ok = new Button { Text = "OK", Left = 360, Top = 85, Width = 75, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Отмена", Left = 447, Top = 85, Width = 75, DialogResult = DialogResult.Cancel };
        f.Controls.AddRange(new Control[] { l, t, ok, cancel }); f.AcceptButton = ok; f.CancelButton = cancel;
        return f.ShowDialog() == DialogResult.OK ? t.Text : "";
    }
}

internal sealed class PairForm : Form
{
    readonly TextBox address = new() { Left = 15, Top = 56, Width = 500, BackColor = Color.FromArgb(35, 35, 35), ForeColor = Color.White };
    readonly TextBox code = new() { Left = 15, Top = 120, Width = 230, BackColor = Color.FromArgb(35, 35, 35), ForeColor = Color.White };
    public string PairAddress => address.Text.Trim();
    public string PairCode => code.Text.Trim();

    public PairForm()
    {
        Text = "Новое сопряжение / восстановление"; Width = 555; Height = 255;
        StartPosition = FormStartPosition.CenterParent; BackColor = Color.FromArgb(18, 18, 18); ForeColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        Controls.Add(new Label { Text = "На устройстве откройте Wireless debugging → Pair device with pairing code.", Left = 15, Top = 10, Width = 500, Height = 24 });
        Controls.Add(new Label { Text = "Адрес сопряжения IP:порт", Left = 15, Top = 36, Width = 500 });
        Controls.Add(address);
        Controls.Add(new Label { Text = "Временный код сопряжения (не сохраняется)", Left = 15, Top = 100, Width = 500 });
        Controls.Add(code);
        var ok = new Button { Text = "Сопрячь", Left = 350, Top = 165, Width = 78, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Отмена", Left = 438, Top = 165, Width = 78, DialogResult = DialogResult.Cancel };
        Controls.Add(ok); Controls.Add(cancel); AcceptButton = ok; CancelButton = cancel;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (DialogResult == DialogResult.OK && (PairAddress.Length == 0 || PairCode.Length == 0))
        {
            MessageBox.Show(this, "Введите адрес и временный код сопряжения.");
            e.Cancel = true;
        }
        base.OnFormClosing(e);
    }
}
 in Android class names.
            r = await Adb("-s", d.Serial, "shell",
                "am start -a android.service.quicksettings.action.QS_TILE_PREFERENCES " +
                "-n 'com.android.settings/com.android.settings.Settings$DevelopmentSettingsDashboardActivity' " +
                "--ecn android.intent.extra.COMPONENT_NAME " +
                "'com.android.settings/com.android.settings.development.qstile.DevelopmentTiles$WirelessDebugging'");
            WriteLog($"Быстрая команда [{d.Serial}] {caption} — direct Wireless debugging screen: exit={r.Code}; {r.Output}");
            if (r.Code != 0)
                WriteLog("Не удалось открыть именно Wireless debugging. Общие параметры разработчика намеренно НЕ открываются как ложный резервный переход.");
        }
        else
        {
            r = await Adb("-s", d.Serial, "shell", "am", "start", "-a", action);
            WriteLog($"Быстрая команда [{d.Serial}] {caption}: exit={r.Code}; {r.Output}");
        }
        status.Text = r.Code == 0
            ? "Команда отправлена; проверьте, что раздел действительно открылся."
            : "Не удалось открыть раздел: " + r.Output;
    }

    void StartLogcat()
    {
        if (logcatProcess is { HasExited: false })
        {
            status.Text = "Logcat уже запущен.";
            return;
        }
        var i = grid.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= devices.Count)
        {
            MessageBox.Show(this, "Сначала выберите подключённое устройство.");
            return;
        }
        var d = devices[i];
        if (d.State != "device")
        {
            MessageBox.Show(this, "Устройство не авторизовано или недоступно: " + d.State);
            return;
        }
        if (!File.Exists(adb))
        {
            MessageBox.Show(this, "Не найден adb.exe: " + adb);
            return;
        }

        try
        {
            var psi = new ProcessStartInfo(adb)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("-s");
            psi.ArgumentList.Add(d.Serial);
            psi.ArgumentList.Add("logcat");
            psi.ArgumentList.Add("-v");
            psi.ArgumentList.Add("time");

            var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            process.OutputDataReceived += (_, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data)) WriteLog("[LOGCAT " + d.Serial + "] " + e.Data);
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data)) WriteLog("[LOGCAT stderr " + d.Serial + "] " + e.Data);
            };
            process.Exited += (_, _) =>
            {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke(new Action(() =>
                    {
                        if (ReferenceEquals(logcatProcess, process)) logcatProcess = null;
                        WriteLog("[LOGCAT] Процесс завершён, exit=" + process.ExitCode);
                        status.Text = "Logcat остановлен.";
                    }));
            };

            if (!process.Start())
            {
                WriteLog("[LOGCAT] Не удалось запустить процесс.");
                return;
            }
            logcatProcess = process;
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            WriteLog("[LOGCAT] Запущен для " + d.Serial + ". Полный поток сохраняется в журнал.");
            status.Text = "Logcat активен: " + d.Serial;
        }
        catch (Exception ex)
        {
            logcatProcess = null;
            WriteLog("[LOGCAT] Ошибка запуска: " + ex.Message);
            status.Text = "Не удалось запустить Logcat.";
        }
    }

    void StopLogcat(bool writeStatus)
    {
        var process = logcatProcess;
        logcatProcess = null;
        if (process == null) return;
        try
        {
            if (!process.HasExited) process.Kill(true);
            process.Dispose();
        }
        catch (Exception ex)
        {
            if (writeStatus) WriteLog("[LOGCAT] Ошибка остановки: " + ex.Message);
        }
        if (writeStatus)
        {
            WriteLog("[LOGCAT] Остановка запрошена.");
            status.Text = "Logcat остановлен.";
        }
    }

    void BrowseApk()
    {
        using var dialog = new OpenFileDialog { Filter = "Android package (*.apk)|*.apk|Все файлы (*.*)|*.*", Title = "Выбрать APK для установки" };
        if (dialog.ShowDialog(this) == DialogResult.OK) apkPathBox.Text = dialog.FileName;
    }

    void ApkDragEnter(object? sender, DragEventArgs e)
    {
        e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true ? DragDropEffects.Copy : DragDropEffects.None;
    }

    void ApkDragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;
        var apk = files.FirstOrDefault(x => string.Equals(Path.GetExtension(x), ".apk", StringComparison.OrdinalIgnoreCase));
        if (apk == null) { status.Text = "Перетащите APK-файл."; return; }
        apkPathBox.Text = apk;
        _ = InstallApk();
    }

    async Task InstallApk()
    {
        var apk = apkPathBox.Text.Trim().Trim('"');
        if (!File.Exists(apk) || !string.Equals(Path.GetExtension(apk), ".apk", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this, "Укажите существующий файл .apk.");
            return;
        }
        var i = grid.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= devices.Count) { MessageBox.Show(this, "Сначала выберите устройство слева."); return; }
        var d = devices[i];
        if (d.State != "device") { MessageBox.Show(this, "Устройство не авторизовано или недоступно: " + d.State); return; }
        status.Text = "Установка APK на " + d.Serial + "...";
        WriteLog("[APK] Начата установка " + apk + " → " + d.Serial);
        var result = await Adb("-s", d.Serial, "install", "-r", apk);
        WriteLog("[APK] exit=" + result.Code + "; " + result.Output);
        if (result.Code == 0 && result.Output.Contains("Success", StringComparison.OrdinalIgnoreCase))
        {
            status.Text = "APK установлен: " + Path.GetFileName(apk);
        }
        else if (result.Output.Contains("INSTALL_FAILED_UPDATE_INCOMPATIBLE", StringComparison.OrdinalIgnoreCase))
        {
            status.Text = "Подпись APK не совпадает с установленной версией.";
            MessageBox.Show(this,
                "Android отклонил обновление: подпись нового APK отличается от подписи установленного приложения.\r\n\r\n" +
                "Безопасный вариант — собрать APK с исходным ключом подписи. Удаление старой версии может стереть её данные и настройки. " +
                "RGRV101DC не будет удалять приложение автоматически.",
                "Конфликт подписи APK", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        else
        {
            status.Text = "Установка APK не подтверждена. См. журнал.";
        }
    }

    async void StartScrcpy()
    {
        if (scrcpyProcess is { HasExited: false }) { status.Text = "scrcpy уже запущен."; AttachScrcpy(); return; }
        var i = grid.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= devices.Count) { MessageBox.Show(this, "Сначала выберите устройство слева."); return; }
        var d = devices[i];
        if (d.State != "device") { MessageBox.Show(this, "Устройство не авторизовано или недоступно: " + d.State); return; }
        var exe = Path.Combine(AppContext.BaseDirectory, "scrcpy", "scrcpy.exe");
        if (!File.Exists(exe))
        {
            MessageBox.Show(this, "Не найден scrcpy.exe. Проверьте комплектность папки scrcpy рядом с программой.");
            WriteLog("[SCRCPY] Не найден файл: " + exe);
            return;
        }
        try
        {
            preScrcpyBounds = Bounds;
            var title = "scrcpy — " + (string.IsNullOrWhiteSpace(d.Model) ? d.Serial : d.Model);
            var psi = new ProcessStartInfo(exe)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = Path.GetDirectoryName(exe)!
            };
            psi.ArgumentList.Add("--serial"); psi.ArgumentList.Add(d.Serial);
            psi.ArgumentList.Add("--window-title"); psi.ArgumentList.Add(title);
            psi.ArgumentList.Add("--no-audio");
            var p = Process.Start(psi);
            if (p == null) { WriteLog("[SCRCPY] Не удалось запустить процесс."); return; }
            scrcpyProcess = p;
            p.EnableRaisingEvents = true;
            p.Exited += (_, _) =>
            {
                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke(new Action(() =>
                    {
                        if (ReferenceEquals(scrcpyProcess, p)) scrcpyProcess = null;
                        scrcpyWindow = IntPtr.Zero;
                        CloseDetachedScrcpyWindow();
                        WriteLog("[SCRCPY] Окно закрыто; процесс завершён, exit=" + p.ExitCode);
                        status.Text = "Окно scrcpy закрыто.";
                    }));
            };

            // Wait until scrcpy creates its native window, then embed it as a child of screenHost.
            for (var attempt = 0; attempt < 100 && !p.HasExited; attempt++)
            {
                p.Refresh();
                scrcpyWindow = FindScrcpyWindow(p.Id, title);
                if (scrcpyWindow != IntPtr.Zero) break;
                await Task.Delay(100);
            }
            if (scrcpyWindow == IntPtr.Zero)
            {
                WriteLog("[SCRCPY] Процесс запущен, но окно не найдено за 10 секунд.");
                status.Text = "Не удалось получить окно scrcpy.";
                return;
            }
            scrcpyOriginalStyle = GetWindowLongPtr(scrcpyWindow, GWL_STYLE).ToInt64();
            AttachScrcpy();
            contentAndMirror.Panel2Collapsed = false;
            contentAndMirror.SplitterDistance = Math.Clamp((int)(contentAndMirror.ClientSize.Width * 0.62), contentAndMirror.Panel1MinSize, Math.Max(contentAndMirror.Panel1MinSize, contentAndMirror.ClientSize.Width - contentAndMirror.Panel2MinSize - contentAndMirror.SplitterWidth));
            WriteLog("[SCRCPY] Окно встроено в правую панель RGRV101DC для " + d.Serial + ".");
            status.Text = "Экран очков открыт внутри RGRV101DC.";
        }
        catch (Exception ex)
        {
            scrcpyWindow = IntPtr.Zero;
            scrcpyProcess = null;
            WriteLog("[SCRCPY] Ошибка запуска/встраивания: " + ex);
            status.Text = "Ошибка scrcpy.";
        }
    }

    IntPtr FindScrcpyWindow(int processId, string expectedTitle)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((hWnd, _) =>
        {
            GetWindowThreadProcessId(hWnd, out uint ownerPid);
            if (ownerPid != (uint)processId || !IsWindowVisible(hWnd)) return true;
            var length = GetWindowTextLength(hWnd);
            if (length <= 0) return true;
            var title = new StringBuilder(length + 1);
            GetWindowText(hWnd, title, title.Capacity);
            if (string.Equals(title.ToString(), expectedTitle, StringComparison.Ordinal))
            {
                found = hWnd;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    void AttachScrcpy()
    {
        if (scrcpyWindow == IntPtr.Zero || !IsWindow(scrcpyWindow) || contentAndMirror == null) return;
        movingScrcpyWindow = true;
        try
        {
            ShowWindow(scrcpyWindow, SW_HIDE);
            SetParent(scrcpyWindow, screenHost.Handle);
            var childStyle = (scrcpyOriginalStyle & ~(WS_POPUP | WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX)) | WS_CHILD | WS_VISIBLE;
            SetWindowLongPtr(scrcpyWindow, GWL_STYLE, new IntPtr(childStyle));
            SetWindowPos(scrcpyWindow, IntPtr.Zero, 0, 0, Math.Max(1, screenHost.ClientSize.Width), Math.Max(1, screenHost.ClientSize.Height),
                SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED | SWP_SHOWWINDOW);
            ShowWindow(scrcpyWindow, SW_SHOW);
            screenHost.Resize -= ScreenHostResize;
            screenHost.Resize += ScreenHostResize;
            contentAndMirror.Panel2Collapsed = false;
            contentAndMirror.SplitterDistance = Math.Max(contentAndMirror.Panel1MinSize, (int)(contentAndMirror.ClientSize.Width * 0.62));
            screenHost.Invalidate();
            WriteLog("[SCRCPY] Закреплён справа внутри RGRV101DC; заголовок скрыт.");
            status.Text = "Экран закреплён справа в RGRV101DC.";
        }
        finally { movingScrcpyWindow = false; }
    }

    void DetachScrcpy()
    {
        if (scrcpyWindow == IntPtr.Zero || !IsWindow(scrcpyWindow))
        {
            status.Text = "Сначала откройте экран очков.";
            return;
        }

        movingScrcpyWindow = true;
        try
        {
            var rect = new RECT();
            GetWindowRect(scrcpyWindow, out rect);
            var width = Math.Max(520, rect.Right - rect.Left);
            var height = Math.Max(360, rect.Bottom - rect.Top);
            ShowWindow(scrcpyWindow, SW_HIDE);
            SetParent(scrcpyWindow, IntPtr.Zero);
            // Restore a real top-level, captioned Windows window. scrcpy is started
            // without --window-borderless; only the embedded state removes its frame.
            var detachedStyle = (scrcpyOriginalStyle & ~(WS_CHILD | WS_POPUP)) | WS_OVERLAPPEDWINDOW | WS_VISIBLE;
            SetWindowLongPtr(scrcpyWindow, GWL_STYLE, new IntPtr(detachedStyle));
            SetWindowPos(scrcpyWindow, IntPtr.Zero, Math.Max(40, rect.Left), Math.Max(40, rect.Top), width, height,
                SWP_NOZORDER | SWP_FRAMECHANGED | SWP_SHOWWINDOW);
            ShowWindow(scrcpyWindow, SW_RESTORE);
            SetForegroundWindow(scrcpyWindow);
            if (contentAndMirror != null) contentAndMirror.Panel2Collapsed = true;
            WriteLog("[SCRCPY] Откреплён как самостоятельное окно Windows с заголовком; процесс зеркалирования сохранён.");
            status.Text = "Экран откреплён. RGRV101DC вернулся к прежней компоновке.";
        }
        finally { movingScrcpyWindow = false; }
    }

    void ScreenHostResize(object? sender, EventArgs e) => ResizeScrcpyTo(screenHost);

    void ResizeScrcpyTo(Control host)
    {
        if (scrcpyWindow == IntPtr.Zero || !IsWindow(scrcpyWindow)) return;
        SetWindowPos(scrcpyWindow, IntPtr.Zero, 0, 0, Math.Max(1, host.ClientSize.Width), Math.Max(1, host.ClientSize.Height),
            SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW);
    }

    void CloseDetachedScrcpyWindow()
    {
        if (detachedScrcpyForm == null) return;
        var form = detachedScrcpyForm;
        detachedScrcpyForm = null;
        detachedScrcpyHost = null;
        closingDetachedScrcpyForm = true;
        try { if (!form.IsDisposed) { form.Close(); form.Dispose(); } }
        finally { closingDetachedScrcpyForm = false; }
    }

    void StopScrcpy(bool writeStatus)
    {
        var p = scrcpyProcess;
        scrcpyProcess = null;
        scrcpyWindow = IntPtr.Zero;
        try { if (p != null && !p.HasExited) p.Kill(true); p?.Dispose(); }
        catch (Exception ex) { if (writeStatus) WriteLog("[SCRCPY] Ошибка остановки: " + ex.Message); }
        CloseDetachedScrcpyWindow();
        if (contentAndMirror != null) contentAndMirror.Panel2Collapsed = true;
        if (writeStatus) { WriteLog("[SCRCPY] Остановка запрошена."); status.Text = "Экран закрыт; исходная компоновка восстановлена."; }
    }

    void StopAdbServerOnExit()
    {
        if (!File.Exists(adb)) return;
        try
        {
            var psi = new ProcessStartInfo(adb) { UseShellExecute = false, CreateNoWindow = true };
            psi.ArgumentList.Add("kill-server");
            using var process = Process.Start(psi);
            if (process != null && !process.WaitForExit(5000))
            {
                process.Kill(true);
                WriteLog("[ADB] Остановка сервера ADB принудительно завершена по тайм-ауту.");
            }
            else
            {
                WriteLog("[ADB] Сервер ADB остановлен при закрытии RGRV101DC.");
            }
        }
        catch (Exception ex) { WriteLog("[ADB] Не удалось остановить сервер при выходе: " + ex.Message); }
    }

    delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
    const int GWL_STYLE = -16;
    const long WS_CHILD = 0x40000000L;
    const long WS_POPUP = unchecked((long)0x80000000);
    const long WS_CAPTION = 0x00C00000L;
    const long WS_THICKFRAME = 0x00040000L;
    const long WS_SYSMENU = 0x00080000L;
    const long WS_MINIMIZEBOX = 0x00020000L;
    const long WS_MAXIMIZEBOX = 0x00010000L;
    const long WS_VISIBLE = 0x10000000L;
    const long WS_OVERLAPPEDWINDOW = 0x00CF0000L;
    const uint SWP_NOZORDER = 0x0004;
    const uint SWP_NOACTIVATE = 0x0010;
    const uint SWP_FRAMECHANGED = 0x0020;
    const uint SWP_SHOWWINDOW = 0x0040;
    const int SW_HIDE = 0;
    const int SW_SHOW = 5;
    const int SW_RESTORE = 9;

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
    [DllImport("user32.dll", SetLastError = true)]
    static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);
    [DllImport("user32.dll", SetLastError = true)]
    static extern int GetWindowTextLength(IntPtr hWnd);
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr hWnd, int command);
    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll", SetLastError = true)]
    static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")]
    static extern bool IsWindow(IntPtr hWnd);
    void SelectAllLog()
    {
        log.Focus();
        log.SelectAll();
        status.Text = "Журнал выделен полностью.";
    }

    void CopySelectedLog()
    {
        try
        {
            var value = log.SelectedText;
            if (string.IsNullOrEmpty(value)) { status.Text = "Сначала выделите фрагмент журнала."; return; }
            Clipboard.SetText(value);
            status.Text = "Выделенный фрагмент скопирован.";
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message); }
    }

    void CopyLog()
    {
        try { Clipboard.SetText(log.Text); status.Text = "Журнал скопирован."; }
        catch (Exception ex) { MessageBox.Show(this, ex.Message); }
    }

    void ExportText()
    {
        using var d = new SaveFileDialog { Filter = "Текстовый журнал (*.txt)|*.txt", FileName = "rgrv101dc.log.txt" };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        File.WriteAllText(d.FileName, log.Text, new UTF8Encoding(true));
        status.Text = "TXT сохранён.";
    }

    void ExportJson()
    {
        using var d = new SaveFileDialog { Filter = "JSON (*.json)|*.json", FileName = "rgrv101dc-diagnostics.json" };
        if (d.ShowDialog(this) != DialogResult.OK) return;
        var report = new { createdUtc = DateTime.UtcNow, adbPath = adb, savedDevices = saved, connectedDevices = devices, log = log.Text };
        File.WriteAllText(d.FileName, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        status.Text = "JSON экспортирован.";
    }

    void WriteLog(string message)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
        try { File.AppendAllText(Path.Combine(dataDir, "device-manager.log"), line + Environment.NewLine); } catch { }
        if (log.IsDisposed) return;
        if (InvokeRequired) { BeginInvoke(new Action(() => WriteLog(message))); return; }
        log.AppendText(line + Environment.NewLine);
        // Keep the visible UI buffer bounded; the complete journal remains on disk.
        if (log.TextLength > 1_000_000)
        {
            log.Select(0, Math.Min(250_000, log.TextLength));
            log.SelectedText = "";
            log.SelectionStart = log.TextLength;
            log.ScrollToCaret();
        }
    }

    static string Ask(string caption, string initial)
    {
        using var f = new Form { Text = "RGRV101DC", Width = 550, Height = 165, StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(18, 18, 18), ForeColor = Color.White, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false };
        var l = new Label { Text = caption, Left = 12, Top = 12, Width = 510, Height = 30 };
        var t = new TextBox { Text = initial, Left = 12, Top = 48, Width = 510, BackColor = Color.FromArgb(35, 35, 35), ForeColor = Color.White };
        var ok = new Button { Text = "OK", Left = 360, Top = 85, Width = 75, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Отмена", Left = 447, Top = 85, Width = 75, DialogResult = DialogResult.Cancel };
        f.Controls.AddRange(new Control[] { l, t, ok, cancel }); f.AcceptButton = ok; f.CancelButton = cancel;
        return f.ShowDialog() == DialogResult.OK ? t.Text : "";
    }
}

internal sealed class PairForm : Form
{
    readonly TextBox address = new() { Left = 15, Top = 56, Width = 500, BackColor = Color.FromArgb(35, 35, 35), ForeColor = Color.White };
    readonly TextBox code = new() { Left = 15, Top = 120, Width = 230, BackColor = Color.FromArgb(35, 35, 35), ForeColor = Color.White };
    public string PairAddress => address.Text.Trim();
    public string PairCode => code.Text.Trim();

    public PairForm()
    {
        Text = "Новое сопряжение / восстановление"; Width = 555; Height = 255;
        StartPosition = FormStartPosition.CenterParent; BackColor = Color.FromArgb(18, 18, 18); ForeColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        Controls.Add(new Label { Text = "На устройстве откройте Wireless debugging → Pair device with pairing code.", Left = 15, Top = 10, Width = 500, Height = 24 });
        Controls.Add(new Label { Text = "Адрес сопряжения IP:порт", Left = 15, Top = 36, Width = 500 });
        Controls.Add(address);
        Controls.Add(new Label { Text = "Временный код сопряжения (не сохраняется)", Left = 15, Top = 100, Width = 500 });
        Controls.Add(code);
        var ok = new Button { Text = "Сопрячь", Left = 350, Top = 165, Width = 78, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Отмена", Left = 438, Top = 165, Width = 78, DialogResult = DialogResult.Cancel };
        Controls.Add(ok); Controls.Add(cancel); AcceptButton = ok; CancelButton = cancel;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (DialogResult == DialogResult.OK && (PairAddress.Length == 0 || PairCode.Length == 0))
        {
            MessageBox.Show(this, "Введите адрес и временный код сопряжения.");
            e.Cancel = true;
        }
        base.OnFormClosing(e);
    }
}
