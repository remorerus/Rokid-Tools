using System.Reflection;
using System.Runtime.Loader;
using System.Text.Json;
using System.IO.Compression;
using RGRV101DC.WidgetSdk;

namespace RGRV101DC;

internal sealed partial class MainForm
{
    readonly ListBox hiWidgetsList = new();
    readonly FlowLayoutPanel hiWidgetViewHost = new() { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8) };
    readonly Label hiWidgetsStatus = new();
    readonly List<LoadedHiWidget> loadedHiWidgets = new();
    readonly string hiWidgetsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "RGRV101DC", "HiRokid", "Widgets");

    sealed record HiWidgetManifest(string Id, string Name, string Version, string Description, string EntryAssembly, string EntryType);
    sealed record LoadedHiWidget(HiWidgetManifest Manifest, string Directory, IHiRokidWidget Instance, AssemblyLoadContext LoadContext);

    void BuildHiWidgetsPage(TabPage page)
    {
        page.Padding = new Padding(8);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(17, 17, 17), ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        page.Controls.Add(root);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, BackColor = root.BackColor };
        HiButton(actions, "Установить виджет (.zip)", InstallHiWidgetPackage);
        HiButton(actions, "Обновить список", RefreshHiWidgets);
        HiButton(actions, "Добавить выбранный на панель", OpenSelectedHiWidget);
        HiButton(actions, "Очистить панель", CloseHiWidget);
        HiButton(actions, "Удалить выбранный", UninstallSelectedHiWidget);
        root.Controls.Add(actions, 0, 0);

        hiWidgetsList.Dock = DockStyle.Fill;
        hiWidgetsList.BackColor = Color.FromArgb(5, 5, 5);
        hiWidgetsList.ForeColor = Color.Gainsboro;
        hiWidgetsList.BorderStyle = BorderStyle.FixedSingle;
        hiWidgetsList.SelectedIndexChanged += (_, _) => ShowHiWidgetDetails();

        hiWidgetViewHost.BackColor = Color.FromArgb(10, 10, 10);
        var widgetsSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterWidth = 7,
            Panel1MinSize = 150,
            Panel2MinSize = 240,
            SplitterDistance = 300,
            BackColor = Color.FromArgb(55, 55, 55)
        };
        widgetsSplit.Panel1.Controls.Add(hiWidgetsList);
        widgetsSplit.Panel2.Controls.Add(hiWidgetViewHost);
        root.Controls.Add(widgetsSplit, 0, 1);

        hiWidgetsStatus.Dock = DockStyle.Fill;
        hiWidgetsStatus.ForeColor = Color.Silver;
        hiWidgetsStatus.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(hiWidgetsStatus, 0, 2);
        root.SetColumnSpan(hiWidgetsStatus, 2);
        RefreshHiWidgets();
    }

    void RefreshHiWidgets()
    {
        CloseHiWidget();
        foreach (var loaded in loadedHiWidgets)
            try { loaded.LoadContext.Unload(); } catch { }
        loadedHiWidgets.Clear();
        hiWidgetsList.Items.Clear();
        Directory.CreateDirectory(hiWidgetsDirectory);

        foreach (var folder in Directory.GetDirectories(hiWidgetsDirectory))
        {
            var manifestPath = Path.Combine(folder, "widget.json");
            if (!File.Exists(manifestPath)) continue;
            try
            {
                var manifest = JsonSerializer.Deserialize<HiWidgetManifest>(File.ReadAllText(manifestPath), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                if (manifest == null || !IsSafeWidgetId(manifest.Id) ||
                    string.IsNullOrWhiteSpace(manifest.EntryAssembly) || Path.GetFileName(manifest.EntryAssembly) != manifest.EntryAssembly)
                    continue;
                var assemblyPath = Path.Combine(folder, manifest.EntryAssembly);
                if (!File.Exists(assemblyPath)) continue;
                var context = new HiWidgetLoadContext(assemblyPath);
                var assembly = context.LoadFromAssemblyPath(assemblyPath);
                var type = assembly.GetType(manifest.EntryType, throwOnError: true, ignoreCase: false)!;
                if (!typeof(IHiRokidWidget).IsAssignableFrom(type) ||
                    Activator.CreateInstance(type) is not IHiRokidWidget instance)
                {
                    context.Unload();
                    continue;
                }
                loadedHiWidgets.Add(new LoadedHiWidget(manifest, folder, instance, context));
                hiWidgetsList.Items.Add($"{manifest.Name} · {manifest.Version} [{manifest.Id}]");
            }
            catch (Exception ex)
            {
                WriteLog("[HI ROKID/WIDGET] Не удалось загрузить " + folder + ": " + ex.Message);
            }
        }
        hiWidgetsStatus.Text = $"Найдено Windows-виджетов: {loadedHiWidgets.Count}. Каталог: {hiWidgetsDirectory}";
        WriteLog("[HI ROKID/WIDGET] Список расширений обновлён: " + loadedHiWidgets.Count);
    }

    void ShowHiWidgetDetails()
    {
        var index = hiWidgetsList.SelectedIndex;
        if (index < 0 || index >= loadedHiWidgets.Count) return;
        var item = loadedHiWidgets[index].Manifest;
        hiWidgetsStatus.Text = $"{item.Name} · {item.Version} · {item.Id} — {item.Description}";
    }

    void OpenSelectedHiWidget()
    {
        var index = hiWidgetsList.SelectedIndex;
        if (index < 0 || index >= loadedHiWidgets.Count)
        {
            MessageBox.Show(this, "Выберите виджет в списке.");
            return;
        }
        var loaded = loadedHiWidgets[index];
        if (hiWidgetViewHost.Controls.Cast<Control>().Any(card => Equals(card.Tag, loaded.Manifest.Id)))
        {
            hiWidgetsStatus.Text = "Уже добавлен на панель: " + loaded.Manifest.Name;
            return;
        }
        try
        {
            var serial = (hiDeviceSelector.SelectedItem as Device)?.Serial;
            var context = new HiRokidWidgetContext(serial, loaded.Directory, RunHiWidgetAdbAsync,
                message => WriteLog("[HI ROKID/WIDGET/" + loaded.Manifest.Id + "] " + message));
            var view = loaded.Instance.CreateView(context);
            if (view == null) throw new InvalidOperationException("Виджет вернул пустое представление.");

            var card = new Panel
            {
                Width = 360, Height = 270, Margin = new Padding(8), Padding = new Padding(8),
                BackColor = Color.FromArgb(24, 24, 24), BorderStyle = BorderStyle.FixedSingle, Tag = loaded.Manifest.Id
            };
            var header = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = card.BackColor };
            var caption = new Label
            {
                Text = loaded.Manifest.Name + " · " + loaded.Manifest.Version,
                Dock = DockStyle.Fill, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft
            };
            var close = new Button
            {
                Text = "×", Dock = DockStyle.Right, Width = 34, FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(45, 45, 45), ForeColor = Color.White
            };
            close.Click += (_, _) => { hiWidgetViewHost.Controls.Remove(card); card.Dispose(); };
            header.Controls.Add(caption);
            header.Controls.Add(close);
            var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0), BackColor = card.BackColor };
            view.Dock = DockStyle.Fill;
            body.Controls.Add(view);
            card.Controls.Add(body);
            card.Controls.Add(header);
            hiWidgetViewHost.Controls.Add(card);
            hiWidgetsStatus.Text = "На панели: " + hiWidgetViewHost.Controls.Count + " виджет(ов). Добавлен: " + loaded.Manifest.Name;
            WriteLog("[HI ROKID/WIDGET] Добавлен на панель " + loaded.Manifest.Id);
        }
        catch (Exception ex)
        {
            hiWidgetsStatus.Text = "Ошибка запуска: " + ex.Message;
            WriteLog("[HI ROKID/WIDGET] Ошибка запуска " + loaded.Manifest.Id + ": " + ex);
            MessageBox.Show(this, ex.Message, "Ошибка виджета", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void UninstallSelectedHiWidget()
    {
        var index = hiWidgetsList.SelectedIndex;
        if (index < 0 || index >= loadedHiWidgets.Count)
        {
            MessageBox.Show(this, "Выберите установленный виджет.");
            return;
        }
        var loaded = loadedHiWidgets[index];
        if (MessageBox.Show(this, "Удалить виджет " + loaded.Manifest.Name + " и его файлы с этого компьютера?",
            "Удаление Windows-виджета", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        foreach (Control card in hiWidgetViewHost.Controls.Cast<Control>().Where(x => Equals(x.Tag, loaded.Manifest.Id)).ToArray())
        {
            hiWidgetViewHost.Controls.Remove(card);
            card.Dispose();
        }
        loadedHiWidgets.RemoveAt(index);
        hiWidgetsList.Items.RemoveAt(index);
        try
        {
            loaded.LoadContext.Unload();
            Directory.Delete(loaded.Directory, recursive: true);
            hiWidgetsStatus.Text = "Виджет удалён: " + loaded.Manifest.Name;
            WriteLog("[HI ROKID/WIDGET] Удалён " + loaded.Manifest.Id);
        }
        catch (Exception ex)
        {
            hiWidgetsStatus.Text = "Виджет снят с панели, но файлы удалить не удалось: " + ex.Message;
            WriteLog("[HI ROKID/WIDGET] Ошибка удаления " + loaded.Manifest.Id + ": " + ex);
            MessageBox.Show(this, "Виджет больше не отображается в списке. Не удалось удалить его каталог:\r\n" +
                loaded.Directory + "\r\n" + ex.Message, "Удаление не завершено", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    void CloseHiWidget()
    {
        foreach (Control control in hiWidgetViewHost.Controls.Cast<Control>().ToArray())
        {
            hiWidgetViewHost.Controls.Remove(control);
            control.Dispose();
        }
    }

    async Task<HiRokidCommandResult> RunHiWidgetAdbAsync(string[] arguments, CancellationToken cancellationToken)
    {
        var selected = hiDeviceSelector.SelectedItem as Device;
        if (selected == null || selected.State != "device")
            return new HiRokidCommandResult(-10, "No authorized glasses selected in Hi Rokid workspace.");
        var result = await Adb(new[] { "-s", selected.Serial }.Concat(arguments).ToArray());
        cancellationToken.ThrowIfCancellationRequested();
        return new HiRokidCommandResult(result.Code, result.Output);
    }

    void InstallHiWidgetPackage()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = "RGRV101DC widget package (*.zip)|*.zip",
            Title = "Установить Windows-виджет"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if (MessageBox.Show(this,
            "Виджеты — это исполняемые .NET-модули. Они работают с правами текущего пользователя Windows и не изолированы песочницей. Устанавливайте только доверенные пакеты. Продолжить?",
            "Безопасность виджетов", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        var staging = Path.Combine(Path.GetTempPath(), "rgrv-widget-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(staging);
            using (var archive = ZipFile.OpenRead(dialog.FileName))
            {
                if (archive.Entries.Count > 1000 || archive.Entries.Sum(entry => entry.Length) > 100L * 1024 * 1024)
                    throw new InvalidDataException("Архив превышает лимит: 1000 файлов или 100 МБ распакованных данных.");
                foreach (var entry in archive.Entries)
                {
                    var destination = Path.GetFullPath(Path.Combine(staging, entry.FullName));
                    var prefix = Path.GetFullPath(staging) + Path.DirectorySeparatorChar;
                    if (!destination.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidDataException("Архив содержит недопустимый путь.");
                    if (entry.FullName.EndsWith("/", StringComparison.Ordinal) || entry.FullName.EndsWith("\\", StringComparison.Ordinal))
                    {
                        Directory.CreateDirectory(destination);
                        continue;
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    entry.ExtractToFile(destination, overwrite: true);
                }
            }

            var manifestPath = Path.Combine(staging, "widget.json");
            if (!File.Exists(manifestPath)) throw new InvalidDataException("В корне ZIP отсутствует widget.json.");
            var manifest = JsonSerializer.Deserialize<HiWidgetManifest>(File.ReadAllText(manifestPath))
                ?? throw new InvalidDataException("widget.json пуст или повреждён.");
            if (!IsSafeWidgetId(manifest.Id) || string.IsNullOrWhiteSpace(manifest.Name) ||
                string.IsNullOrWhiteSpace(manifest.EntryAssembly) ||
                Path.GetFileName(manifest.EntryAssembly) != manifest.EntryAssembly ||
                string.IsNullOrWhiteSpace(manifest.EntryType))
                throw new InvalidDataException("В widget.json неверные обязательные поля.");
            if (!File.Exists(Path.Combine(staging, manifest.EntryAssembly)))
                throw new FileNotFoundException("DLL из EntryAssembly не найдена в ZIP.");

            Directory.CreateDirectory(hiWidgetsDirectory);
            var target = Path.Combine(hiWidgetsDirectory, manifest.Id);
            if (Directory.Exists(target))
            {
                if (MessageBox.Show(this, "Виджет с таким ID уже установлен. Заменить его?", "Обновление виджета",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                CloseHiWidget();
                foreach (var loaded in loadedHiWidgets.Where(x => x.Manifest.Id == manifest.Id).ToArray())
                {
                    loadedHiWidgets.Remove(loaded);
                    try { loaded.LoadContext.Unload(); } catch { }
                }
                Directory.Delete(target, recursive: true);
            }
            Directory.Move(staging, target);
            RefreshHiWidgets();
            hiWidgetsStatus.Text = "Установлен виджет: " + manifest.Name;
            WriteLog("[HI ROKID/WIDGET] Установлен пакет " + manifest.Id);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Не удалось установить виджет", MessageBoxButtons.OK, MessageBoxIcon.Error);
            WriteLog("[HI ROKID/WIDGET] Ошибка установки: " + ex);
        }
        finally
        {
            try { if (Directory.Exists(staging)) Directory.Delete(staging, true); } catch { }
        }
    }

    static bool IsSafeWidgetId(string id)
        => !string.IsNullOrWhiteSpace(id) && id.Length <= 100 &&
           id.All(ch => char.IsLetterOrDigit(ch) || ch is '.' or '-' or '_');

    sealed class HiWidgetLoadContext : AssemblyLoadContext
    {
        readonly AssemblyDependencyResolver resolver;
        public HiWidgetLoadContext(string mainAssemblyPath) : base(isCollectible: true)
            => resolver = new AssemblyDependencyResolver(mainAssemblyPath);

        protected override Assembly? Load(AssemblyName assemblyName)
        {
            if (assemblyName.Name == typeof(IHiRokidWidget).Assembly.GetName().Name) return null;
            var path = resolver.ResolveAssemblyToPath(assemblyName);
            return path != null ? LoadFromAssemblyPath(path) : null;
        }

        protected override nint LoadUnmanagedDll(string unmanagedDllName)
        {
            var path = resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
            return path != null ? LoadUnmanagedDllFromPath(path) : nint.Zero;
        }
    }
}
