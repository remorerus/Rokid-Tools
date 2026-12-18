using System.Diagnostics;

namespace RGRV101DC;

internal sealed partial class MainForm
{
    void BuildRemoteControlTab()
    {
        var page = new TabPage("Пульт") { BackColor = Color.FromArgb(17, 17, 17), ForeColor = Color.White, Padding = new Padding(12) };
        workspaceTabs.TabPages.Add(page);

        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.FromArgb(17, 17, 17), Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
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

        var scaleBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.FromArgb(17, 17, 17),
            Padding = new Padding(8, 3, 8, 0),
            Anchor = AnchorStyles.None
        };
        var scaleCaption = new Label
        {
            Text = "Размер кнопок:",
            AutoSize = true,
            ForeColor = Color.Gainsboro,
            Font = new Font("Segoe UI", 9.5f),
            Margin = new Padding(0, 7, 8, 0)
        };
        var scaleValue = new Label
        {
            Text = remoteControlScalePercent + "%",
            AutoSize = true,
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9.5f),
            Margin = new Padding(8, 7, 0, 0),
            MinimumSize = new Size(42, 20)
        };
        var scale = new TrackBar
        {
            Minimum = 100,
            Maximum = 160,
            Value = Math.Clamp(remoteControlScalePercent, 100, 160),
            TickFrequency = 10,
            SmallChange = 5,
            LargeChange = 10,
            Width = 250,
            Height = 34,
            AutoSize = false,
            Margin = new Padding(0, 0, 0, 0)
        };
        scaleBar.Controls.Add(scaleCaption);
        scaleBar.Controls.Add(scale);
        scaleBar.Controls.Add(scaleValue);
        root.Controls.Add(scaleBar, 0, 1);

        var center = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 3,
            Padding = new Padding(12),
            BackColor = Color.FromArgb(17, 17, 17)
        };
        for (var i = 0; i < 3; i++)
        {
            center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333f));
            center.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333f));
        }
        root.Controls.Add(center, 0, 2);

        AddRemotePadButton(center, "▲", 0, 1, 19, "Вверх");
        AddRemotePadButton(center, "◀", 1, 0, 21, "Влево");
        AddRemotePadButton(center, "OK", 1, 1, 23, "OK", true);
        AddRemotePadButton(center, "▶", 1, 2, 22, "Вправо");
        AddRemotePadButton(center, "▼", 2, 1, 20, "Вниз");

        var bottom = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(8, 5, 8, 5) };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        root.Controls.Add(bottom, 0, 3);
        AddRemoteActionButton(bottom, "⌂  Закрыть", 3, 0, true);
        AddRemoteActionButton(bottom, "↶  Назад", 4, 1, false);

        scale.ValueChanged += (_, _) =>
        {
            remoteControlScalePercent = scale.Value;
            scaleValue.Text = remoteControlScalePercent + "%";
            ApplyRemoteControlScale(root, bottom);
            try { SaveAppSettings(); }
            catch (Exception ex) { WriteLog("[Пульт] Не удалось сохранить масштаб: " + ex.Message); }
        };
        ApplyRemoteControlScale(root, bottom);
    }

    void ApplyRemoteControlScale(TableLayoutPanel root, TableLayoutPanel bottom)
    {
        var factor = remoteControlScalePercent / 100f;
        root.RowStyles[3].Height = 88f * factor;
        foreach (Control control in bottom.Controls)
        {
            if (control is not Button button) continue;
            button.MinimumSize = new Size(0, (int)Math.Round(64 * factor));
            button.Font = new Font("Segoe UI Semibold", 16f * factor);
            button.Margin = new Padding((int)Math.Round(5 * factor));
        }

        var center = root.GetControlFromPosition(0, 2) as TableLayoutPanel;
        if (center == null) return;
        foreach (Control control in center.Controls)
        {
            if (control is not Button button) continue;
            var baseSize = button.AccessibleName == "OK" ? 17f : button.AccessibleName switch
            {
                "Вверх" => 19f,
                "Вниз" => 20f,
                "Влево" => 21f,
                "Вправо" => 22f,
                _ => 20f
            };
            button.Font = new Font("Segoe UI Semibold", baseSize * factor);
            var margin = (int)Math.Round(7 * factor);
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
