using System.Diagnostics;
using System.Text.Json;

namespace REVision.DeviceManager;

internal sealed partial class MainForm
{
    readonly DataGridView packagesGrid = new();
    readonly List<string> packageNames = new();
    readonly TextBox packageSearch = new();
    readonly TextBox localFilePath = new();
    readonly TextBox remoteFilePath = new();

    void BuildAppsTab()
    {
        var page = new TabPage("Приложения") { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White };
        workspaceTabs.TabPages.Add(page);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.Controls.Add(layout);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        layout.Controls.Add(bar, 0, 0);
        packageSearch.Width = 220;
        packageSearch.PlaceholderText = "Фильтр по имени пакета";
        packageSearch.TextChanged += (_, _) => RenderPackages();
        bar.Controls.Add(packageSearch);
        Button(bar, "Обновить список", async () => await RefreshPackages());
        Button(bar, "Запустить", async () => await LaunchSelectedPackage());
        Button(bar, "Удалить", async () => await UninstallSelectedPackage());
        packagesGrid.Dock = DockStyle.Fill;
        packagesGrid.BackgroundColor = Color.FromArgb(18, 18, 18);
        packagesGrid.BorderStyle = BorderStyle.None;
        packagesGrid.GridColor = Color.FromArgb(60, 60, 60);
        packagesGrid.EnableHeadersVisualStyles = false;
        packagesGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(38, 38, 38);
        packagesGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        packagesGrid.DefaultCellStyle.BackColor = Color.FromArgb(18, 18, 18);
        packagesGrid.DefaultCellStyle.ForeColor = Color.White;
        packagesGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(45, 75, 105);
        packagesGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        packagesGrid.RowHeadersVisible = false;
        packagesGrid.AllowUserToAddRows = false;
        packagesGrid.ReadOnly = true;
        packagesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        packagesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        packagesGrid.Columns.Add("Package", "Пакет приложения");
        layout.Controls.Add(packagesGrid, 0, 1);
    }

    void BuildFilesTab()
    {
        var page = new TabPage("Файлы") { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White };
        workspaceTabs.TabPages.Add(page);
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, RowCount = 3, Padding = new Padding(10), Height = 150 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        page.Controls.Add(layout);
        localFilePath.Dock = DockStyle.Fill;
        localFilePath.PlaceholderText = "Локальный путь к файлу на Windows";
        layout.Controls.Add(localFilePath, 0, 0);
        remoteFilePath.Dock = DockStyle.Fill;
        remoteFilePath.Text = "/sdcard/Download/";
        layout.Controls.Add(remoteFilePath, 0, 1);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        layout.Controls.Add(bar, 0, 2);
        Button(bar, "Выбрать файл", BrowseTransferFile);
        Button(bar, "Отправить на очки →", async () => await PushFile());
        Button(bar, "← Забрать с очков", async () => await PullFile());
        Button(bar, "Показать Download", async () => await ListRemoteDownloads());
        var hint = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.Silver,
            Padding = new Padding(12),
            Text = "Передача файлов выполняется через ADB push/pull. Укажите локальный файл и удалённый путь.\r\nДля получения файла укажите полный путь на очках и путь сохранения на ПК.",
            TextAlign = ContentAlignment.TopLeft
        };
        page.Controls.Add(hint);
    }

    void BuildDiagnosticsTab()
    {
        var page = new TabPage("Диагностика") { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White };
        workspaceTabs.TabPages.Add(page);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false, Padding = new Padding(8) };
        page.Controls.Add(bar);
        Button(bar, "Полный пакет диагностики", async () => await CollectDiagnosticPackage());
        Button(bar, "Снимок состояния", async () => await CollectQuickSnapshot());
        var hint = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.Silver,
            Padding = new Padding(12),
            Text = "Полный пакет включает bugreport, logcat, getprop, список пакетов и системные dumpsys (Wi-Fi, Accessibility, power, deviceidle, activity, window, battery, display).\r\nФайлы сохраняются локально на ПК; отправка куда-либо автоматически не выполняется.",
            TextAlign = ContentAlignment.TopLeft
        };
        page.Controls.Add(hint);
        hint.BringToFront();
    }

    Device? SelectedReadyDevice(string action)
    {
        var i = grid.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= devices.Count)
        {
            MessageBox.Show(this, "Сначала выберите подключённые очки слева.");
            return null;
        }
        var d = devices[i];
        if (d.State != "device")
        {
            MessageBox.Show(this, $"Устройство недоступно или не авторизовано: {d.State}");
            return null;
        }
        return d;
    }

    async Task RefreshPackages()
    {
        var d = SelectedReadyDevice("обновления списка приложений");
        if (d == null) return;
        status.Text = "Получение списка приложений...";
        var r = await Adb("-s", d.Serial, "shell", "pm", "list", "packages", "-3");
        WriteLog($"[APPS] {d.Serial}; exit={r.Code}; {r.Output}");
        if (r.Code != 0)
        {
            status.Text = "Не удалось получить список приложений.";
            return;
        }
        packageNames.Clear();
        packageNames.AddRange(r.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim().StartsWith("package:", StringComparison.Ordinal) ? x.Trim()[8..] : x.Trim())
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
        RenderPackages();
        status.Text = $"Пользовательских приложений: {packageNames.Count}";
    }

    void RenderPackages()
    {
        if (packagesGrid.IsDisposed) return;
        var filter = packageSearch.Text.Trim();
        packagesGrid.Rows.Clear();
        foreach (var name in packageNames.Where(x => filter.Length == 0 || x.Contains(filter, StringComparison.OrdinalIgnoreCase)))
            packagesGrid.Rows.Add(name);
    }

    string? SelectedPackage() => packagesGrid.CurrentRow?.Cells[0].Value?.ToString();

    async Task LaunchSelectedPackage()
    {
        var d = SelectedReadyDevice("запуска приложения");
        var package = SelectedPackage();
        if (d == null || string.IsNullOrWhiteSpace(package)) { if (package == null) MessageBox.Show(this, "Выберите приложение в списке."); return; }
        var r = await Adb("-s", d.Serial, "shell", "monkey", "-p", package, "-c", "android.intent.category.LAUNCHER", "1");
        WriteLog($"[APPS] Запуск {package}: exit={r.Code}; {r.Output}");
        status.Text = r.Code == 0 ? "Команда запуска отправлена; проверьте экран очков." : "Не удалось запустить приложение.";
    }

    async Task UninstallSelectedPackage()
    {
        var d = SelectedReadyDevice("удаления приложения");
        var package = SelectedPackage();
        if (d == null || string.IsNullOrWhiteSpace(package)) { if (package == null) MessageBox.Show(this, "Выберите приложение в списке."); return; }
        if (MessageBox.Show(this, $"Удалить приложение {package} с устройства {d.Model} ({d.Serial})?\r\nДанные приложения могут быть удалены.", "Подтверждение удаления", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        var r = await Adb("-s", d.Serial, "uninstall", package);
        WriteLog($"[APPS] Удаление {package}: exit={r.Code}; {r.Output}");
        status.Text = r.Code == 0 && r.Output.Contains("Success", StringComparison.OrdinalIgnoreCase) ? "Приложение удалено." : "Удаление не подтверждено; см. журнал.";
        if (r.Code == 0) await RefreshPackages();
    }

    void BrowseTransferFile()
    {
        using var dialog = new OpenFileDialog { Title = "Выбрать файл для передачи", Filter = "Все файлы (*.*)|*.*" };
        if (dialog.ShowDialog(this) == DialogResult.OK) localFilePath.Text = dialog.FileName;
    }

    async Task PushFile()
    {
        var d = SelectedReadyDevice("передачи файла на очки");
        var local = localFilePath.Text.Trim().Trim('"');
        var remote = remoteFilePath.Text.Trim();
        if (d == null) return;
        if (!File.Exists(local)) { MessageBox.Show(this, "Выберите существующий локальный файл."); return; }
        if (remote.Length == 0) { MessageBox.Show(this, "Укажите путь назначения на очках."); return; }
        status.Text = "Передача файла на устройство...";
        var r = await Adb("-s", d.Serial, "push", local, remote);
        WriteLog($"[FILES] push {local} → {remote}; exit={r.Code}; {r.Output}");
        status.Text = r.Code == 0 ? "Файл отправлен на устройство." : "Передача не выполнена; см. журнал.";
    }

    async Task PullFile()
    {
        var d = SelectedReadyDevice("получения файла с очков");
        var remote = remoteFilePath.Text.Trim();
        if (d == null) return;
        if (remote.Length == 0) { MessageBox.Show(this, "Укажите полный путь к файлу на очках."); return; }
        using var dialog = new SaveFileDialog { Title = "Сохранить файл с очков на ПК", FileName = Path.GetFileName(remote.TrimEnd('/')) };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        status.Text = "Получение файла с устройства...";
        var r = await Adb("-s", d.Serial, "pull", remote, dialog.FileName);
        WriteLog($"[FILES] pull {remote} → {dialog.FileName}; exit={r.Code}; {r.Output}");
        status.Text = r.Code == 0 ? "Файл получен на ПК." : "Получение не выполнено; см. журнал.";
    }

    async Task ListRemoteDownloads()
    {
        var d = SelectedReadyDevice("просмотра папки Download");
        if (d == null) return;
        var r = await Adb("-s", d.Serial, "shell", "ls", "-la", "/sdcard/Download");
        WriteLog($"[FILES] Содержимое /sdcard/Download на {d.Serial}:\r\n{r.Output}");
        status.Text = r.Code == 0 ? "Список Download записан в журнал." : "Не удалось прочитать Download.";
    }

    async Task<(int Code, string Output)> AdbLong(int timeoutSeconds, params string[] args)
    {
        if (!File.Exists(adb)) return (-1, "Не найден adb.exe: " + adb);
        var psi = new ProcessStartInfo(adb) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = new Process { StartInfo = psi };
        var output = new System.Text.StringBuilder();
        p.OutputDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
        try
        {
            p.Start(); p.BeginOutputReadLine(); p.BeginErrorReadLine();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
            await p.WaitForExitAsync(cts.Token);
            return (p.ExitCode, output.ToString().Trim());
        }
        catch (OperationCanceledException) { try { p.Kill(true); } catch { } return (-2, $"ADB timeout: {timeoutSeconds} секунд."); }
        catch (Exception ex) { return (-3, ex.Message); }
    }

    async Task CollectQuickSnapshot()
    {
        var d = SelectedReadyDevice("снимка состояния");
        if (d == null) return;
        using var dialog = new FolderBrowserDialog { Description = "Выберите папку для диагностического снимка" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var dir = Path.Combine(dialog.SelectedPath, $"RE-Vision-{SafeName(d.Model)}-snapshot-{DateTime.Now:yyyyMMdd-HHmmss}");
        Directory.CreateDirectory(dir);
        var commands = new[] { "getprop", "pm list packages -3", "dumpsys wifi", "dumpsys accessibility", "dumpsys power", "dumpsys deviceidle", "dumpsys battery", "dumpsys activity processes" };
        var manifest = new List<object>();
        foreach (var command in commands)
        {
            var args = command.Split(' ');
            var r = await Adb(new[] { "-s", d.Serial, "shell" }.Concat(args).ToArray());
            File.WriteAllText(Path.Combine(dir, SafeName(command.Replace(' ', '_')) + ".txt"), r.Output);
            manifest.Add(new { command, exitCode = r.Code, outputFile = SafeName(command.Replace(' ', '_')) + ".txt" });
            WriteLog($"[DIAG] {command}: exit={r.Code}");
        }
        File.WriteAllText(Path.Combine(dir, "manifest.json"), JsonSerializer.Serialize(new { createdUtc = DateTime.UtcNow, device = d, commands = manifest }, new JsonSerializerOptions { WriteIndented = true }));
        status.Text = "Снимок сохранён: " + dir;
        WriteLog("[DIAG] Снимок состояния сохранён: " + dir);
    }

    async Task CollectDiagnosticPackage()
    {
        var d = SelectedReadyDevice("полного диагностического пакета");
        if (d == null) return;
        using var dialog = new FolderBrowserDialog { Description = "Выберите папку для сохранения диагностического пакета" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var dir = Path.Combine(dialog.SelectedPath, $"RE-Vision-{SafeName(d.Model)}-{stamp}");
        Directory.CreateDirectory(dir);
        var entries = new List<object>();
        status.Text = "Сбор bugreport — это может занять несколько минут...";
        WriteLog($"[DIAG] Начат полный сбор для {d.Serial}; каталог {dir}");
        var bugreport = Path.Combine(dir, "bugreport.zip");
        var bug = await AdbLong(240, "-s", d.Serial, "bugreport", bugreport);
        entries.Add(new { command = "adb bugreport", exitCode = bug.Code, output = bug.Output, file = File.Exists(bugreport) ? "bugreport.zip" : null });
        WriteLog($"[DIAG] bugreport exit={bug.Code}; {bug.Output}");
        var commands = new[] { "logcat -d -v threadtime", "getprop", "pm list packages -f", "dumpsys wifi", "dumpsys accessibility", "dumpsys power", "dumpsys deviceidle", "dumpsys activity processes", "dumpsys window", "dumpsys battery", "dumpsys display", "dumpsys jobscheduler", "dumpsys input" };
        foreach (var command in commands)
        {
            status.Text = "Диагностика: " + command;
            var r = await AdbLong(90, new[] { "-s", d.Serial, "shell" }.Concat(command.Split(' ')).ToArray());
            var name = SafeName(command.Replace(' ', '_')) + ".txt";
            File.WriteAllText(Path.Combine(dir, name), r.Output);
            entries.Add(new { command, exitCode = r.Code, file = name });
            WriteLog($"[DIAG] {command}: exit={r.Code}");
        }
        var manifest = new { createdUtc = DateTime.UtcNow, device = d, bugreportExitCode = bug.Code, entries };
        File.WriteAllText(Path.Combine(dir, "manifest.json"), JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
        var zip = dir + ".zip";
        try { System.IO.Compression.ZipFile.CreateFromDirectory(dir, zip); }
        catch (Exception ex) { WriteLog("[DIAG] Ошибка упаковки ZIP: " + ex.Message); }
        status.Text = "Диагностика сохранена: " + dir;
        WriteLog("[DIAG] Пакет завершён. Папка: " + dir + "; ZIP: " + (File.Exists(zip) ? zip : "не создан"));
        MessageBox.Show(this, $"Сбор завершён.\r\nПапка: {dir}\r\nАрхив: {(File.Exists(zip) ? zip : "не создан")}", "RE:Vision — диагностика", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    static string SafeName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(value.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "device" : cleaned.Replace(' ', '_');
    }
}
