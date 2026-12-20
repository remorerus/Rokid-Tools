using System.Diagnostics;

namespace RGRV101DC;

internal sealed partial class MainForm
{
    void BuildRemoteControlTab()
    {
        var page = new TabPage("Пульт") { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White, Padding = new Padding(8) };
        workspaceTabs.TabPages.Add(page);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = Color.FromArgb(17, 17, 17),
            Padding = new Padding(8)
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        page.Controls.Add(root);

        var heading = new Label
        {
            Text = "Пульт управления очками",
            Dock = DockStyle.Fill,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 15),
            TextAlign = ContentAlignment.MiddleCenter
        };
        root.Controls.Add(heading, 0, 0);

        var padHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(17, 17, 17) };
        root.Controls.Add(padHost, 0, 1);

        // The directional pad is kept square and centered. This prevents wide, flat
        // button strips when the tab is wider than it is tall.
        var center = new TableLayoutPanel
        {
            ColumnCount = 3,
            RowCount = 3,
            Padding = new Padding(12),
            BackColor = Color.FromArgb(17, 17, 17),
            Margin = new Padding(0)
        };
        center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333f));
        center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333f));
        center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.334f));
        center.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333f));
        center.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333f));
        center.RowStyles.Add(new RowStyle(SizeType.Percent, 33.334f));
        padHost.Controls.Add(center);

        AddRemotePadButton(center, "▲", 0, 1, 19, "Вверх");
        AddRemotePadButton(center, "◀", 1, 0, 21, "Влево");
        AddRemotePadButton(center, "OK", 1, 1, 23, "OK", true);
        AddRemotePadButton(center, "▶", 1, 2, 22, "Вправо");
        AddRemotePadButton(center, "▼", 2, 1, 20, "Вниз");

        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(8, 5, 8, 5) };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.Controls.Add(bottom, 0, 2);
        AddRemoteActionButton(bottom, "⌂  Закрыть", 3, 0, true);
        AddRemoteActionButton(bottom, "↶  Назад", 4, 1, false);

        void ResizeRemotePad()
        {
            if (!padHost.IsHandleCreated || padHost.ClientSize.Width <= 0 || padHost.ClientSize.Height <= 0) return;

            // Use one square design surface so every direction button keeps its shape.
            var side = Math.Max(1, Math.Min(padHost.ClientSize.Width, padHost.ClientSize.Height));
            if (center.Width != side || center.Height != side)
                center.Size = new Size(side, side);

            var centeredLocation = new Point(
                (padHost.ClientSize.Width - side) / 2,
                (padHost.ClientSize.Height - side) / 2);
            if (center.Location != centeredLocation)
                center.Location = centeredLocation;

            var factor = Math.Clamp(side / 390f, 0.65f, 1.9f);
            ApplyRemoteControlScale(center, bottom, root, factor);
        }

        padHost.SizeChanged += (_, _) => ResizeRemotePad();
        center.SizeChanged += (_, _) => ResizeRemotePad();
        root.SizeChanged += (_, _) => ResizeRemotePad();
        page.SizeChanged += (_, _) => ResizeRemotePad();
        workspaceTabs.SelectedIndexChanged += (_, _) =>
        {
            if (workspaceTabs.SelectedTab == page) ResizeRemotePad();
        };
        ResizeRemotePad();
    }

    void ApplyRemoteControlScale(TableLayoutPanel center, TableLayoutPanel bottom, TableLayoutPanel root, float factor)
    {
        root.RowStyles[2].Height = Math.Clamp(64f * factor, 50f, 110f);
        center.Padding = new Padding(Math.Max(6, (int)Math.Round(12 * factor)));
        foreach (Control control in bottom.Controls)
        {
            if (control is not Button button) continue;
            button.MinimumSize = new Size(0, (int)Math.Round(40 * factor));
            button.Font = new Font("Segoe UI Semibold", 12f * factor);
            var margin = Math.Max(2, (int)Math.Round(4 * factor));
            button.Margin = new Padding(margin);
        }

        foreach (Control control in center.Controls)
        {
            if (control is not Button button) continue;
            var baseSize = button.AccessibleName == "OK" ? 27f : 29f;
            button.Font = new Font("Segoe UI Semibold", baseSize * factor);
            var margin = Math.Max(2, (int)Math.Round(4 * factor));
            button.Margin = new Padding(margin);
        }
    }

    void AddRemotePadButton(TableLayoutPanel host, string caption, int row, int column, int keyCode, string accessibleName, bool primary = false)
    {
        var b = new Button
        {
            Text = caption,
            Dock = DockStyle.Fill,
            Margin = new Padding(7),
            FlatStyle = FlatStyle.Flat,
            BackColor = primary ? Color.FromArgb(35, 105, 65) : Color.FromArgb(42, 48, 56),
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", primary ? 17 : 25),
            AccessibleName = accessibleName,
            TabStop = false
        };
        b.FlatAppearance.BorderColor = primary ? Color.FromArgb(65, 150, 95) : Color.FromArgb(85, 95, 108);
        b.Click += async (_, _) => await SendRemoteKey(keyCode, accessibleName);
        host.Controls.Add(b, column, row);
    }

    void AddRemoteActionButton(TableLayoutPanel host, string caption, int keyCode, int column, bool home)
    {
        var b = new Button
        {
            Text = caption,
            Dock = DockStyle.Fill,
            Margin = new Padding(5),
            MinimumSize = new Size(0, 64),
            FlatStyle = FlatStyle.Flat,
            BackColor = home ? Color.FromArgb(105, 48, 48) : Color.FromArgb(42, 48, 56),
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 16),
            TabStop = false
        };
        b.FlatAppearance.BorderColor = Color.FromArgb(85, 95, 108);
        b.Click += async (_, _) => await SendRemoteKey(keyCode, home ? "Домой / закрыть текущий экран" : "Назад");
        host.Controls.Add(b, column, 0);
    }

    async Task SendRemoteKey(int keyCode, string description)
    {
        var i = grid.CurrentRow?.Index ?? -1;
        if (i < 0 || i >= devices.Count || devices[i].State != "device")
        {
            status.Text = "Для пульта выберите подключённые очки во вкладке RGRV101DC.";
            return;
        }

        var d = devices[i];
        var result = await Adb("-s", d.Serial, "shell", "input", "keyevent", keyCode.ToString());
        if (result.Code == 0)
        {
            status.Text = "Пульт: " + description;
            WriteLog($"[REMOTE] {description} → {d.Serial} (KEYCODE {keyCode})");
        }
        else
        {
            status.Text = "Не удалось отправить команду пульта.";
            WriteLog($"[REMOTE] Ошибка {description} → {d.Serial}: {result.Output}");
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (scrcpyWindow != IntPtr.Zero && contentAndMirror is { Panel2Collapsed: false })
        {
            var keyCode = keyData switch
            {
                Keys.Up => 19,
                Keys.Down => 20,
                Keys.Left => 21,
                Keys.Right => 22,
                Keys.Enter => 23,
                Keys.Escape or Keys.Back => 4,
                _ => 0
            };
            if (keyCode != 0)
            {
                _ = SendRemoteKey(keyCode, keyCode switch
                {
                    19 => "Вверх",
                    20 => "Вниз",
                    21 => "Влево",
                    22 => "Вправо",
                    23 => "OK",
                    _ => "Назад"
                });
                return true;
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
