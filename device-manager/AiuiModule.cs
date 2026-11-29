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
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 1, RowCount = 5 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        page.Controls.Add(root);

        root.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.Gainsboro,
            Text = "Локальные AIX-агенты через aix device и отдельная read-only диагностика облачных AIUI-ресурсов Hi Rokid. Нулевой список AIX не означает отсутствие облачного агента.",
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true };
        root.Controls.Add(actions, 0, 1);
        AddAiuiButton(actions, "Проверить / установить AIX CLI", async () => await CheckAndInstallAixCli());
        AddAiuiButton(actions, "Обновить список AIX-агентов", async () => await RunAixDevice());
        AddAiuiButton(actions, "Диагностика облачного AIUI", async () => await CollectCloudAiuiDiagnostics());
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
        root.Controls.Add(aiuiAgentsGrid, 0, 2);

        aiuiStatus.Dock = DockStyle.Fill;
        aiuiStatus.ForeColor = Color.Silver;
        aiuiStatus.Text = "AIX CLI ещё не запускалась. Выберите подключённые очки слева.";
        aiuiStatus.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(aiuiStatus, 0, 3);

        aixOutput.Dock = DockStyle.Fill;
        aixOutput.Multiline = true;
        aixOutput.ReadOnly = true;
        aixOutput.ScrollBars = ScrollBars.Both;
        aixOutput.WordWrap = false;
        aixOutput.BackColor = Color.FromArgb(5, 5, 5);
        aixOutput.ForeColor = Color.Gainsboro;
        aixOutput.Font = new Font("Consolas", 9);
        aixOutput.BorderStyle = BorderStyle.None;
        root.Controls.Add(aixOutput, 0, 4);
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
        // The official CLI accepts -s/--serial for non-interactive multi-device use.
        var commandArgs = args.Concat(new[] { "--serial", serial });
        var command = "aix " + string.Join(" ", commandArgs.Select(QuoteCmdArgument));
        var psi = new ProcessStartInfo("cmd.exe")
        {
            UseShellExecute = false, RedirectStandardOutput = true,
            RedirectStandardError = true, CreateNoWindow = true
        };
        psi.ArgumentList.Add("/d");
        psi.ArgumentList.Add("/s");
        psi.ArgumentList.Add("/c");
        psi.ArgumentList.Add(command);
        psi.Environment["ANDROID_SERIAL"] = serial;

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
            return (-3, "Не удалось запустить AIX CLI. Нужны Node.js 20+ и @yodaos-pkg/aix-cli в PATH.\r\n" + ex.Message);
        }
    }

    static string QuoteCmdArgument(string value) => "\"" + value.Replace("\"", "") + "\"";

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


    async Task CollectCloudAiuiDiagnostics()
    {
        var device = SelectedAiuiDevice();
        if (device == null || device.State != "device")
        {
            aiuiStatus.Text = "Нет выбранного авторизованного ADB-устройства.";
            return;
        }

        using var dialog = new FolderBrowserDialog
        {
            Description = "Выберите папку для отчёта AIUI / Hi Rokid Cloud"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var dir = Path.Combine(dialog.SelectedPath, $"RGRV101DC-AIUI-Cloud-{SafeName(device.Model)}-{stamp}");
        Directory.CreateDirectory(dir);
        var entries = new List<object>();
        var output = new StringBuilder();
        aiuiStatus.Text = "Собираю read-only сведения AIUI и облачной загрузки...";
        aixOutput.Clear();

        async Task Capture(string label, params string[] args)
        {
            aiuiStatus.Text = "AIUI Cloud: " + label;
            var result = await AdbLong(90, new[] { "-s", device.Serial, "shell" }.Concat(args).ToArray());
            var file = SafeAiuiFileName(label) + ".txt";
            File.WriteAllText(Path.Combine(dir, file), result.Output, new UTF8Encoding(true));
            entries.Add(new { source = "adb", label, command = "adb shell " + string.Join(" ", args), exitCode = result.Code, file });
            output.AppendLine("===== " + label + " (exit " + result.Code + ") =====");
            output.AppendLine(result.Output);
            output.AppendLine();
            WriteLog("[AIUI/CLOUD] " + label + " exit=" + result.Code);
        }

        // Device/build identity and package metadata. These commands are read-only.
        await Capture("build_fingerprint", "getprop", "ro.build.fingerprint");
        await Capture("android_release", "getprop", "ro.build.version.release");
        await Capture("android_sdk", "getprop", "ro.build.version.sdk");
        await Capture("assistserver_apk_path", "pm", "path", "com.rokid.os.sprite.assistserver");

        // Preserve the installed system APK for later static inspection of its provider contract.
        // adb pull only copies the readable APK; it does not alter the glasses.
        var apkPaths = await AdbLong(30, "-s", device.Serial, "shell", "pm", "path", "com.rokid.os.sprite.assistserver");
        var apkIndex = 0;
        foreach (var match in Regex.Matches(apkPaths.Output, @"(?m)^package:(.+)$").Cast<Match>())
        {
            var remoteApk = match.Groups[1].Value.Trim();
            if (remoteApk.Length == 0) continue;
            apkIndex++;
            var localApk = Path.Combine(dir, $"assistserver-{apkIndex}.apk");
            var pull = await AdbLong(180, "-s", device.Serial, "pull", remoteApk, localApk);
            string? sha256 = null;
            long? apkSize = null;
            if (pull.Code == 0 && File.Exists(localApk))
            {
                apkSize = new FileInfo(localApk).Length;
                using var stream = File.OpenRead(localApk);
                sha256 = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
            }
            entries.Add(new { source = "adb-pull", label = "AssistServer APK", remotePath = remoteApk, exitCode = pull.Code, file = File.Exists(localApk) ? Path.GetFileName(localApk) : null, sizeBytes = apkSize, sha256, output = pull.Output });
            output.AppendLine("===== AssistServer APK pull (exit " + pull.Code + ") =====");
            output.AppendLine(remoteApk + " -> " + localApk);
            output.AppendLine(pull.Output);
            output.AppendLine();
            WriteLog("[AIUI/CLOUD] AssistServer APK pull exit=" + pull.Code + "; " + remoteApk);
        }

        await Capture("assistserver_package", "dumpsys", "package", "com.rokid.os.sprite.assistserver");
        await Capture("assistserver_services_and_providers", "dumpsys", "package", "providers");
        await Capture("registered_activity_providers", "dumpsys", "activity", "providers");
        await Capture("assistserver_running_services", "dumpsys", "activity", "services", "com.rokid.os.sprite.assistserver");
        await Capture("all_installed_package_paths", "pm", "list", "packages", "-f");

        // These are the two authorities observed in the installed AssistServer package.
        // A SecurityException is evidence of a protected provider, not evidence of no agents.
        await Capture("aiui_packages_provider_root_query",
            "content", "query", "--uri", "content://com.rokid.os.sprite.assistserver.aiui.packages");
        await Capture("aiui_develop_provider_root_query",
            "content", "query", "--uri", "content://com.rokid.aiui.develop");

        // Official CLI inventory is kept separate from the Hi Rokid cloud resource package.
        var aix = await RunAixCommand(new[] { "device" }, device.Serial);
        File.WriteAllText(Path.Combine(dir, "aix-device-inventory.txt"), aix.Output, new UTF8Encoding(true));
        entries.Add(new { source = "aix-cli", label = "aix device", command = "aix device --serial <serial>", exitCode = aix.Code, file = "aix-device-inventory.txt" });
        output.AppendLine("===== AIX device (exit " + aix.Code + ") =====");
        output.AppendLine(aix.Output);
        output.AppendLine();

        var aixVersion = await RunShellCommand("aix --version", 20000);
        File.WriteAllText(Path.Combine(dir, "aix-cli-version.txt"), aixVersion.Output, new UTF8Encoding(true));
        entries.Add(new { source = "windows", label = "aix --version", exitCode = aixVersion.Code, file = "aix-cli-version.txt" });

        var runtime = await RunShellCommand("aix runtime current", 30000);
        File.WriteAllText(Path.Combine(dir, "aix-runtime-current.txt"), runtime.Output, new UTF8Encoding(true));
        entries.Add(new { source = "windows", label = "aix runtime current", exitCode = runtime.Code, file = "aix-runtime-current.txt" });

        // Preserve the complete logcat and a focused AIUI/AssistServer extract.
        var logcat = await AdbLong(120, "-s", device.Serial, "logcat", "-d", "-v", "threadtime");
        var logcatFile = "logcat-full.txt";
        File.WriteAllText(Path.Combine(dir, logcatFile), logcat.Output, new UTF8Encoding(true));
        var aiuiLines = logcat.Output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
            .Where(line => Regex.IsMatch(line,
                @"AIUI|Aiui|AssistServer|assistserver|DevelopAgent|agentId|agent_id|AIX|resource.?package|cloud.?resource|sprite\.aiui",
                RegexOptions.IgnoreCase))
            .ToArray();
        File.WriteAllLines(Path.Combine(dir, "logcat-aiui-filtered.txt"), aiuiLines, new UTF8Encoding(true));
        entries.Add(new { source = "adb", label = "logcat -d -v threadtime", exitCode = logcat.Code, file = logcatFile });
        entries.Add(new { source = "local-filter", label = "AIUI / AssistServer log lines", lineCount = aiuiLines.Length, file = "logcat-aiui-filtered.txt" });

        var notes = new[]
        {
            "AIX device показывает инвентарь, который сообщает официальный AIX CLI; он не доказывает отсутствие облачно загруженного ресурса Hi Rokid.",
            "Версия AssistServer — версия системного APK, а не версия облачного AIUI-агента.",
            "Если content query возвращает SecurityException / Permission Denial, это означает, что provider защищён; это не означает, что список агентов пуст.",
            "Номер версии и Agent ID облачного агента считаются установленными только при наличии явного значения в выводе/журнале. Название пакета AssistServer не подменяет эти данные.",
            "Сбор read-only. Не выполняются установка, удаление, обновление ресурсов, изменение Developer Mode или обход signature permissions."
        };
        File.WriteAllLines(Path.Combine(dir, "README-RU.txt"), notes, new UTF8Encoding(true));
        File.WriteAllText(Path.Combine(dir, "manifest.json"),
            System.Text.Json.JsonSerializer.Serialize(new
            {
                createdUtc = DateTime.UtcNow,
                device,
                purpose = "Read-only AIUI / Hi Rokid cloud resource diagnostics",
                entries,
                aiuiLogLines = aiuiLines.Length,
                interpretation = notes
            }, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }),
            new UTF8Encoding(true));

        var zip = dir + ".zip";
        try { System.IO.Compression.ZipFile.CreateFromDirectory(dir, zip); }
        catch (Exception ex) { WriteLog("[AIUI/CLOUD] ZIP error: " + ex.Message); }

        aixOutput.Text = output.ToString() +
            "===== AIUI-filtered logcat =====\r\n" +
            string.Join(Environment.NewLine, aiuiLines.TakeLast(500));
        aiuiStatus.Text = "Диагностика облачного AIUI собрана. Строк журнала AIUI: " + aiuiLines.Length +
            ". Отчёт сохранён: " + dir;
        WriteLog("[AIUI/CLOUD] Report completed: " + dir + "; AIUI log lines=" + aiuiLines.Length);
        MessageBox.Show(this,
            $"Сбор завершён.\r\nПапка: {dir}\r\nАрхив: {(File.Exists(zip) ? zip : "не создан")}\r\n\r\nЕсли провайдер отказал в чтении, это будет явно отмечено как ограничение доступа, а не как отсутствие агента.",
            "RGRV101DC — AIUI Cloud diagnostics", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    static string SafeAiuiFileName(string value)
    {
        var safe = Regex.Replace(value, @"[^A-Za-z0-9._-]+", "_");
        return string.IsNullOrWhiteSpace(safe) ? "aiui-diagnostic" : safe;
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
