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
            Text = "Установленные AIUI/AIX-агенты, полученные через официальную AIX CLI (aix device). Обычные Android APK сюда не записываются.",
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true };
        root.Controls.Add(actions, 0, 1);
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
