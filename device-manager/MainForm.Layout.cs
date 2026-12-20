namespace RGRV101DC;

internal sealed partial class MainForm
{
    void BuildUiRedesigned()
    {
        Text = "RGRV101DC — Rokid Control Center";
        Width = 1500; Height = 940; MinimumSize = new Size(1120, 780);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(10, 10, 10); ForeColor = Color.White;
        Font = new Font("Segoe UI", 9F);

        shellTabs.Dock = DockStyle.Fill;
        shellTabs.Appearance = TabAppearance.Normal;
        shellTabs.SizeMode = TabSizeMode.Fixed;
        shellTabs.ItemSize = new Size(150, 28);
        hiRokidPage = new TabPage("Hi Rokid") { BackColor = Color.FromArgb(10, 10, 10), ForeColor = Color.White };
        var managerPage = new TabPage("RGRV101DC") { BackColor = Color.FromArgb(10, 10, 10), ForeColor = Color.White };
        shellTabs.TabPages.Add(managerPage);
        shellTabs.TabPages.Add(hiRokidPage);
        Controls.Add(shellTabs);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(9), ColumnCount = 1, RowCount = 5, BackColor = BackColor };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 43));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 122));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
        managerPage.Controls.Add(root);

        var header = new Panel { Dock = DockStyle.Fill, BackColor = BackColor };
        header.Controls.Add(new Label { Text = "RGRV101DC", Font = new Font("Segoe UI Semibold", 17), AutoSize = true, ForeColor = Color.White, Location = new Point(0, 3) });
        header.Controls.Add(new Label { Text = "ROKID CONTROL CENTER  •  ADB  •  scrcpy  •  APK  •  диагностика", AutoSize = true, ForeColor = Color.Silver, Location = new Point(165, 14) });
        var openHiRokid = new Button { Text = "HI ROKID", Width = 105, Height = 30, Anchor = AnchorStyles.Top | AnchorStyles.Right, Location = new Point(Width - 160, 4), FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(30, 65, 95), ForeColor = Color.White };
        openHiRokid.Click += (_, _) => shellTabs.SelectedTab = hiRokidPage;
        header.Controls.Add(openHiRokid);
        root.Controls.Add(header, 0, 0);

        var menu = new MenuStrip { Dock = DockStyle.Fill, BackColor = Color.FromArgb(24, 24, 24), ForeColor = Color.White, Padding = new Padding(4, 2, 0, 2) };
        var fileMenu = new ToolStripMenuItem("Файл");
        fileMenu.DropDownItems.Add("Экспорт журнала TXT", null, (_, _) => ExportText());
        fileMenu.DropDownItems.Add("Экспорт диагностики JSON", null, (_, _) => ExportJson());
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add("Выход", null, (_, _) => Close());
        var viewMenu = new ToolStripMenuItem("Вид");
        viewMenu.DropDownItems.Add("Открыть экран", null, (_, _) => StartScrcpy());
        viewMenu.DropDownItems.Add("Открепить экран", null, (_, _) => DetachScrcpy());
        viewMenu.DropDownItems.Add("Закрепить экран", null, (_, _) => AttachScrcpy());
        viewMenu.DropDownItems.Add("Закрыть экран", null, (_, _) => StopScrcpy(true));
        var toolsMenu = new ToolStripMenuItem("Инструменты");
        toolsMenu.DropDownItems.Add("Быстрые команды", null, (_, _) => ShowQuickCommands());
        toolsMenu.DropDownItems.Add("PowerShell", null, (_, _) => OpenPowerShell());
        toolsMenu.DropDownItems.Add("Путь PowerShell", null, (_, _) => ChoosePowerShellDirectory());
        var settingsMenu = new ToolStripMenuItem("Настройки");
        settingsMenu.DropDownItems.Add("Системные настройки очков", null, async (_, _) => await RunQuickCommand("Системные настройки", "android.settings.SETTINGS"));
        var helpMenu = new ToolStripMenuItem("Справка");
        helpMenu.DropDownItems.Add("О RGRV101DC", null, (_, _) => MessageBox.Show(this, "RGRV101DC — Rokid Control Center", "О программе"));
        menu.Items.AddRange(new ToolStripItem[] { fileMenu, viewMenu, toolsMenu, settingsMenu, helpMenu });
        root.Controls.Add(menu, 0, 1);

        var deviceArea = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.FromArgb(16, 16, 16), Padding = new Padding(0, 3, 0, 3) };
        deviceArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 72));
        deviceArea.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        var connectedPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(5, 0, 5, 0), BackColor = Color.FromArgb(16, 16, 16) };
        connectedPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        connectedPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        connectedPanel.Controls.Add(new Label { Text = "ПОДКЛЮЧЁННЫЕ УСТРОЙСТВА  ·  выберите ADB target", Dock = DockStyle.Fill, ForeColor = Color.Gainsboro, Font = new Font("Segoe UI Semibold", 8.5F), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        grid.Dock = DockStyle.Fill; grid.BackgroundColor = Color.FromArgb(14, 14, 14);
        grid.BorderStyle = BorderStyle.FixedSingle; grid.GridColor = Color.FromArgb(55, 55, 55);
        grid.EnableHeadersVisualStyles = false; grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(35, 35, 35);
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White; grid.DefaultCellStyle.BackColor = Color.FromArgb(18, 18, 18);
        grid.DefaultCellStyle.ForeColor = Color.White; grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(35, 75, 105);
        grid.DefaultCellStyle.SelectionForeColor = Color.White; grid.RowHeadersVisible = false;
        grid.AllowUserToAddRows = false; grid.ReadOnly = true; grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        foreach (var c in new[] { "Устройство", "Состояние", "Подключение" }) grid.Columns.Add(c, c);
        connectedPanel.Controls.Add(grid, 0, 1);
        var savedPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(5, 0, 5, 0), BackColor = Color.FromArgb(16, 16, 16) };
        savedPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        savedPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        savedPanel.Controls.Add(new Label { Text = "СОХРАНЁННЫЕ ПРОФИЛИ", Dock = DockStyle.Fill, ForeColor = Color.Gainsboro, Font = new Font("Segoe UI Semibold", 8.5F), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        savedList.Dock = DockStyle.Fill; savedList.BackColor = Color.FromArgb(18, 18, 18);
        savedList.ForeColor = Color.White; savedList.BorderStyle = BorderStyle.FixedSingle;
        savedPanel.Controls.Add(savedList, 0, 1);
        deviceArea.Controls.Add(connectedPanel, 0, 0);
        deviceArea.Controls.Add(savedPanel, 1, 0);
        root.Controls.Add(deviceArea, 0, 2);

        contentAndMirror = new SplitContainer
        {
            Dock = DockStyle.Fill, Orientation = Orientation.Vertical, SplitterWidth = 7,
            // Min sizes are applied only after the SplitContainer has a real layout size.
            Panel2Collapsed = true,
            BackColor = Color.FromArgb(55, 55, 55)
        };
        root.Controls.Add(contentAndMirror, 0, 3);

        var leftRoot = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(0), BackColor = BackColor };
        // The splitter adjusts the command area against the full workspace tab area.
        // The RGRV101DC console remains a separate fixed-height row below.
        leftRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        leftRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        contentAndMirror.Panel1.Controls.Add(leftRoot);

        // All tab-free tools occupy the left workspace. The remote control is
        // deliberately kept out of this column and docked immediately beside scrcpy.
        var remoteHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(17, 17, 17) };
        var directAccessScroll = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.FromArgb(12, 12, 12),
            Padding = new Padding(3)
        };
        leftRoot.Controls.Add(directAccessScroll, 0, 0);

        var directStack = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = directAccessScroll.BackColor,
            Padding = new Padding(4),
            Margin = Padding.Empty
        };
        directAccessScroll.Controls.Add(directStack);

        void FitDirectSections()
        {
            var width = Math.Max(480, directAccessScroll.ClientSize.Width - 24);
            directStack.Width = width;
            foreach (Control item in directStack.Controls)
                item.Width = Math.Max(440, width - 12);
        }
        directAccessScroll.SizeChanged += (_, _) => FitDirectSections();

        Panel CreateDirectSection(string caption, int height)
        {
            var section = new Panel
            {
                Height = height,
                MinimumSize = new Size(0, 105),
                Width = Math.Max(440, directAccessScroll.ClientSize.Width - 24),
                BackColor = Color.FromArgb(20, 20, 20),
                Margin = new Padding(3, 3, 3, 7),
                Padding = new Padding(5)
            };
            var body = new Panel { Dock = DockStyle.Fill, BackColor = section.BackColor, Padding = new Padding(2, 3, 2, 2) };
            var heading = new Label
            {
                Text = caption,
                Dock = DockStyle.Top,
                Height = 30,
                ForeColor = Color.FromArgb(135, 195, 230),
                Font = new Font("Segoe UI Semibold", 10F),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(5, 0, 0, 0)
            };

            // Each former tab section has its own draggable bottom edge.
            // Drag vertically to give that section more or less working height.
            var resizeGrip = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 10,
                BackColor = Color.FromArgb(48, 58, 68),
                Cursor = Cursors.SizeNS
            };
            var gripHint = new Label
            {
                Text = "━━━━━━━━  РАСТЯНУТЬ ПО ВЫСОТЕ  ━━━━━━━━",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(145, 160, 175),
                Font = new Font("Segoe UI", 6.5F),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.SizeNS
            };
            resizeGrip.Controls.Add(gripHint);

            var dragging = false;
            var dragStartY = 0;
            var dragStartHeight = 0;
            void BeginSectionResize(object? sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                dragging = true;
                dragStartY = Cursor.Position.Y;
                dragStartHeight = section.Height;
                resizeGrip.Capture = true;
            }
            void ContinueSectionResize(object? sender, MouseEventArgs e)
            {
                if (!dragging || (Control.MouseButtons & MouseButtons.Left) == 0) return;
                var delta = Cursor.Position.Y - dragStartY;
                section.Height = Math.Clamp(dragStartHeight + delta, section.MinimumSize.Height, 1400);
            }
            void EndSectionResize(object? sender, MouseEventArgs e)
            {
                dragging = false;
                resizeGrip.Capture = false;
            }
            resizeGrip.MouseDown += BeginSectionResize;
            resizeGrip.MouseMove += ContinueSectionResize;
            resizeGrip.MouseUp += EndSectionResize;
            gripHint.MouseDown += BeginSectionResize;
            gripHint.MouseMove += ContinueSectionResize;
            gripHint.MouseUp += EndSectionResize;

            section.Controls.Add(body);
            section.Controls.Add(resizeGrip);
            section.Controls.Add(heading);
            directStack.Controls.Add(section);
            return body;
        }

        void MovePageContents(TabPage page, Control host)
        {
            foreach (Control child in page.Controls.Cast<Control>().ToArray())
            {
                page.Controls.Remove(child);
                host.Controls.Add(child);
            }
            workspaceTabs.TabPages.Remove(page);
            page.Dispose();
        }

        var commandGroups = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Color.FromArgb(20, 20, 20),
            Padding = new Padding(0, 2, 0, 5)
        };
        for (var i = 0; i < 5; i++) commandGroups.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

        Panel MakeGroup(string title, Color accent)
        {
            var card = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(20, 20, 20), Padding = new Padding(7), Margin = new Padding(3) };
            var groupLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, BackColor = card.BackColor, Padding = new Padding(0) };
            groupLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            groupLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            groupLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
            for (var row = 1; row < 4; row++) groupLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            groupLayout.Controls.Add(new Label { Text = title, Dock = DockStyle.Fill, ForeColor = accent, Font = new Font("Segoe UI Semibold", 9F), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            groupLayout.SetColumnSpan(groupLayout.GetControlFromPosition(0, 0)!, 2);
            card.Controls.Add(groupLayout);
            commandGroups.Controls.Add(card);
            return card;
        }
        TableLayoutPanel GroupLayout(Panel card) => card.Controls.OfType<TableLayoutPanel>().First();
        void GroupButton(Panel card, string caption, Action action)
        {
            var layout = GroupLayout(card);
            var index = layout.Controls.Count - 1;
            var row = 1 + index / 2;
            var column = index % 2;
            var b = new Button { Text = caption, Dock = DockStyle.Fill, AutoSize = false, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(38, 38, 38), ForeColor = Color.White, Font = new Font("Segoe UI", 8F), Margin = new Padding(2), Padding = new Padding(2), UseVisualStyleBackColor = false };
            b.FlatAppearance.BorderColor = Color.FromArgb(68, 68, 68);
            b.Click += (_, _) => action();
            layout.Controls.Add(b, column, row);
        }

        var logs = MakeGroup("LOGCAT / ЖУРНАЛЫ", Color.FromArgb(105, 190, 235));
        GroupButton(logs, "Запустить Logcat", StartLogcat);
        GroupButton(logs, "Остановить Logcat", () => StopLogcat(true));
        GroupButton(logs, "Сохранить TXT", ExportText);
        GroupButton(logs, "Экспорт JSON", ExportJson);
        GroupButton(logs, "Выделить журнал", SelectAllLog);
        GroupButton(logs, "Копировать журнал", CopyLog);

        var connections = MakeGroup("СОЕДИНЕНИЯ", Color.FromArgb(100, 205, 155));
        GroupButton(connections, "Обновить устройства", async () => await RefreshDevices());
        GroupButton(connections, "Новое сопряжение", PairNew);
        GroupButton(connections, "Подключить сохранённое", async () => await ConnectSaved());
        GroupButton(connections, "Забыть профиль", Forget);
        GroupButton(connections, "Сохранить выбранное", SaveCurrent);

        var quick = MakeGroup("БЫСТРЫЕ / НАСТРОЙКИ", Color.FromArgb(230, 190, 105));
        GroupButton(quick, "Быстрые команды", ShowQuickCommands);
        GroupButton(quick, "Системные настройки", async () => await RunQuickCommand("Системные настройки", "android.settings.SETTINGS"));

        var power = MakeGroup("POWERSHELL / ADB", Color.FromArgb(190, 155, 230));
        GroupButton(power, "Команды PowerShell", OpenPowerShell);
        GroupButton(power, "Путь PowerShell", ChoosePowerShellDirectory);
        GroupButton(power, "Выключить очки (ADB)", async () => await RunDevicePowerCommand(true));
        GroupButton(power, "Перезагрузить очки (ADB)", async () => await RunDevicePowerCommand(false));

        var screen = MakeGroup("ЭКРАН", Color.FromArgb(235, 145, 125));
        GroupButton(screen, "Открыть экран", StartScrcpy);
        GroupButton(screen, "Закрыть экран", () => StopScrcpy(true));
        GroupButton(screen, "Открепить экран", DetachScrcpy);
        GroupButton(screen, "Закрепить экран", AttachScrcpy);

        // Build the existing feature modules once, then move their actual controls
        // into one scrollable surface. Their command handlers and data grids stay intact.
        workspaceTabs.Dock = DockStyle.Fill;
        workspaceTabs.Appearance = TabAppearance.Normal;
        workspaceTabs.SizeMode = TabSizeMode.Normal;
        BuildRemoteControlTab();
        BuildControlsTab();
        BuildFilesTab();
        BuildAppsTab();
        BuildAiuiTab();
        BuildDiagnosticsTab();

        var remotePage = workspaceTabs.TabPages.Cast<TabPage>().First(p => p.Text == "Пульт");
        MovePageContents(remotePage, remoteHost);

        var quickSection = CreateDirectSection("БЫСТРЫЕ ДЕЙСТВИЯ", 250);
        quickSection.Controls.Add(commandGroups);

        var controlsPage = workspaceTabs.TabPages.Cast<TabPage>().First(p => p.Text == "Управление");
        MovePageContents(controlsPage, CreateDirectSection("УПРАВЛЕНИЕ УСТРОЙСТВОМ", 215));

        var filesPage = workspaceTabs.TabPages.Cast<TabPage>().First(p => p.Text == "Файлы");
        MovePageContents(filesPage, CreateDirectSection("ФАЙЛЫ НА ОЧКАХ", 455));

        var appsPage = workspaceTabs.TabPages.Cast<TabPage>().First(p => p.Text == "Приложения");
        MovePageContents(appsPage, CreateDirectSection("ПРИЛОЖЕНИЯ / APK", 455));

        var aiuiPage = workspaceTabs.TabPages.Cast<TabPage>().First(p => p.Text == "AIUI-агенты");
        MovePageContents(aiuiPage, CreateDirectSection("AIUI / AIX-АГЕНТЫ", 500));

        var diagnosticsPage = workspaceTabs.TabPages.Cast<TabPage>().First(p => p.Text == "Диагностика");
        MovePageContents(diagnosticsPage, CreateDirectSection("ДИАГНОСТИКА", 180));

        FitDirectSections();
        BuildHiRokidWorkspace(hiRokidPage);
        // Рабочая область scrcpy — только изображение экрана, без видимой консоли.
        var screenFrame = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(20, 20, 20), Padding = new Padding(1) };
        var screenHeader = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.FromArgb(32, 32, 32) };
        screenHeader.Controls.Add(new Label { Text = "ЭКРАН ОЧКОВ  •  scrcpy", Dock = DockStyle.Fill, ForeColor = Color.Gainsboro, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(9, 0, 0, 0) });
        var detachScreen = new Button { Text = "Открепить", Dock = DockStyle.Right, Width = 105, FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(45, 45, 45), ForeColor = Color.White };
        detachScreen.FlatAppearance.BorderColor = Color.FromArgb(75, 75, 75);
        detachScreen.Click += (_, _) => DetachScrcpy();
        screenHeader.Controls.Add(detachScreen);
        screenFrame.Controls.Add(screenHost);
        screenFrame.Controls.Add(screenHeader);
        screenHost.Dock = DockStyle.Fill;
        screenHost.BackColor = Color.Black;

        // Right-side dock: remote control sits directly beside the glasses display.
        // The control panel is on the left of scrcpy so it is the closest control
        // surface to the main workspace while remaining adjacent to the live screen.
        var screenAndRemote = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 7,
            BackColor = Color.FromArgb(55, 55, 55)
        };
        contentAndMirror.Panel2.Controls.Add(screenAndRemote);
        screenAndRemote.Panel1.Controls.Add(remoteHost);
        screenAndRemote.Panel2.Controls.Add(screenFrame);
        SetInitialSplitterDistance(screenAndRemote, 280, 220, 300);
        SetInitialSplitterDistance(contentAndMirror, 900, 650, 520);
        // Нижняя консоль RGRV101DC находится под левой рабочей областью.
        // Правая панель scrcpy остаётся продолжением всей левой колонки и занимает ту же полную высоту.
        var consolePanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            BackColor = Color.FromArgb(16, 16, 16), Padding = new Padding(0, 4, 0, 0)
        };
        consolePanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        consolePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        consolePanel.Controls.Add(new Label
        {
            Text = "КОНСОЛЬ RGRV101DC  •  ЖУРНАЛ РАБОТЫ",
            Dock = DockStyle.Fill, ForeColor = Color.Gainsboro,
            Font = new Font("Segoe UI Semibold", 8.5F),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(7, 0, 0, 0)
        }, 0, 0);
        log.Multiline = true; log.ReadOnly = true; log.ScrollBars = ScrollBars.Vertical;
        log.Dock = DockStyle.Fill; log.Visible = true;
        log.BackColor = Color.FromArgb(12, 12, 12); log.ForeColor = Color.Gainsboro;
        log.BorderStyle = BorderStyle.FixedSingle; log.Font = new Font("Consolas", 8.5F);
        log.WordWrap = false;
        consolePanel.Controls.Add(log, 0, 1);
        leftRoot.Controls.Add(consolePanel, 0, 1);
        shellTabs.SelectedTab = managerPage;

        status.Dock = DockStyle.Fill; status.ForeColor = Color.Silver; status.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(status, 0, 4);

        RefreshSaved();
        WriteLog(File.Exists(adb) ? "ADB найден: " + adb : "ADB не найден. Ожидается platform-tools рядом с программой.");
        WriteLog("Профили устройств хранятся локально в " + dataDir);
        WriteLog("Консоль RGRV101DC отображается внизу левой рабочей области; scrcpy открывается справа как её продолжение.");
        WriteLog("Верхний список показывает подключённые устройства; все ADB-действия используют выбранную строку.");
    }
}
