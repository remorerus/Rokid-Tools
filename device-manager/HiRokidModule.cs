using System.Diagnostics;
using System.Text;

namespace RGRV101DC;

internal sealed partial class MainForm
{
    readonly TabControl hiRokidTabs = new() { Dock = DockStyle.Fill };
    readonly ComboBox hiDeviceSelector = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 360, BackColor = Color.FromArgb(35, 35, 35), ForeColor = Color.White };
    readonly Label hiOverviewStatus = new();
    readonly TextBox hiDeviceOutput = new();
    readonly TextBox hiDisplayOutput = new();
    readonly TextBox hiAiuiOutput = new();
    readonly ListBox hiMediaList = new();
    readonly Label hiMediaStatus = new();
    readonly TextBox hiDiagnosticsOutput = new();
    readonly Label hiMobileStatus = new();

    void BuildHiRokidWorkspace(TabPage host)
    {
        host.Padding = new Padding(8);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Color.FromArgb(12, 12, 12) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var deviceBar = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, BackColor = Color.FromArgb(12, 12, 12), Padding = new Padding(0, 4, 0, 0) };
        deviceBar.Controls.Add(new Label { Text = "Активные очки:", AutoSize = true, ForeColor = Color.Gainsboro, Padding = new Padding(0, 7, 0, 0) });
        deviceBar.Controls.Add(hiDeviceSelector);
        HiButton(deviceBar, "Обновить устройства", async () => { await RefreshDevices(); RefreshHiDeviceSelector(); });
        layout.Controls.Add(deviceBar, 0, 0);
        layout.Controls.Add(hiRokidTabs, 0, 1);
        host.Controls.Add(layout);
        RefreshHiDeviceSelector();
        AddHiPage("Обзор", BuildHiOverview());
        AddHiPage("Привязка", BuildHiPairing());
        AddHiPage("Устройство", BuildHiDevice());
        AddHiPage("Дисплей", BuildHiDisplay());
        AddHiPage("AIUI и агенты", BuildHiAiui());
        var widgetsPage = new TabPage("Windows-виджеты") { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White };
        hiRokidTabs.TabPages.Add(widgetsPage);
        BuildHiWidgetsPage(widgetsPage);
        AddHiPage("Медиатека", BuildHiMedia());
        AddHiPage("Ресурсы Hi Rokid", BuildHiResources());
        AddHiPage("AI-сервисы и переводчик", BuildHiServices());
        AddHiPage("Мобильные мосты", BuildHiMobile());
        AddHiPage("Диагностика", BuildHiDiagnostics());
        AddHiPage("BLE-канал", BuildHiBleDiagnostics());
        hiRokidTabs.SelectedIndex = 0;
    }

    void RefreshHiDeviceSelector()
    {
        var previous = (hiDeviceSelector.SelectedItem as Device)?.Serial;
        hiDeviceSelector.DataSource = null;
        var available = devices.Where(d => d.State == "device").ToList();
        hiDeviceSelector.DataSource = available;
        hiDeviceSelector.DisplayMember = nameof(Device.Serial);
        if (previous != null)
        {
            var index = available.FindIndex(d => d.Serial == previous);
            if (index >= 0) hiDeviceSelector.SelectedIndex = index;
        }
    }

    Device? SelectedHiReadyDevice(string action)
    {
        if (hiDeviceSelector.SelectedItem is Device d && d.State == "device") return d;
        MessageBox.Show(this, "В разделе Hi Rokid выберите авторизованные очки в списке сверху.");
        return null;
    }

    void AddHiPage(string title, Control content)
    {
        var page = new TabPage(title) { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White, Padding = new Padding(10) };
        content.Dock = DockStyle.Fill;
        page.Controls.Add(content);
        hiRokidTabs.TabPages.Add(page);
    }

    Panel HiPanel()
        => new() { Dock = DockStyle.Fill, BackColor = Color.FromArgb(17, 17, 17), Padding = new Padding(12), AutoScroll = true };

    Label HiLabel(string value, int height = 34)
        => new() { Text = value, Dock = DockStyle.Top, Height = height, ForeColor = Color.Gainsboro, AutoSize = false };

    TextBox HiOutput()
        => new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both,
            WordWrap = false, BackColor = Color.FromArgb(5, 5, 5), ForeColor = Color.Gainsboro,
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 9) };

    FlowLayoutPanel HiButtons()
        => new() { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, BackColor = Color.FromArgb(17, 17, 17), Padding = new Padding(0, 4, 0, 8) };

    void HiButton(FlowLayoutPanel bar, string caption, Action action)
    {
        var b = new Button { Text = caption, AutoSize = true, Height = 32, FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(38, 38, 38), ForeColor = Color.White, Margin = new Padding(0, 0, 7, 5) };
        b.FlatAppearance.BorderColor = Color.FromArgb(75, 75, 75);
        b.Click += (_, _) => action();
        bar.Controls.Add(b);
    }

    Control BuildHiOverview()
    {
        var p = HiPanel();
        var heading = new Label { Text = "Hi Rokid — интеграция с очками", Dock = DockStyle.Top, Height = 42,
            Font = new Font("Segoe UI Semibold", 16), ForeColor = Color.White };
        hiOverviewStatus.Dock = DockStyle.Top;
        hiOverviewStatus.Height = 90;
        hiOverviewStatus.ForeColor = Color.Gainsboro;
        hiOverviewStatus.Text = "Состояние ещё не запрошено. Выберите авторизованные очки в разделе RGRV101DC и нажмите «Обновить состояние».";
        var bar = HiButtons();
        HiButton(bar, "Обновить состояние", async () => await RefreshHiOverview());
        HiButton(bar, "Bluetooth-настройки (диагностика)", async () => await OpenHiDeviceSettings("android.settings.BLUETOOTH_SETTINGS"));
        HiButton(bar, "Открыть Wi-Fi на очках", async () => await OpenHiDeviceSettings("android.settings.WIFI_SETTINGS"));
        var note = HiLabel("В этом разделе собраны функции Hi Rokid. Существующая вкладка RGRV101DC сохранена отдельно. Статусы показывают только фактически полученные ответы ADB/CLI; облачные и мобильные функции не подменяются фиктивными состояниями.", 90);
        p.Controls.Add(note); p.Controls.Add(hiOverviewStatus); p.Controls.Add(bar); p.Controls.Add(heading);
        return p;
    }

    async Task RefreshHiOverview()
    {
        var d = SelectedHiReadyDevice("обновления Hi Rokid");
        if (d == null) return;
        hiOverviewStatus.Text = "Запрашиваю состояние очков…";
        var model = await Adb("-s", d.Serial, "shell", "getprop", "ro.product.model");
        var battery = await Adb("-s", d.Serial, "shell", "dumpsys", "battery");
        var wifi = await Adb("-s", d.Serial, "shell", "dumpsys", "wifi");
        var bt = await Adb("-s", d.Serial, "shell", "settings", "get", "global", "bluetooth_on");
        var batteryLevel = System.Text.RegularExpressions.Regex.Match(battery.Output, @"level:\s*(\d+)").Groups[1].Value;
        var wifiState = System.Text.RegularExpressions.Regex.Match(wifi.Output, @"Wi-Fi is (enabled|disabled)", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Groups[1].Value;
        hiOverviewStatus.Text = $"ADB: {d.State}   •   Serial: {d.Serial}\r\nМодель: {(string.IsNullOrWhiteSpace(model.Output) ? d.Model : model.Output)}\r\nБатарея: {(batteryLevel.Length > 0 ? batteryLevel + "%" : "не сообщена")}   •   Bluetooth setting: {bt.Output}\r\nWi-Fi: {(wifiState.Length > 0 ? wifiState : "состояние не распознано из dumpsys")}\r\nЭто состояние Android/ADB, не статус облачной учётной записи Hi Rokid.";
        WriteLog("[HI ROKID] Обновлён статус устройства " + d.Serial);
    }

    Control BuildHiPairing()
    {
        var p = HiPanel();
        var title = new Label { Text = "Привязка и восстановление соединения", Dock = DockStyle.Top, Height = 38,
            Font = new Font("Segoe UI Semibold", 14), ForeColor = Color.White };
        var body = HiLabel(
            "Официальная привязка Hi Rokid отличается от простого Bluetooth-сопряжения Android. Не удаляйте существующую привязку и не выполняйте сброс ради диагностики.\r\n\r\n" +
            "1. Откройте Hi Rokid / Rokid AI на телефоне и войдите в свою учётную запись.\r\n" +
            "2. Переведите очки в режим сопряжения по инструкции для вашей модели: сложите правую дужку и трижды нажмите функциональную кнопку; дождитесь синего индикатора.\r\n" +
            "3. Выберите очки именно внутри приложения Hi Rokid и завершите процедуру там.\r\n" +
            "4. После привязки проверьте управление, камеру и медиатеку в официальном приложении.\r\n\r\n" +
            "Важно: очки могут быть привязаны только к одной учётной записи Rokid одновременно. Повторная привязка к другой учётной записи очищает информацию на очках. Не отвязывайте устройство и не запускайте перенос аккаунта ради проверки Windows-интеграции.\r\n\r\n" +
            "Системные Bluetooth-настройки здесь предназначены только для диагностики. Первичное сопряжение выполняйте внутри Hi Rokid. Windows может проверить ADB-доступ, но публичный ADB не подтверждает привязку к облачной учётной записи. Неизвестный статус так и остаётся неизвестным.", 290);
        var bar = HiButtons();
        HiButton(bar, "Системные Bluetooth-настройки (не для привязки)", async () => await OpenHiDeviceSettings("android.settings.BLUETOOTH_SETTINGS"));
        HiButton(bar, "Обновить ADB-устройства", async () => await RefreshDevices());
        HiButton(bar, "Открыть официальную инструкцию", () => OpenHiUrl("https://global.rokid.com/blogs/academy-glasses/2-4-connect-to-your-devices"));
        p.Controls.Add(body); p.Controls.Add(bar); p.Controls.Add(title);
        return p;
    }

    Control BuildHiDevice()
    {
        var p = HiPanel();
        var bar = HiButtons();
        HiButton(bar, "Считать состояние", async () => await ReadHiDeviceState());
        HiButton(bar, "Wi-Fi", async () => await OpenHiDeviceSettings("android.settings.WIFI_SETTINGS"));
        HiButton(bar, "Bluetooth", async () => await OpenHiDeviceSettings("android.settings.BLUETOOTH_SETTINGS"));
        HiButton(bar, "Батарея", async () => await AppendHiDeviceCommand("dumpsys", "battery"));
        HiButton(bar, "Свойства Android", async () => await AppendHiDeviceCommand("getprop"));
        hiDeviceOutput.Dock = DockStyle.Fill;
        hiDeviceOutput.Multiline = true; hiDeviceOutput.ReadOnly = true; hiDeviceOutput.ScrollBars = ScrollBars.Both;
        hiDeviceOutput.WordWrap = false; hiDeviceOutput.BackColor = Color.FromArgb(5, 5, 5);
        hiDeviceOutput.ForeColor = Color.Gainsboro; hiDeviceOutput.Font = new Font("Consolas", 9);
        p.Controls.Add(hiDeviceOutput); p.Controls.Add(bar);
        return p;
    }

    async Task ReadHiDeviceState()
    {
        var d = SelectedHiReadyDevice("чтения состояния Hi Rokid");
        if (d == null) return;
        var commands = new (string Name, string[] Args)[] {
            ("Модель", new[] { "shell", "getprop", "ro.product.model" }),
            ("Версия Android", new[] { "shell", "getprop", "ro.build.version.release" }),
            ("Сборка", new[] { "shell", "getprop", "ro.build.fingerprint" }),
            ("Батарея", new[] { "shell", "dumpsys", "battery" }),
            ("Wi-Fi", new[] { "shell", "dumpsys", "wifi" }),
            ("Bluetooth", new[] { "shell", "dumpsys", "bluetooth_manager" }),
            ("Питание/сон", new[] { "shell", "dumpsys", "power" })
        };
        var sb = new StringBuilder();
        foreach (var item in commands)
        {
            var r = await Adb(new[] { "-s", d.Serial }.Concat(item.Args).ToArray());
            sb.AppendLine("===== " + item.Name + " (exit " + r.Code + ") =====");
            sb.AppendLine(r.Output); sb.AppendLine();
        }
        hiDeviceOutput.Text = sb.ToString();
        WriteLog("[HI ROKID] Состояние устройства считано: " + d.Serial);
    }

    async Task AppendHiDeviceCommand(params string[] args)
    {
        var d = SelectedHiReadyDevice("чтения параметров устройства");
        if (d == null) return;
        var r = await Adb(new[] { "-s", d.Serial, "shell" }.Concat(args).ToArray());
        hiDeviceOutput.Text = r.Output;
        WriteLog("[HI ROKID] " + string.Join(" ", args) + "; exit=" + r.Code);
    }

    async Task OpenHiDeviceSettings(string action)
    {
        var d = SelectedHiReadyDevice("открытия системных настроек");
        if (d == null) return;
        var r = await Adb("-s", d.Serial, "shell", "am", "start", "-a", action);
        WriteLog("[HI ROKID] " + action + "; exit=" + r.Code + "; " + r.Output);
    }

    Control BuildHiDisplay()
    {
        var p = HiPanel();
        var title = new Label { Text = "Настройки дисплея очков", Dock = DockStyle.Top, Height = 38,
            Font = new Font("Segoe UI Semibold", 14), ForeColor = Color.White };
        var note = HiLabel(
            "Здесь Windows напрямую опрашивает выбранные очки через ADB. Сбор включает параметры дисплейной подсистемы и возможные ключи конфигурации. " +
            "Глобальная высота изображения из Hi Rokid — отдельная настройка очков; её нельзя подменять системной яркостью или масштабом Android. " +
            "Пока точный интерфейс записи этой настройки не подтверждён, панель работает в безопасном режиме чтения.", 88);
        var bar = HiButtons();
        HiButton(bar, "Считать параметры дисплея", async () => await ReadHiDisplaySettings());
        HiButton(bar, "Сохранить отчёт", SaveHiDisplayReport);
        hiDisplayOutput.Dock = DockStyle.Fill;
        hiDisplayOutput.Multiline = true; hiDisplayOutput.ReadOnly = true;
        hiDisplayOutput.ScrollBars = ScrollBars.Both; hiDisplayOutput.WordWrap = false;
        hiDisplayOutput.BackColor = Color.FromArgb(5, 5, 5); hiDisplayOutput.ForeColor = Color.Gainsboro;
        hiDisplayOutput.Font = new Font("Consolas", 9);
        p.Controls.Add(hiDisplayOutput); p.Controls.Add(bar); p.Controls.Add(note); p.Controls.Add(title);
        return p;
    }

    async Task ReadHiDisplaySettings()
    {
        var d = SelectedHiReadyDevice("чтения настроек дисплея");
        if (d == null) return;
        hiDisplayOutput.Text = "Собираю параметры дисплея напрямую с очков…";
        var commands = new (string Name, string[] Args)[] {
            ("Display service", new[] { "shell", "dumpsys", "display" }),
            ("Window displays", new[] { "shell", "dumpsys", "window", "displays" }),
            ("SurfaceFlinger", new[] { "shell", "dumpsys", "SurfaceFlinger" }),
            ("Window manager size", new[] { "shell", "wm", "size" }),
            ("Window manager density", new[] { "shell", "wm", "density" }),
            ("System settings", new[] { "shell", "settings", "list", "system" }),
            ("Secure settings", new[] { "shell", "settings", "list", "secure" }),
            ("Global settings", new[] { "shell", "settings", "list", "global" }),
            ("Overlay packages", new[] { "shell", "cmd", "overlay", "list" }),
            ("Display-related properties", new[] { "shell", "getprop" })
        };
        var sb = new StringBuilder();
        sb.AppendLine("RGRV101DC / Hi Rokid — DISPLAY DIAGNOSTICS");
        sb.AppendLine("UTC: " + DateTime.UtcNow.ToString("O"));
        sb.AppendLine("Device: " + d.Serial);
        sb.AppendLine("Mode: read-only; no settings changed.");
        var relevant = new System.Text.RegularExpressions.Regex(
            "(display|height|position|align|offset|scale|brightness|font|density|resolution|screen|glasses|hud|eye|optic|panel)",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        foreach (var item in commands)
        {
            var r = await Adb(new[] { "-s", d.Serial }.Concat(item.Args).ToArray());
            sb.AppendLine("\r\n===== " + item.Name + " | exit=" + r.Code + " =====");
            if (item.Name.Contains("settings", StringComparison.OrdinalIgnoreCase) ||
                item.Name == "Display-related properties")
            {
                var lines = r.Output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None)
                    .Where(line => relevant.IsMatch(line)).ToArray();
                sb.AppendLine(lines.Length == 0
                    ? "Совпадающие ключи не найдены. Полный вывод не скрыт: см. следующий раздел сырого отчёта."
                    : string.Join("\r\n", lines));
                sb.AppendLine("--- RAW OUTPUT ---");
            }
            sb.AppendLine(r.Output);
        }
        sb.AppendLine("\r\nNOTE: отсутствие ключа в Android Settings не доказывает отсутствие настройки в Hi Rokid.");
        sb.AppendLine("Global display height may be stored or applied through a private Hi Rokid/device service.");
        hiDisplayOutput.Text = sb.ToString();
        WriteLog("[HI ROKID/DISPLAY] Диагностика дисплея собрана: " + d.Serial);
    }

    void SaveHiDisplayReport()
    {
        if (string.IsNullOrWhiteSpace(hiDisplayOutput.Text))
        {
            MessageBox.Show(this, "Сначала считайте параметры дисплея.");
            return;
        }
        using var dialog = new SaveFileDialog {
            Filter = "Текстовый отчёт (*.txt)|*.txt",
            FileName = "HiRokid-display-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt"
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            File.WriteAllText(dialog.FileName, hiDisplayOutput.Text, Encoding.UTF8);
            WriteLog("[HI ROKID/DISPLAY] Отчёт сохранён: " + dialog.FileName);
        }
    }

    Control BuildHiAiui()
    {
        var p = HiPanel();
        var note = HiLabel("Инвентаризация ниже использует официальную AIX CLI на выбранных очках. Она показывает установленные AIX-пакеты и состояние Widget Runtime; это не полный список встроенных системных AI-агентов Hi Rokid.", 62);
        var bar = HiButtons();
        HiButton(bar, "Обновить инвентаризацию", async () => await RefreshHiAixInventory());
        HiButton(bar, "Включить Developer Mode", async () => await EnableHiAixDeveloperMode());
        HiButton(bar, "Widget layout", async () => await ReadHiWidgetLayout());
        HiButton(bar, "Запустить AIUI-виджет на очках", async () => await LaunchHiAixWidget());
        HiButton(bar, "Установить локальный .aix", async () => await InstallAixPackage());
        hiAiuiOutput.Dock = DockStyle.Fill; hiAiuiOutput.Multiline = true; hiAiuiOutput.ReadOnly = true;
        hiAiuiOutput.ScrollBars = ScrollBars.Both; hiAiuiOutput.WordWrap = false;
        hiAiuiOutput.BackColor = Color.FromArgb(5, 5, 5); hiAiuiOutput.ForeColor = Color.Gainsboro;
        hiAiuiOutput.Font = new Font("Consolas", 9);
        p.Controls.Add(hiAiuiOutput); p.Controls.Add(bar); p.Controls.Add(note);
        return p;
    }

    async Task RefreshHiAixInventory()
    {
        var d = SelectedHiReadyDevice("инвентаризации AIUI");
        if (d == null) return;
        hiAiuiOutput.Text = "Выполняется aix device…";
        var r = await RunAixCommand(new[] { "device" }, d.Serial);
        hiAiuiOutput.Text = r.Output;
        WriteLog("[HI ROKID/AIUI] aix device exit=" + r.Code + "; " + r.Output);
    }

    async Task EnableHiAixDeveloperMode()
    {
        var d = SelectedHiReadyDevice("включения AIUI Developer Mode");
        if (d == null) return;
        if (MessageBox.Show(this, "Включить AIUI Developer Mode? Перезапуск Widget Runtime может остановить активные Widgets.", "Hi Rokid / AIUI", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        var r = await RunAixCommand(new[] { "device", "set-dev" }, d.Serial);
        hiAiuiOutput.Text = r.Output;
        WriteLog("[HI ROKID/AIUI] set-dev exit=" + r.Code + "; " + r.Output);
    }

    async Task ReadHiWidgetLayout()
    {
        var d = SelectedHiReadyDevice("чтения Widget layout");
        if (d == null) return;
        var r = await RunAixCommand(new[] { "widget-layout", "show" }, d.Serial);
        hiAiuiOutput.Text = r.Output;
        WriteLog("[HI ROKID/AIUI] widget-layout show exit=" + r.Code + "; " + r.Output);
    }

    async Task LaunchHiAixWidget()
    {
        var d = SelectedHiReadyDevice("запуска AIUI-виджета на очках");
        if (d == null) return;
        var agent = Ask("Путь к установленному AIUI-агенту или каталогу проекта:", "");
        if (string.IsNullOrWhiteSpace(agent)) return;
        var widget = Ask("Точный путь Widget из app.json, например widgets/clock/index:", "");
        if (string.IsNullOrWhiteSpace(widget)) return;
        var args = new List<string> { "launch-widget", agent.Trim(), widget.Trim() };
        var position = Ask("Начальная позиция в сетке (необязательно, оставьте пустым для автоматической):", "");
        if (!string.IsNullOrWhiteSpace(position))
        {
            if (!int.TryParse(position.Trim(), out var parsedPosition) || parsedPosition < 0)
            {
                MessageBox.Show(this, "Позиция должна быть целым неотрицательным числом.");
                return;
            }
            args.Add("--position");
            args.Add(parsedPosition.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
        var parameters = Ask("Параметры Widget в JSON (необязательно):", "");
        if (!string.IsNullOrWhiteSpace(parameters))
        {
            try { using var _ = System.Text.Json.JsonDocument.Parse(parameters); }
            catch (Exception ex) { MessageBox.Show(this, "Некорректный JSON: " + ex.Message); return; }
            args.Add("--params");
            args.Add(parameters);
        }
        hiAiuiOutput.Text = "Отправляю запрос запуска AIUI Widget через официальную AIX CLI…";
        var result = await RunAixCommand(args.ToArray(), d.Serial);
        hiAiuiOutput.Text = result.Output;
        WriteLog("[HI ROKID/AIUI/WIDGET] launch-widget exit=" + result.Code + "; " + result.Output);
        if (result.Code == 0)
        {
            hiAiuiOutput.AppendText("\r\n\r\nКоманда CLI завершилась с exit 0. Это подтверждает принятие команды, но не доказывает, что Widget отрисовался на очках. Проверьте экран очков и затем обновите Widget layout.");
        }
    }

    Control BuildHiMedia()
    {
        var p = HiPanel();
        hiMediaStatus.Dock = DockStyle.Fill;
        hiMediaStatus.ForeColor = Color.Gainsboro; hiMediaStatus.Text = "Файлы ищутся непосредственно в доступных каталогах очков. Облачная медиатека телефона здесь не подменяется.";
        hiMediaList.Dock = DockStyle.Fill; hiMediaList.BackColor = Color.FromArgb(5, 5, 5);
        hiMediaList.ForeColor = Color.Gainsboro; hiMediaList.BorderStyle = BorderStyle.FixedSingle;
        var bar = HiButtons();
        HiButton(bar, "Найти фото, видео и аудио на очках", async () => await ScanHiMedia());
        HiButton(bar, "Забрать выбранный файл на ПК", async () => await PullHiMedia());
        HiButton(bar, "Отправить файл с ПК на очки", async () => await PushHiMedia());
        var mediaControls = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(4) };
        mediaControls.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        mediaControls.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        mediaControls.Controls.Add(bar, 0, 0);
        mediaControls.Controls.Add(hiMediaStatus, 0, 1);
        var mediaSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterWidth = 7,
            Panel1MinSize = 80,
            Panel2MinSize = 120,
            BackColor = Color.FromArgb(55, 55, 55)
        };
        mediaSplit.Panel1.Controls.Add(mediaControls);
        mediaSplit.Panel2.Controls.Add(hiMediaList);
        p.Controls.Add(mediaSplit);
        SetInitialSplitterDistance(mediaSplit, 130);
        return p;
    }

    async Task ScanHiMedia()
    {
        var d = SelectedHiReadyDevice("поиска медиаданных");
        if (d == null) return;
        hiMediaList.Items.Clear();
        hiMediaStatus.Text = "Сканирование фото, видео, аудио и загрузок…";
        var r = await Adb("-s", d.Serial, "shell", "sh", "-c",
            "for d in /sdcard/DCIM /sdcard/Pictures /sdcard/Movies /sdcard/Recordings /sdcard/Music /sdcard/Podcasts /sdcard/Download; do [ -d \"$d\" ] && find \"$d\" -type f 2>/dev/null; done");
        foreach (var line in r.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            if (line.Trim().Length > 0) hiMediaList.Items.Add(line.Trim());
        hiMediaStatus.Text = $"Найдено файлов: {hiMediaList.Items.Count}. Exit: {r.Code}. Доступ зависит от прав и структуры каталогов прошивки.";
        WriteLog("[HI ROKID/MEDIA] scan exit=" + r.Code + "; files=" + hiMediaList.Items.Count);
    }

    async Task PullHiMedia()
    {
        var d = SelectedHiReadyDevice("копирования медиафайла");
        if (d == null) return;
        var remote = hiMediaList.SelectedItem?.ToString();
        if (string.IsNullOrWhiteSpace(remote)) { MessageBox.Show(this, "Сначала выберите файл в списке."); return; }
        using var dialog = new SaveFileDialog { FileName = Path.GetFileName(remote), Title = "Сохранить файл с очков" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var r = await Adb("-s", d.Serial, "pull", remote, dialog.FileName);
        hiMediaStatus.Text = r.Code == 0 ? "Файл скопирован: " + dialog.FileName : "Копирование не подтверждено: " + r.Output;
        WriteLog("[HI ROKID/MEDIA] pull " + remote + " exit=" + r.Code + "; " + r.Output);
    }

    async Task PushHiMedia()
    {
        var d = SelectedHiReadyDevice("передачи файла на очки");
        if (d == null) return;
        using var dialog = new OpenFileDialog
        {
            Title = "Выберите фото, видео или аудио для передачи на очки",
            Filter = "Медиафайлы|*.jpg;*.jpeg;*.png;*.webp;*.mp4;*.mov;*.m4v;*.mkv;*.mp3;*.m4a;*.wav;*.aac;*.ogg;*.flac|Все файлы|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var ext = Path.GetExtension(dialog.FileName).ToLowerInvariant();
        var destination = ext switch
        {
            ".jpg" or ".jpeg" or ".png" or ".webp" => "/sdcard/Pictures/RGRV101DC",
            ".mp4" or ".mov" or ".m4v" or ".mkv" => "/sdcard/Movies/RGRV101DC",
            ".mp3" or ".m4a" or ".wav" or ".aac" or ".ogg" or ".flac" => "/sdcard/Music/RGRV101DC",
            _ => "/sdcard/Download/RGRV101DC"
        };

        hiMediaStatus.Text = "Подготавливаю каталог на очках…";
        var mkdir = await Adb("-s", d.Serial, "shell", "mkdir", "-p", destination);
        if (mkdir.Code != 0)
        {
            hiMediaStatus.Text = "Не удалось создать каталог на очках: " + mkdir.Output;
            WriteLog("[HI ROKID/MEDIA] mkdir failed exit=" + mkdir.Code + "; " + mkdir.Output);
            return;
        }

        var remote = destination + "/" + Path.GetFileName(dialog.FileName);
        hiMediaStatus.Text = "Передаю файл на очки: " + Path.GetFileName(dialog.FileName);
        var push = await Adb("-s", d.Serial, "push", dialog.FileName, remote);
        if (push.Code != 0)
        {
            hiMediaStatus.Text = "Передача не подтверждена: " + push.Output;
            WriteLog("[HI ROKID/MEDIA] push failed " + remote + " exit=" + push.Code + "; " + push.Output);
            return;
        }

        var scan = await Adb("-s", d.Serial, "shell", "am", "broadcast",
            "-a", "android.intent.action.MEDIA_SCANNER_SCAN_FILE", "-d", "file://" + remote);
        hiMediaStatus.Text = "Файл передан: " + remote + ". Индексация галереи запрошена; её завершение зависит от прошивки.";
        WriteLog("[HI ROKID/MEDIA] push success " + remote + "; media-scan exit=" + scan.Code + "; " + scan.Output);
        await ScanHiMedia();
    }

    Control BuildHiResources()
    {
        var p = HiPanel();
        var title = new Label { Text = "Обновление облачных ресурсов Hi Rokid", Dock = DockStyle.Top, Height = 38,
            Font = new Font("Segoe UI Semibold", 14), ForeColor = Color.White };
        var body = HiLabel(
            "Важно: локальная команда aix install не публикует пакет в облако и не запускает обновление ресурсов очков.\r\n\r\n" +
            "Подтверждённый рабочий маршрут: собрать и проверить пакет в AIUI Studio → опубликовать/синхронизировать его в облаке → открыть Hi Rokid на телефоне → Настройки очков → Developer/раздел ресурсов → Update glasses resource package. Названия пунктов могут отличаться по версии приложения.\r\n\r\n" +
            "Прямой вызов закрытого облачного API из Windows не реализован: публичный CXR-L SDK не подтверждает такой метод. Эта панель не будет выдавать локальную установку за облачное обновление.", 190);
        var bar = HiButtons();
        HiButton(bar, "Открыть документацию AIX CLI", () => OpenHiUrl("https://open.rokid.com/aiui/tools/cli?lang=en-US&version=latest"));
        HiButton(bar, "Открыть документацию Rokid SDK", () => OpenHiUrl("https://developerdoc.rokid.com/sdk?lang=en"));
        HiButton(bar, "Проверить локальный AIX инвентарь", async () => { await RefreshHiAixInventory(); hiRokidTabs.SelectedTab = hiRokidTabs.TabPages.Cast<TabPage>().FirstOrDefault(t => t.Text == "AIUI и агенты"); });
        p.Controls.Add(body); p.Controls.Add(bar); p.Controls.Add(title);
        return p;
    }


    Control BuildHiServices()
    {
        var p = HiPanel();
        var title = new Label { Text = "AI-сервисы, ассистент и переводчик", Dock = DockStyle.Top, Height = 38,
            Font = new Font("Segoe UI Semibold", 14), ForeColor = Color.White };
        var body = HiLabel(
            "В Hi Rokid доступны функции AI-ассистента, AI-сервисов, выбора ассистента и перевода. Их активация зависит от региона, версии приложения, учётной записи, сетевого доступа и доступных сервисов Rokid.\r\n\r\n" +
            "Эта панель не отправляет команды в закрытые облачные сервисы и не имитирует перевод. Для штатного запуска AI-функций используйте официальный Hi Rokid на привязанном телефоне. Windows-интеграция может управлять только теми локальными возможностями очков, для которых есть подтверждённый интерфейс ADB/AIX/CXR-L.\r\n\r\n" +
            "После выполнения действия в приложении вернитесь сюда и обновите состояние устройства/AIUI, чтобы проверить фактические изменения.", 185);
        var bar = HiButtons();
        HiButton(bar, "Официальное приложение Hi Rokid", () => OpenHiUrl("https://play.google.com/store/apps/details?id=com.rokid.sprite.global.aiapp"));
        HiButton(bar, "Документация CXR-L", () => OpenHiUrl("https://developerdoc.rokid.com/sdk?lang=en"));
        HiButton(bar, "Обновить состояние очков", async () => await RefreshHiOverview());
        p.Controls.Add(body); p.Controls.Add(bar); p.Controls.Add(title);
        return p;
    }

    Control BuildHiMobile()
    {
        var p = HiPanel();
        var title = new Label { Text = "Мобильные клиенты и CXR-L", Dock = DockStyle.Top, Height = 38,
            Font = new Font("Segoe UI Semibold", 14), ForeColor = Color.White };
        hiMobileStatus.Dock = DockStyle.Top; hiMobileStatus.Height = 115;
        hiMobileStatus.ForeColor = Color.Gainsboro;
        hiMobileStatus.Text =
            "Android-планшет: companion bridge SDK-адаптер не подключён.\r\n" +
            "iPhone: companion bridge SDK-адаптер не подключён.\r\n\r\n" +
            "Оба клиента предусмотрены отдельными равноправными участниками. Для реальной интеграции нужны точные CXR-L API/артефакты соответствующих SDK; iOS-сборка и подпись требуют macOS/Xcode. Нельзя безопасно выдумывать API или считать произвольный TCP-клиент подключённым к Hi Rokid.";
        var bar = HiButtons();
        HiButton(bar, "Android CXR-L документация", () => OpenHiUrl("https://github.com/rokid/mobile-sdk-android-docs"));
        HiButton(bar, "iOS CXR-L документация", () => OpenHiUrl("https://github.com/rokid/mobile-sdk-ios-docs"));
        HiButton(bar, "Обзор SDK", () => OpenHiUrl("https://developerdoc.rokid.com/sdk?lang=en"));
        p.Controls.Add(hiMobileStatus); p.Controls.Add(bar); p.Controls.Add(title);
        return p;
    }

    Control BuildHiDiagnostics()
    {
        var p = HiPanel();
        var bar = HiButtons();
        HiButton(bar, "Собрать диагностику Hi Rokid", async () => await CollectHiDiagnostics());
        HiButton(bar, "Сохранить отчёт", SaveHiDiagnostics);
        hiDiagnosticsOutput.Dock = DockStyle.Fill; hiDiagnosticsOutput.Multiline = true; hiDiagnosticsOutput.ReadOnly = true;
        hiDiagnosticsOutput.ScrollBars = ScrollBars.Both; hiDiagnosticsOutput.WordWrap = false;
        hiDiagnosticsOutput.BackColor = Color.FromArgb(5, 5, 5); hiDiagnosticsOutput.ForeColor = Color.Gainsboro;
        hiDiagnosticsOutput.Font = new Font("Consolas", 9);
        p.Controls.Add(hiDiagnosticsOutput); p.Controls.Add(bar);
        return p;
    }

    async Task CollectHiDiagnostics()
    {
        var d = SelectedHiReadyDevice("сбора диагностики Hi Rokid");
        if (d == null) return;
        var commands = new (string Name, string[] Args)[] {
            ("Build and firmware identity", new[] { "shell", "sh", "-c", "for k in ro.product.model ro.product.device ro.build.display.id ro.build.version.release ro.build.version.incremental ro.build.fingerprint ro.build.version.security_patch; do echo \"$k=$(getprop $k)\"; done" }),
            ("getprop", new[] { "shell", "getprop" }),
            ("battery", new[] { "shell", "dumpsys", "battery" }),
            ("wifi", new[] { "shell", "dumpsys", "wifi" }),
            ("bluetooth", new[] { "shell", "dumpsys", "bluetooth_manager" }),
            ("power", new[] { "shell", "dumpsys", "power" }),
            ("deviceidle", new[] { "shell", "dumpsys", "deviceidle" }),
            ("Third-party packages", new[] { "shell", "pm", "list", "packages", "-3" }),
            ("Rokid / YodaOS / AIUI packages", new[] { "shell", "sh", "-c", "pm list packages -f | grep -Ei 'rokid|yoda|aiui|agent|sprite' || true" }),
            ("Rokid / YodaOS / AIUI running services", new[] { "shell", "sh", "-c", "dumpsys activity services | grep -Ei 'rokid|yoda|aiui|agent|cxr' | head -n 250 || true" }),
            ("Camera service", new[] { "shell", "dumpsys", "media.camera" }),
            ("Audio service", new[] { "shell", "dumpsys", "audio" }),
            ("Network connectivity", new[] { "shell", "dumpsys", "connectivity" })
        };
        var sb = new StringBuilder();
        sb.AppendLine("RGRV101DC / Hi Rokid diagnostic snapshot");
        sb.AppendLine("UTC: " + DateTime.UtcNow.ToString("O"));
        sb.AppendLine("Serial: " + d.Serial);
        foreach (var item in commands)
        {
            var r = await Adb(new[] { "-s", d.Serial }.Concat(item.Args).ToArray());
            sb.AppendLine("\r\n===== " + item.Name + " | exit=" + r.Code + " =====");
            sb.AppendLine(r.Output);
        }
        hiDiagnosticsOutput.Text = sb.ToString();
        WriteLog("[HI ROKID/DIAG] Снимок собран для " + d.Serial);
    }

    void SaveHiDiagnostics()
    {
        if (string.IsNullOrWhiteSpace(hiDiagnosticsOutput.Text)) { MessageBox.Show(this, "Сначала соберите диагностику."); return; }
        using var dialog = new SaveFileDialog { Filter = "Текстовый отчёт (*.txt)|*.txt", FileName = "HiRokid-diagnostics-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt" };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            File.WriteAllText(dialog.FileName, hiDiagnosticsOutput.Text, Encoding.UTF8);
            WriteLog("[HI ROKID/DIAG] Отчёт сохранён: " + dialog.FileName);
        }
    }

    void OpenHiUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, "Не удалось открыть ссылку: " + ex.Message); }
    }
}
