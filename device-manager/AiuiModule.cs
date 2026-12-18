using System.Text.Json;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace RGRV101DC;

internal sealed partial class MainForm
{
    readonly DataGridView aiuiAgentsGrid = new();
    readonly TextBox aixOutput = new();
    readonly Label aiuiStatus = new();

    void BuildAiuiTab()
    {
        var page = new TabPage("AIUI-агенты") { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White };
        workspaceTabs.TabPages.Add(page);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 1, RowCount = 4 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.Controls.Add(root);

        root.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.Gainsboro,
            Text = "Установленные AIUI/AIX-агенты, полученные через официальную AIX CLI (aix device). Обычные Android APK сюда не записываются.",
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true };
        root.Controls.Add(actions, 0, 1);
        AddAiuiButton(actions, "Проверить / установить AIX CLI", async () => await CheckAndInstallAixCli());
        AddAiuiButton(actions, "Обновить список агентов", async () => await RunAixDevice());
        AddAiuiButton(actions, "Проверить Widget layout", async () => await InspectWidgetLayout());
        AddAiuiButton(actions, "Установить AIX", async () => await InstallAixPackage());
        AddAiuiButton(actions, "Запустить AIUI page", async () => await LaunchAixTarget("launch-page"));
        AddAiuiButton(actions, "Запустить AIUI widget", async () => await LaunchAixTarget("launch-widget"));
        AddAiuiButton(actions, "Включить Developer Mode", async () => await EnableAixDeveloperMode());
        AddAiuiButton(actions, "Открыть настройки разработчика", async () => await OpenDeveloperSettings());

        aiuiAgentsGrid.Dock = DockStyle.Fill;
        aiuiAgentsGrid.BackgroundColor = Color.FromArgb(18, 18, 18);
        aiuiAgentsGrid.BorderStyle = BorderStyle.None;
        aiuiAgentsGrid.GridColor = Color.FromArgb(60, 60, 60);
        aiuiAgentsGrid.EnableHeadersVisualStyles = false;
        aiuiAgentsGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(38, 38, 38);
        aiuiAgentsGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        aiuiAgentsGrid.DefaultCellStyle.BackColor = Color.FromArgb(18, 18, 18);
        aiuiAgentsGrid.DefaultCellStyle.ForeColor = Color.White;
        aiuiAgentsGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(45, 75, 105);
        aiuiAgentsGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        aiuiAgentsGrid.RowHeadersVisible = false;
        aiuiAgentsGrid.AllowUserToAddRows = false;
        aiuiAgentsGrid.ReadOnly = true;
        aiuiAgentsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        aiuiAgentsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        aiuiAgentsGrid.Columns.Add("name", "AIUI-агент");
        aiuiAgentsGrid.Columns.Add("id", "Agent ID");
        aiuiAgentsGrid.Columns.Add("version", "Версия");
        aiuiAgentsGrid.Columns.Add("state", "Состояние");
        aiuiStatus.Dock = DockStyle.Fill;
        aiuiStatus.ForeColor = Color.Silver;
        aiuiStatus.Text = "AIX CLI ещё не запускалась. Выберите подключённые очки слева.";
        aiuiStatus.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(aiuiStatus, 0, 2);

        aixOutput.Dock = DockStyle.Fill;
        aixOutput.Multiline = true;
        aixOutput.ReadOnly = true;
        aixOutput.ScrollBars = ScrollBars.Both;
        aixOutput.WordWrap = false;
        aixOutput.BackColor = Color.FromArgb(5, 5, 5);
        aixOutput.ForeColor = Color.Gainsboro;
        aixOutput.Font = new Font("Consolas", 9);
        aixOutput.BorderStyle = BorderStyle.None;
        var agentsAndOutput = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 7,
            Panel1MinSize = 120,
            Panel2MinSize = 100,
            BackColor = Color.FromArgb(55, 55, 55)
        };
        agentsAndOutput.Panel1.Controls.Add(aiuiAgentsGrid);
        agentsAndOutput.Panel2.Controls.Add(aixOutput);
        root.Controls.Add(agentsAndOutput, 0, 3);
        SetInitialSplitterDistance(agentsAndOutput, 300);
    }

    Button AddAiuiButton(FlowLayoutPanel parent, string caption, Action action)
    {
        var button = new Button
        {
            Text = caption, AutoSize = true, Height = 32,
            FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(38, 38, 38),
            ForeColor = Color.White, Margin = new Padding(0, 0, 6, 5)
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(75, 75, 75);
        button.Click += (_, _) => action();
        parent.Controls.Add(button);
        return button;
    }

    Device? SelectedAiuiDevice()
    {
        var i = grid.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= devices.Count) return null;
        return devices[i];
    }

    async Task RunAixDevice()
    {
        var device = SelectedAiuiDevice();
        if (device == null || device.State != "device")
        {
            aiuiStatus.Text = "Нет выбранного авторизованного ADB-устройства. Список не обновлён.";
            return;
        }

        aiuiStatus.Text = "Запрашиваю установленные AIUI/AIX-агенты через aix device...";
        aixOutput.Clear();
        aiuiAgentsGrid.Rows.Clear();

        var result = await RunAixCommand(new[] { "device" }, device.Serial);
        aixOutput.Text = result.Output;
        if (result.Code != 0)
        {
            aiuiStatus.Text = "AIX CLI не подтвердила инвентаризацию. Список неизвестен — это не означает, что агентов нет.";
            WriteLog("[AIUI/AIX] aix device failed: exit=" + result.Code + "; " + result.Output);
            return;
        }

        var agents = ParseAixAgents(result.Output);
        foreach (var agent in agents)
            aiuiAgentsGrid.Rows.Add(agent.Name, agent.Id, agent.Version, agent.State);

        if (agents.Count > 0)
            aiuiStatus.Text = $"AIX CLI обнаружила записей об агентах: {agents.Count}. Исходный ответ сохранён ниже.";
        else
        {
            aiuiAgentsGrid.Rows.Add("Данные получены, формат списка не распознан", "—", "—", "См. вывод AIX CLI ниже");
            aiuiStatus.Text = "Команда aix device завершилась успешно, но строки агентов не удалось надёжно разобрать. Список не объявляется пустым.";
        }
        WriteLog($"[AIUI/AIX] aix device exit=0; parsed agent rows={agents.Count}; device={device.Serial}.");
    }


    async Task CheckAndInstallAixCli()
    {
        aiuiStatus.Text = "Проверяю Node.js, npm и AIX CLI...";
        aixOutput.Clear();

        var node = await RunShellCommand("node --version", 15000);
        var npm = await RunShellCommand("npm --version", 15000);
        aixOutput.AppendText("node --version\r\n" + node.Output + "\r\nnpm --version\r\n" + npm.Output + "\r\n");

        var nodeVersionText = node.Output.Trim().TrimStart('v');
        var nodeVersionOk = Version.TryParse(nodeVersionText, out var nodeVersion) && nodeVersion.Major >= 20;
        if (node.Code != 0 || npm.Code != 0 || !nodeVersionOk)
        {
            aiuiStatus.Text = "Не найден Node.js 20+ или npm. Сначала установите Node.js LTS, затем повторите проверку.";
            MessageBox.Show(this,
                "Для официальной AIX CLI нужен Node.js 20 или новее вместе с npm.\r\n\r\nУстановите Node.js LTS с https://nodejs.org/, закройте и заново откройте RGRV101DC, затем нажмите эту кнопку ещё раз.",
                "Не найден Node.js / npm", MessageBoxButtons.OK, MessageBoxIcon.Information);
            WriteLog("[AIUI/AIX] Node.js/npm not found. " + node.Output + " " + npm.Output);
            return;
        }

        var check = await RunShellCommand("aix --help", 20000);
        if (check.Code == 0)
        {
            aiuiStatus.Text = "AIX CLI доступна. Можно обновлять список AIUI-агентов.";
            aixOutput.AppendText("\r\naix --help\r\n" + check.Output);
            WriteLog("[AIUI/AIX] CLI detected. " + node.Output.Trim() + "; npm " + npm.Output.Trim());
            return;
        }

        aixOutput.AppendText("\r\naix --help (not found)\r\n" + check.Output);
        var answer = MessageBox.Show(this,
            "Node.js и npm найдены, но команда aix отсутствует.\r\n\r\nУстановить официальную Rokid AIX CLI командой:\r\nnpm install -g @yodaos-pkg/aix-cli\r\n\r\nДля установки нужен доступ к npm registry.",
            "Установить AIX CLI", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes)
        {
            aiuiStatus.Text = "AIX CLI не установлена. Инвентаризация AIUI-агентов пока недоступна.";
            return;
        }

        aiuiStatus.Text = "Устанавливаю официальную AIX CLI через npm...";
        var install = await RunShellCommand("npm install -g @yodaos-pkg/aix-cli", 240000);
        aixOutput.AppendText("\r\nnpm install -g @yodaos-pkg/aix-cli\r\n" + install.Output);
        if (install.Code != 0)
        {
            aiuiStatus.Text = "Установка AIX CLI не завершилась. Проверьте вывод, права Windows и доступ к npm.";
            WriteLog("[AIUI/AIX] npm global install failed: exit=" + install.Code + "; " + install.Output);
            return;
        }

        // npm's global command shim is usually placed in its configured prefix.
        // Add that directory to this process so this already-running desktop app can use aix.cmd.
        var prefix = await RunShellCommand("npm config get prefix", 15000);
        var globalBin = prefix.Output.Trim().Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).LastOrDefault();
        if (!string.IsNullOrWhiteSpace(globalBin) && Directory.Exists(globalBin))
        {
            var oldPath = Environment.GetEnvironmentVariable("PATH") ?? "";
            if (!oldPath.Split(';').Any(p => string.Equals(p.Trim(), globalBin, StringComparison.OrdinalIgnoreCase)))
                Environment.SetEnvironmentVariable("PATH", oldPath + ";" + globalBin, EnvironmentVariableTarget.Process);
        }

        var verify = await RunShellCommand("aix --help", 30000);
        aixOutput.AppendText("\r\nVerification: aix --help\r\n" + verify.Output);
        if (verify.Code == 0)
        {
            aiuiStatus.Text = "AIX CLI установлена и отвечает. Теперь можно обновлять список агентов.";
            WriteLog("[AIUI/AIX] CLI installed and verified. " + install.Output);
        }
        else
        {
            aiuiStatus.Text = "npm завершился успешно, но команда aix пока не находится. Перезапустите RGRV101DC и повторите проверку.";
            WriteLog("[AIUI/AIX] npm install returned success but aix verification failed: " + verify.Output);
        }
    }

    async Task<(int Code, string Output)> RunShellCommand(string command, int timeoutMs)
    {
        var psi = new ProcessStartInfo("cmd.exe")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("/d");
        psi.ArgumentList.Add("/s");
        psi.ArgumentList.Add("/c");
        psi.ArgumentList.Add(command);

        using var process = new Process { StartInfo = psi };
        var output = new StringBuilder();
        process.OutputDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
        try
        {
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            using var cts = new CancellationTokenSource(timeoutMs);
            await process.WaitForExitAsync(cts.Token);
            return (process.ExitCode, output.ToString().Trim());
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(true); } catch { }
            return (-2, "Команда превысила тайм-аут.");
        }
        catch (Exception ex)
        {
            return (-3, ex.Message);
        }
    }

    sealed record AixAgentRow(string Name, string Id, string Version, string State);

    static List<AixAgentRow> ParseAixAgents(string output)
    {
        // CLI output format may evolve. Parse only explicit agent fields; never infer agents
        // from ordinary Android package names. Keep the complete CLI response visible.
        var rows = new List<AixAgentRow>();
        var blocks = Regex.Split(output, @"(?im)(?=^\s*(?:agent(?:\s+id)?|agentId|agent_id|应用名称|名称)\s*[:=])");
        foreach (var block in blocks)
        {
            string Field(params string[] names)
            {
                foreach (var name in names)
                {
                    var m = Regex.Match(block, @"(?im)^\s*" + Regex.Escape(name) + @"\s*[:=]\s*(.+?)\s*$");
                    if (m.Success) return m.Groups[1].Value.Trim().Trim('"', ',', ';');
                }
                return "";
            }

            var id = Field("agentId", "agent_id", "Agent ID", "id", "ID");
            var name = Field("name", "agentName", "agent_name", "Agent", "应用名称", "名称");
            var version = Field("version", "agentVersion", "agent_version", "版本");
            var state = Field("state", "status", "运行状态", "状态");
            if (id.Length == 0 && name.Length == 0) continue;
            rows.Add(new AixAgentRow(
                name.Length == 0 ? "Имя не сообщено CLI" : name,
                id.Length == 0 ? "ID не сообщён CLI" : id,
                version.Length == 0 ? "не сообщена" : version,
                state.Length == 0 ? "установлен (по данным CLI)" : state));
        }

        // Some CLI releases print a compact table instead of key/value blocks.
        if (rows.Count == 0)
        {
            foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var m = Regex.Match(line, @"^\s*(?<name>[^|]+?)\s*\|\s*(?<id>[A-Za-z0-9._:-]+)\s*\|\s*(?<version>[^|]*)\s*\|\s*(?<state>[^|]*)\s*$");
                if (m.Success && !m.Groups["name"].Value.Contains("agent", StringComparison.OrdinalIgnoreCase))
                    rows.Add(new AixAgentRow(m.Groups["name"].Value.Trim(), m.Groups["id"].Value.Trim(),
                        m.Groups["version"].Value.Trim(), m.Groups["state"].Value.Trim()));
            }
        }
        return rows;
    }

    async Task<(int Code, string Output)> RunAixCommand(string[] args, string serial)
    {
        // Do not route AIX arguments through cmd.exe. The old cmd.exe + ArgumentList
        // combination double-escaped quotes around Windows paths, so aix received a
        // malformed path such as ...preview\\"C:. Launch the installed CLI entry point
        // through node.exe and pass every value as a distinct native process argument.
        var rootResult = await RunShellCommand("npm root -g", 15000);
        if (rootResult.Code != 0)
            return (-3, "Не удалось определить глобальный каталог npm. Проверьте Node.js/npm.\r\n" + rootResult.Output);

        var globalRoot = rootResult.Output
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .LastOrDefault()?.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(globalRoot))
            return (-3, "Команда npm root -g не вернула путь к глобальным пакетам.\r\n" + rootResult.Output);

        var packageDirectory = Path.Combine(globalRoot, "@yodaos-pkg", "aix-cli");
        var packageJsonPath = Path.Combine(packageDirectory, "package.json");
        if (!File.Exists(packageJsonPath))
            return (-3, "Не найден пакет официальной AIX CLI: " + packageJsonPath +
                "\r\nНажмите «Проверить / установить AIX CLI» и повторите команду.");

        string? entryRelativePath = null;
        try
        {
            using var packageJson = JsonDocument.Parse(await File.ReadAllTextAsync(packageJsonPath));
            if (!packageJson.RootElement.TryGetProperty("bin", out var bin))
                return (-3, "В package.json AIX CLI отсутствует поле bin.");

            if (bin.ValueKind == JsonValueKind.String)
            {
                entryRelativePath = bin.GetString();
            }
            else if (bin.ValueKind == JsonValueKind.Object)
            {
                if (bin.TryGetProperty("aix", out var aixBin) && aixBin.ValueKind == JsonValueKind.String)
                    entryRelativePath = aixBin.GetString();
                else
                    entryRelativePath = bin.EnumerateObject()
                        .Select(x => x.Value.ValueKind == JsonValueKind.String ? x.Value.GetString() : null)
                        .FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
            }
        }
        catch (Exception ex)
        {
            return (-3, "Не удалось прочитать package.json AIX CLI.\r\n" + ex.Message);
        }

        if (string.IsNullOrWhiteSpace(entryRelativePath))
            return (-3, "Не удалось определить точку входа команды aix из package.json.");

        var packageRoot = Path.GetFullPath(packageDirectory);
        var cliEntry = Path.GetFullPath(Path.Combine(packageRoot, entryRelativePath));
        if (!cliEntry.StartsWith(packageRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(cliEntry))
            return (-3, "Файл запуска AIX CLI не найден или находится вне каталога пакета: " + cliEntry);

        var psi = new ProcessStartInfo("node.exe")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            WorkingDirectory = packageRoot
        };
        psi.ArgumentList.Add(cliEntry);
        foreach (var argument in args) psi.ArgumentList.Add(argument);
        psi.ArgumentList.Add("--serial");
        psi.ArgumentList.Add(serial);
        psi.Environment["ANDROID_SERIAL"] = serial;

        // RGRV101DC launches its own ADB by absolute path, but the AIX CLI starts
        // a child process using the bare command name "adb". Make the exact same
        // platform-tools directory available to the Node/AIX process tree.
        var adbDirectory = Path.GetDirectoryName(adb);
        if (!string.IsNullOrWhiteSpace(adbDirectory) && Directory.Exists(adbDirectory))
        {
            var inheritedPath = psi.Environment.TryGetValue("PATH", out var processPath)
                ? processPath
                : Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            var alreadyPresent = inheritedPath.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
                .Any(p => string.Equals(p.Trim().Trim('"'), adbDirectory, StringComparison.OrdinalIgnoreCase));
            if (!alreadyPresent)
                psi.Environment["PATH"] = adbDirectory + Path.PathSeparator + inheritedPath;
        }

        using var process = new Process { StartInfo = psi };
        var output = new StringBuilder();
        process.OutputDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
        try
        {
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(90));
            await process.WaitForExitAsync(cts.Token);
            return (process.ExitCode, output.ToString().Trim());
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(true); } catch { }
            return (-2, "AIX CLI timeout: 90 секунд. Проверьте подключение, Developer Mode, Node.js 20+ и @yodaos-pkg/aix-cli.");
        }
        catch (Exception ex)
        {
            return (-3, "Не удалось запустить AIX CLI через node.exe. Нужны Node.js 20+ и @yodaos-pkg/aix-cli.\r\n" + ex.Message);
        }
    }

    async Task InstallAixPackage()
    {
        var device = SelectedAiuiDevice();
        if (device == null || device.State != "device")
        {
            MessageBox.Show(this, "Сначала выберите авторизованные очки слева.");
            return;
        }

        using var dialog = new OpenFileDialog
        {
            Filter = "AIUI AIX package (*.aix)|*.aix|Все файлы (*.*)|*.*",
            Title = "Выбрать локальный AIX-пакет"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (MessageBox.Show(this,
            "Будет выполнена локальная установка выбранного AIX через официальную AIX CLI/ADB. Это НЕ публикация в облако и НЕ обновление Hi Rokid cloud resources.\r\n\r\nПродолжить?",
            "Локальная установка AIX", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        aiuiStatus.Text = "Локальная установка AIX...";
        var result = await RunAixCommand(new[] { "install", dialog.FileName }, device.Serial);
        aixOutput.Text = result.Output;
        aiuiStatus.Text = result.Code == 0
            ? "AIX CLI завершилась с exit 0. Обновляю инвентаризацию."
            : "Установка AIX не подтверждена. Смотрите вывод CLI.";
        WriteLog("[AIUI/AIX] aix install exit=" + result.Code + "; " + result.Output);
        if (result.Code == 0) await RunAixDevice();
    }

    async Task LaunchAixTarget(string command)
    {
        var device = SelectedAiuiDevice();
        if (device == null || device.State != "device")
        {
            MessageBox.Show(this, "Сначала выберите авторизованные очки слева.");
            return;
        }
        var target = Ask("Введите путь к каталогу проекта или .aix-пакету:", "");
        if (string.IsNullOrWhiteSpace(target)) return;
        var args = new List<string> { command, target };
        if (command == "launch-widget")
        {
            var widgetPath = Ask("Введите точный путь Widget, например widgets/order/index:", "");
            if (string.IsNullOrWhiteSpace(widgetPath)) return;
            args.Add(widgetPath);
        }
        else
        {
            var pagePath = Ask("Путь страницы (оставьте пустым для entry page):", "");
            if (!string.IsNullOrWhiteSpace(pagePath)) args.Add(pagePath);
        }
        var result = await RunAixCommand(args.ToArray(), device.Serial);
        aixOutput.Text = result.Output;
        aiuiStatus.Text = result.Code == 0 ? "Команда AIX CLI завершена; проверьте запуск на очках." : "Запуск не подтверждён; смотрите вывод AIX CLI.";
        WriteLog($"[AIUI/AIX] {command} {target} exit={result.Code}; {result.Output}");
    }

    async Task EnableAixDeveloperMode()
    {
        var device = SelectedAiuiDevice();
        if (device == null || device.State != "device")
        {
            MessageBox.Show(this, "Сначала выберите авторизованные очки слева.");
            return;
        }
        if (MessageBox.Show(this,
            "Включить AIUI Developer Mode? Изменение режима перезагружает Widgets; динамические Widgets потребуется запустить повторно.",
            "AIUI Developer Mode", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        var result = await RunAixCommand(new[] { "device", "set-dev" }, device.Serial);
        aixOutput.Text = result.Output;
        aiuiStatus.Text = result.Code == 0 ? "Команда завершилась успешно. Повторите инвентаризацию для проверки режима." : "Developer Mode не подтверждён; смотрите вывод CLI.";
        WriteLog("[AIUI/AIX] aix device set-dev exit=" + result.Code + "; " + result.Output);
    }

    async Task InspectWidgetLayout()
    {
        var device = SelectedAiuiDevice();
        if (device == null || device.State != "device")
        {
            MessageBox.Show(this, "Сначала выберите авторизованные очки слева.");
            return;
        }
        var result = await RunAixCommand(new[] { "widget-layout", "show" }, device.Serial);
        aixOutput.Text = result.Output;
        aiuiStatus.Text = result.Code == 0 ? "Получен ответ AIX CLI о раскладке Widgets." : "Не удалось прочитать Widget layout; смотрите вывод.";
        WriteLog("[AIUI/AIX] aix widget-layout show exit=" + result.Code + "; " + result.Output);
    }

    async Task OpenDeveloperSettings()
    {
        var device = SelectedAiuiDevice();
        if (device == null || device.State != "device")
        {
            MessageBox.Show(this, "Сначала выберите авторизованные очки слева.");
            return;
        }
        var result = await Adb("-s", device.Serial, "shell", "am", "start", "-a", "android.settings.APPLICATION_DEVELOPMENT_SETTINGS");
        aixOutput.Text = result.Output;
        aiuiStatus.Text = result.Code == 0 ? "Открытие настроек Android Developer Options запрошено." : "Не удалось открыть настройки разработчика. См. вывод.";
        WriteLog("[AIUI] Developer settings intent exit=" + result.Code + "; " + result.Output);
    }
}
