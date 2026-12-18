using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RGRV101DC;

internal sealed partial class MainForm
{
    readonly DataGridView packagesGrid = new();
    readonly List<string> packageNames = new();
    readonly TextBox packageSearch = new();
    readonly TextBox localFilePath = new();
    readonly TextBox remoteFilePath = new();
    readonly TextBox remoteDirectory = new();
    readonly DataGridView remoteFilesGrid = new();

    void BuildAppsTab()
    {
        var page = new TabPage("Приложения") { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White };
        workspaceTabs.TabPages.Add(page);
        var layout = new SplitContainer
        {
            Size = new Size(900, 600),
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 7,
            Panel1MinSize = 125,
            Panel2MinSize = 180,
            SplitterDistance = 150,
            BackColor = Color.FromArgb(55, 55, 55),
            FixedPanel = FixedPanel.Panel1
        };
        page.Controls.Add(layout);

        var controls = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(4) };
        controls.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        controls.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Panel1.Controls.Add(controls);

        var apkBar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        controls.Controls.Add(apkBar, 0, 0);
        apkPathBox.Width = 420; apkPathBox.Height = 28; apkPathBox.AllowDrop = true;
        apkPathBox.BackColor = Color.FromArgb(35, 35, 35); apkPathBox.ForeColor = Color.White;
        apkPathBox.BorderStyle = BorderStyle.FixedSingle;
        apkPathBox.PlaceholderText = "Путь к APK — или перетащите файл сюда";
        apkBar.Controls.Add(apkPathBox);
        Button(apkBar, "Обзор APK", BrowseApk);
        Button(apkBar, "Установить APK", async () => await InstallApk());
        apkPathBox.DragEnter += ApkDragEnter; apkPathBox.DragDrop += ApkDragDrop;

        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        controls.Controls.Add(bar, 0, 1);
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
        layout.Panel2.Controls.Add(packagesGrid);
    }

    void BuildFilesTab()
    {
        var page = new TabPage("Файлы") { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White };
        workspaceTabs.TabPages.Add(page);
        var layout = new SplitContainer
        {
            Size = new Size(900, 600),
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 7,
            Panel1MinSize = 112,
            Panel2MinSize = 180,
            SplitterDistance = 150,
            BackColor = Color.FromArgb(55, 55, 55)
        };
        page.Controls.Add(layout);
        var controls = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(4) };
        controls.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        controls.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        controls.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        layout.Panel1.Controls.Add(controls);
        localFilePath.Dock = DockStyle.Fill;
        localFilePath.PlaceholderText = "Локальный путь к файлу на Windows — для отправки";
        controls.Controls.Add(localFilePath, 0, 0);
        remoteDirectory.Dock = DockStyle.Fill;
        remoteDirectory.Text = "/sdcard/Download";
        remoteDirectory.PlaceholderText = "Папка на очках";
        controls.Controls.Add(remoteDirectory, 0, 1);
        var bar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        controls.Controls.Add(bar, 0, 2);
        Button(bar, "Выбрать файл", BrowseTransferFile);
        Button(bar, "Обновить папку", async () => await RefreshRemoteDirectory());
        Button(bar, "На уровень выше", async () => await NavigateRemoteUp());
        Button(bar, "Отправить файл →", async () => await PushFile());
        Button(bar, "← Забрать выбранный", async () => await PullFile());
        remoteFilesGrid.Dock = DockStyle.Fill;
        remoteFilesGrid.BackgroundColor = Color.FromArgb(18, 18, 18);
        remoteFilesGrid.BorderStyle = BorderStyle.None;
        remoteFilesGrid.GridColor = Color.FromArgb(60, 60, 60);
        remoteFilesGrid.EnableHeadersVisualStyles = false;
        remoteFilesGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(38, 38, 38);
        remoteFilesGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        remoteFilesGrid.DefaultCellStyle.BackColor = Color.FromArgb(18, 18, 18);
        remoteFilesGrid.DefaultCellStyle.ForeColor = Color.White;
        remoteFilesGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(45, 75, 105);
        remoteFilesGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        remoteFilesGrid.RowHeadersVisible = false;
        remoteFilesGrid.AllowUserToAddRows = false;
        remoteFilesGrid.ReadOnly = true;
        remoteFilesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        remoteFilesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        remoteFilesGrid.Columns.Add("Name", "Имя");
        remoteFilesGrid.Columns.Add("Size", "Размер");
        remoteFilesGrid.Columns.Add("Kind", "Тип");
        remoteFilesGrid.Columns.Add("FullPath", "FullPath");
        remoteFilesGrid.Columns.Add("IsDirectory", "IsDirectory");
        remoteFilesGrid.Columns["FullPath"]!.Visible = false;
        remoteFilesGrid.Columns["IsDirectory"]!.Visible = false;
        remoteFilesGrid.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex < 0) return;
            var row = remoteFilesGrid.Rows[e.RowIndex];
            if (bool.TryParse(row.Cells["IsDirectory"].Value?.ToString(), out var isDir) && isDir)
            {
                remoteDirectory.Text = row.Cells["FullPath"].Value?.ToString() ?? remoteDirectory.Text;
                remoteFilePath.Clear();
                await RefreshRemoteDirectory();
            }
            else
            {
                remoteFilePath.Text = row.Cells["FullPath"].Value?.ToString() ?? "";
                status.Text = "Выбран файл: " + remoteFilePath.Text;
            }
        };
        remoteFilesGrid.SelectionChanged += (_, _) =>
        {
            var row = remoteFilesGrid.CurrentRow;
            if (row == null) return;
            if (bool.TryParse(row.Cells["IsDirectory"].Value?.ToString(), out var isDir) && !isDir)
                remoteFilePath.Text = row.Cells["FullPath"].Value?.ToString() ?? "";
        };
        layout.Panel2.Controls.Add(remoteFilesGrid);
    }

    void BuildControlsTab()
    {
        var page = new TabPage("Управление") { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White };
        workspaceTabs.TabPages.Add(page);
        var layout = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 1, RowCount = 3, Padding = new Padding(10), Height = 150 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        page.Controls.Add(layout);
        layout.Controls.Add(new Label { Text = "Быстрые действия Android (выполняются только на выбранных очках)", Dock = DockStyle.Fill, ForeColor = Color.Silver, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        layout.Controls.Add(nav, 0, 1);
        Button(nav, "Home", async () => await SendKeyEvent(3, "Home"));
        Button(nav, "Назад", async () => await SendKeyEvent(4, "Back"));
        Button(nav, "Недавние", async () => await SendKeyEvent(187, "Recents"));
        Button(nav, "Громче", async () => await SendKeyEvent(24, "Volume up"));
        Button(nav, "Тише", async () => await SendKeyEvent(25, "Volume down"));
        Button(nav, "Питание…", async () => await SendPowerKey());
        var system = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, AutoScroll = true };
        layout.Controls.Add(system, 0, 2);
        Button(system, "Прочитать состояние", async () => await ReadDeviceState());
        Button(system, "Яркость…", async () => await SetDeviceBrightness());
        Button(system, "Открыть Wi-Fi", async () => await OpenDeviceSettings("android.settings.WIFI_SETTINGS"));
        Button(system, "Спец. возможности", async () => await OpenDeviceSettings("android.settings.ACCESSIBILITY_SETTINGS"));
        var hint = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.Silver,
            Padding = new Padding(12),
            Text = "Команды навигации отправляются через ADB и не гарантируют, что прошивка обработала их. После изменения яркости приложение читает значение обратно.\r\nWi-Fi и Accessibility здесь открываются для ручной проверки: автоматическое переключение не используется без подтверждённого совместимого агента.",
            TextAlign = ContentAlignment.TopLeft
        };
        page.Controls.Add(hint);
    }

    async Task SendKeyEvent(int keyCode, string label)
    {
        var d = SelectedReadyDevice(label);
        if (d == null) return;
        var r = await Adb("-s", d.Serial, "shell", "input", "keyevent", keyCode.ToString(System.Globalization.CultureInfo.InvariantCulture));
        WriteLog($"[CONTROL] {label} → {d.Serial}; exit={r.Code}; {r.Output}");
        status.Text = r.Code == 0 ? $"Команда {label} отправлена; проверьте реакцию очков." : $"Команда {label} не выполнена.";
    }

    async Task SendPowerKey()
    {
        var d = SelectedReadyDevice("клавиши питания");
        if (d == null) return;
        if (MessageBox.Show(this, $"Отправить событие кнопки питания на {d.Model} ({d.Serial})? Экран может погаснуть.", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        await SendKeyEvent(26, "Power");
    }

    async Task ReadDeviceState()
    {
        var d = SelectedReadyDevice("чтения состояния");
        if (d == null) return;
        var commands = new[] { "getprop ro.product.model", "getprop ro.build.version.release", "settings get system screen_brightness", "settings get system screen_brightness_mode", "settings get global wifi_on", "settings get secure accessibility_enabled" };
        var values = new List<string>();
        foreach (var command in commands)
        {
            var r = await Adb(new[] { "-s", d.Serial, "shell" }.Concat(command.Split(' ')).ToArray());
            values.Add($"{command} = {r.Output} (exit {r.Code})");
        }
        var report = string.Join(Environment.NewLine, values);
        WriteLog("[CONTROL] Состояние устройства:\r\n" + report);
        status.Text = "Состояние прочитано; полный результат в журнале.";
        MessageBox.Show(this, report, "Состояние выбранных очков", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    async Task SetDeviceBrightness()
    {
        var d = SelectedReadyDevice("изменения яркости");
        if (d == null) return;
        var current = await Adb("-s", d.Serial, "shell", "settings", "get", "system", "screen_brightness");
        var value = Ask("Яркость экрана (0–255). Текущее значение: " + current.Output, "128");
        if (!int.TryParse(value, out var brightness) || brightness < 0 || brightness > 255)
        {
            MessageBox.Show(this, "Введите целое число от 0 до 255.");
            return;
        }
        if (MessageBox.Show(this, $"Установить яркость {brightness}/255 на {d.Model}?", "Подтверждение яркости", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var write = await Adb("-s", d.Serial, "shell", "settings", "put", "system", "screen_brightness", brightness.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var verify = await Adb("-s", d.Serial, "shell", "settings", "get", "system", "screen_brightness");
        WriteLog($"[CONTROL] Яркость: writeExit={write.Code}; verify={verify.Output}; write={write.Output}");
        status.Text = verify.Code == 0 && verify.Output.Trim() == brightness.ToString() ? "Значение яркости записано и прочитано обратно." : "Изменение яркости не подтверждено; см. журнал.";
    }

    async Task OpenDeviceSettings(string action)
    {
        var d = SelectedReadyDevice("открытия системных настроек");
        if (d == null) return;
        var r = await Adb("-s", d.Serial, "shell", "am", "start", "-a", action);
        WriteLog($"[CONTROL] Открытие {action}: exit={r.Code}; {r.Output}");
        status.Text = r.Code == 0 ? "Запрос открытия настроек отправлен." : "Не удалось открыть настройки.";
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
        var folder = remoteDirectory.Text.Trim();
        if (d == null) return;
        if (!File.Exists(local)) { MessageBox.Show(this, "Выберите существующий локальный файл."); return; }
        if (folder.Length == 0) { MessageBox.Show(this, "Укажите папку назначения на очках."); return; }
        var remote = folder.TrimEnd('/') + "/" + Path.GetFileName(local);
        status.Text = "Передача файла на устройство...";
        var r = await Adb("-s", d.Serial, "push", local, remote);
        WriteLog($"[FILES] push {local} → {remote}; exit={r.Code}; {r.Output}");
        if (r.Code == 0) await RefreshRemoteDirectory();
        status.Text = r.Code == 0 ? "Файл отправлен на устройство." : "Передача не выполнена; см. журнал.";
    }

    async Task PullFile()
    {
        var d = SelectedReadyDevice("получения файла с очков");
        var remote = remoteFilePath.Text.Trim();
        if (d == null) return;
        if (remote.Length == 0) { MessageBox.Show(this, "Выберите файл в списке папки на очках."); return; }
        using var dialog = new SaveFileDialog { Title = "Сохранить файл с очков на ПК", FileName = Path.GetFileName(remote.TrimEnd('/')) };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        status.Text = "Получение файла с устройства...";
        var r = await Adb("-s", d.Serial, "pull", remote, dialog.FileName);
        WriteLog($"[FILES] pull {remote} → {dialog.FileName}; exit={r.Code}; {r.Output}");
        status.Text = r.Code == 0 ? "Файл получен на ПК." : "Получение не выполнено; см. журнал.";
    }

    async Task ListRemoteDownloads()
    {
        remoteDirectory.Text = "/sdcard/Download";
        await RefreshRemoteDirectory();
    }

    async Task RefreshRemoteDirectory()
    {
        var d = SelectedReadyDevice("просмотра папки на очках");
        if (d == null) return;
        var path = remoteDirectory.Text.Trim();
        if (path.Length == 0) path = "/";
        status.Text = "Чтение папки " + path + "...";
        var r = await Adb("-s", d.Serial, "shell", "ls", "-la", path);
        WriteLog($"[FILES] ls {path}; exit={r.Code}; {r.Output}");
        if (r.Code != 0)
        {
            status.Text = "Не удалось прочитать папку. Проверьте путь и доступ.";
            return;
        }
        remoteFilesGrid.Rows.Clear();
        foreach (var line in r.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var m = Regex.Match(line.Trim(), @"^(?<mode>[bcdlps-][rwxStTs-]{9})\s+\d+\s+\S+\s+\S+\s+(?<size>\d+)\s+\S+\s+\S+\s+(?<name>.+)$");
            if (!m.Success) continue;
            var name = m.Groups["name"].Value.Trim();
            if (name is "." or "..") continue;
            var isDir = m.Groups["mode"].Value.StartsWith("d", StringComparison.Ordinal);
            var full = path.TrimEnd('/') + "/" + name;
            remoteFilesGrid.Rows.Add(name, isDir ? "—" : m.Groups["size"].Value, isDir ? "Папка" : "Файл", full, isDir);
        }
        status.Text = $"Папка {path}: элементов {remoteFilesGrid.Rows.Count}. Двойной щелчок по папке — открыть.";
    }

    async Task NavigateRemoteUp()
    {
        var path = remoteDirectory.Text.Trim().TrimEnd('/');
        if (path.Length == 0 || path == "/") return;
        var index = path.LastIndexOf('/');
        remoteDirectory.Text = index <= 0 ? "/" : path[..index];
        remoteFilePath.Clear();
        await RefreshRemoteDirectory();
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
        var dir = Path.Combine(dialog.SelectedPath, $"RGRV101DC-{SafeName(d.Model)}-snapshot-{DateTime.Now:yyyyMMdd-HHmmss}");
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
        var dir = Path.Combine(dialog.SelectedPath, $"RGRV101DC-{SafeName(d.Model)}-{stamp}");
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
        MessageBox.Show(this, $"Сбор завершён.\r\nПапка: {dir}\r\nАрхив: {(File.Exists(zip) ? zip : "не создан")}", "RGRV101DC — диагностика", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    static string SafeName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(value.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
        return string.IsNullOrWhiteSpace(cleaned) ? "device" : cleaned.Replace(' ', '_');
    }
}
