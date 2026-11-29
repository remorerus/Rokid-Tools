using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace RGRV101DC;

internal sealed partial class MainForm
{
    DataGridView aiuiPackagesGrid = new();
    TextBox aixOutput = new();
    Label aiuiStatus = new();
    Button aixInstallButton = new();
    Button aixLaunchPageButton = new();
    Button aixLaunchWidgetButton = new();

    void BuildAiuiTab()
    {
        var page = new TabPage("AIUI-агенты") { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White };
        workspaceTabs.TabPages.Add(page);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(10), ColumnCount = 1, RowCount = 5 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
        page.Controls.Add(root);

        var intro = new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.Gainsboro,
            Text = "AIUI / AIX: список агентов, обнаруженных официальной AIX CLI, отдельно от обычных Android-приложений. " +
                   "Список Android-пакетов ниже — дополнительная инвентаризация, а не доказательство, что каждый пакет является AIUI-агентом.",
            TextAlign = ContentAlignment.MiddleLeft
        };
        root.Controls.Add(intro, 0, 0);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true };
        root.Controls.Add(actions, 0, 1);
        AddAiuiButton(actions, "Обновить список", async () => await RefreshAiuiInventory());
        AddAiuiButton(actions, "Проверить AIX CLI", async () => await RunAixDevice());
        aixInstallButton = AddAiuiButton(actions, "Установить AIX", async () => await InstallAixPackage());
        aixLaunchPageButton = AddAiuiButton(actions, "Запустить AIUI page", async () => await LaunchAixTarget("launch-page"));
        aixLaunchWidgetButton = AddAiuiButton(actions, "Запустить AIUI widget", async () => await LaunchAixTarget("launch-widget"));
        AddAiuiButton(actions, "Включить Developer Mode", async () => await EnableAixDeveloperMode());
        AddAiuiButton(actions, "Проверить Widget layout", async () => await InspectWidgetLayout());
        AddAiuiButton(actions, "Открыть настройки разработчика", async () => await OpenDeveloperSettings());

        aiuiPackagesGrid.Dock = DockStyle.Fill;
        aiuiPackagesGrid.BackgroundColor = Color.FromArgb(18, 18, 18);
        aiuiPackagesGrid.BorderStyle = BorderStyle.None;
        aiuiPackagesGrid.GridColor = Color.FromArgb(60, 60, 60);
        aiuiPackagesGrid.EnableHeadersVisualStyles = false;
        aiuiPackagesGrid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(38, 38, 38);
        aiuiPackagesGrid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        aiuiPackagesGrid.DefaultCellStyle.BackColor = Color.FromArgb(18, 18, 18);
        aiuiPackagesGrid.DefaultCellStyle.ForeColor = Color.White;
        aiuiPackagesGrid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(45, 75, 105);
        aiuiPackagesGrid.DefaultCellStyle.SelectionForeColor = Color.White;
        aiuiPackagesGrid.RowHeadersVisible = false;
        aiuiPackagesGrid.AllowUserToAddRows = false;
        aiuiPackagesGrid.ReadOnly = true;
        aiuiPackagesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        aiuiPackagesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        aiuiPackagesGrid.Columns.Add("package", "Android package");
        aiuiPackagesGrid.Columns.Add("version", "Версия");
        aiuiPackagesGrid.Columns.Add("kind", "Классификация");
        root.Controls.Add(aiuiPackagesGrid, 0, 2);

        aiuiStatus.Dock = DockStyle.Fill;
        aiuiStatus.ForeColor = Color.Silver;
        aiuiStatus.Text = "AIX CLI ещё не проверялась. Выберите подключённые очки слева.";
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

        var footer = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 42,
            ForeColor = Color.DarkGray,
            Text = "Облачное обновление ресурсов Hi Rokid не подменяется локальной установкой AIX: официальный сценарий требует публикации в AIUI Studio и команды Update glasses resource в приложении Rokid AI/Hi Rokid.",
            TextAlign = ContentAlignment.MiddleLeft
        };
        page.Controls.Add(footer);
        page.Resize += (_, _) => { root.Padding = new Padding(10, 8, 10, 48); };
    }

    Button AddAiuiButton(FlowLayoutPanel parent, string caption, Action action)
    {
        var button = new Button
        {
            Text = caption,
            AutoSize = true,
            Height = 32,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(38, 38, 38),
            ForeColor = Color.White,
            Margin = new Padding(0, 0, 6, 5)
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

    async Task RefreshAiuiInventory()
    {
        var device = SelectedAiuiDevice();
        if (device == null || device.State != "device")
        {
            aiuiStatus.Text = "Нет выбранного авторизованного ADB-устройства. Инвентаризация не выполнена.";
            return;
        }

        aiuiStatus.Text = "Чтение Android-пакетов и версий...";
        aixOutput.Clear();
        aiuiPackagesGrid.Rows.Clear();

        var packages = await Adb("-s", device.Serial, "shell", "pm", "list", "packages", "-3");
        if (packages.Code != 0)
        {
            aiuiStatus.Text = "Не удалось прочитать Android-пакеты. Источник недоступен; список не считается пустым.";
            aixOutput.Text = packages.Output;
            WriteLog("[AIUI] pm list packages failed: " + packages.Output);
            return;
        }

        var packageIds = packages.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim().StartsWith("package:", StringComparison.Ordinal) ? x.Trim()[8..] : x.Trim())
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var dump = await Adb("-s", device.Serial, "shell", "dumpsys", "package");
        var versionMap = new Dictionary<string, string>(StringComparer.Ordinal);
        if (dump.Code == 0)
        {
            var sections = Regex.Matches(dump.Output,
                @"(?ms)^\s*Package \[([^\]]+)\].*?(?=^\s*Package \[|\z)");
            foreach (Match section in sections)
            {
                var packageId = section.Groups[1].Value;
                var version = Regex.Match(section.Value, @"(?m)^\s*versionName=([^\r\n]+)");
                versionMap[packageId] = version.Success ? version.Groups[1].Value.Trim() : "не указана";
            }
        }

        foreach (var packageId in packageIds)
        {
            var likelyAiui = Regex.IsMatch(packageId, @"aiui|aix|yoda|rokid|agent|voice|translation", RegexOptions.IgnoreCase);
            aiuiPackagesGrid.Rows.Add(packageId,
                versionMap.TryGetValue(packageId, out var version) ? version : (dump.Code == 0 ? "не получена" : "источник недоступен"),
                likelyAiui ? "Похоже на Rokid/AIUI — требует проверки" : "Сторонний Android-пакет");
        }

        aiuiStatus.Text = $"Android-пакетов сторонних разработчиков: {packageIds.Count}. Это не число AIUI-агентов.";
        WriteLog($"[AIUI] Android package inventory: {packageIds.Count} packages on {device.Serial}; dumpsys exit={dump.Code}.");
        await RunAixDevice();
    }

    async Task RunAixDevice()
    {
        var device = SelectedAiuiDevice();
        if (device == null || device.State != "device")
        {
            aiuiStatus.Text = "Выберите авторизованные очки слева; AIX CLI не запускалась.";
            return;
        }

        aiuiStatus.Text = "Выполняется AIX CLI: aix device...";
        var result = await RunAixCommand(new[] { "device" }, device.Serial);
        aixOutput.Text = result.Output;
        if (result.Code == 0)
        {
            aiuiStatus.Text = "AIX CLI завершилась успешно. Смотрите её вывод ниже: это источник сведений об AIX-агентах.";
            WriteLog("[AIUI/AIX] aix device exit=0.");
        }
        else
        {
            aiuiStatus.Text = "AIX CLI не подтверждена или завершилась ошибкой. Это не означает, что агентов нет.";
            WriteLog("[AIUI/AIX] aix device exit=" + result.Code + "; " + result.Output);
        }
    }

    async Task<(int Code, string Output)> RunAixCommand(string[] args, string serial)
    {
        var commandArgs = args.Concat(new[] { "--serial", serial });
        var command = "aix " + string.Join(" ", commandArgs.Select(QuoteCmdArgument));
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
            return (-2, "AIX CLI timeout: 90 секунд. Проверьте подключение, Node.js 20+ и установку @yodaos-pkg/aix-cli.");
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
            "Будет выполнена локальная установка выбранного AIX через AIX CLI/ADB. Это НЕ публикация в облако и НЕ обновление Hi Rokid cloud resources.\r\n\r\nПродолжить?",
            "Локальная установка AIX", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        aiuiStatus.Text = "Локальная установка AIX...";
        var result = await RunAixCommand(new[] { "install", dialog.FileName }, device.Serial);
        aixOutput.Text = result.Output;
        aiuiStatus.Text = result.Code == 0
            ? "AIX CLI завершилась с exit 0. Проверьте подтверждение установки в выводе и обновите список."
            : "Установка AIX не подтверждена. Смотрите вывод CLI.";
        WriteLog("[AIUI/AIX] aix install exit=" + result.Code + "; " + result.Output);
        await RefreshAiuiInventory();
    }

    async Task LaunchAixTarget(string command)
    {
        var device = SelectedAiuiDevice();
        if (device == null || device.State != "device")
        {
            MessageBox.Show(this, "Сначала выберите авторизованные очки слева.");
            return;
        }
        var target = Ask("Введите путь к каталогу проекта или .aix-пакету / идентификатор агента:", "");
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
        aiuiStatus.Text = result.Code == 0
            ? "Команда AIX CLI завершена. Фактический запуск должен быть подтверждён на очках."
            : "Запуск не подтверждён; смотрите вывод AIX CLI.";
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
            "Включить AIUI Developer Mode на выбранных очках? Изменение Developer Mode может перезагрузить Widgets; динамические Widgets потребуется запустить повторно.",
            "AIUI Developer Mode", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        var result = await RunAixCommand(new[] { "device", "set-dev" }, device.Serial);
        aixOutput.Text = result.Output;
        aiuiStatus.Text = result.Code == 0
            ? "AIX CLI завершила команду включения Developer Mode. Проверьте состояние повторной командой «Обновить список»."
            : "Developer Mode не подтверждён; смотрите вывод AIX CLI.";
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
        var result = await RunAixCommand(new[] { "widget-layout" }, device.Serial);
        aixOutput.Text = result.Output;
        aiuiStatus.Text = result.Code == 0
            ? "Получен ответ AIX CLI о раскладке Widgets."
            : "Не удалось прочитать Widget layout; смотрите вывод AIX CLI.";
        WriteLog("[AIUI/AIX] aix widget-layout exit=" + result.Code + "; " + result.Output);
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
        aiuiStatus.Text = result.Code == 0
            ? "Открытие настроек разработчика запрошено. Найдите AIUI и Update glasses resource на самих очках/в приложении."
            : "Не удалось открыть настройки разработчика. См. вывод.";
        WriteLog("[AIUI] Developer settings intent exit=" + result.Code + "; " + result.Output);
    }
}
