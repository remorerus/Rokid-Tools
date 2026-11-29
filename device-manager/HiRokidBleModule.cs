using System.Collections.Concurrent;
using System.Text;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

namespace RGRV101DC;

internal sealed record BleAdvertisementEntry(
    ulong Address,
    string Name,
    short Rssi,
    string ServiceUuids,
    string ManufacturerIds,
    string ManufacturerPayloads,
    string AdvertisementDataSections,
    DateTime SeenUtc)
{
    public override string ToString()
        => $"{(string.IsNullOrWhiteSpace(Name) ? "(без имени)" : Name)}  |  {Address:X12}  |  RSSI {Rssi} dBm";
}

internal sealed partial class MainForm
{
    readonly ListBox hiBleDevices = new();
    readonly TextBox hiBleOutput = new();
    readonly Label hiBleStatus = new();
    readonly Button hiBleScanButton = new();
    readonly Button hiBleGattButton = new();
    readonly object hiBleGate = new();
    readonly Dictionary<ulong, BleAdvertisementEntry> hiBleFound = new();
    BluetoothLEAdvertisementWatcher? hiBleWatcher;
    bool hiBleScanning;

    Control BuildHiBleDiagnostics()
    {
        var p = HiPanel();
        var title = new Label
        {
            Text = "Bluetooth Low Energy — поиск канала Rokid",
            Dock = DockStyle.Top,
            Height = 38,
            Font = new Font("Segoe UI Semibold", 14),
            ForeColor = Color.White
        };
        hiBleStatus.Text = "Готово. Сначала сложите правую дужку и трижды нажмите функциональную кнопку. Начинайте поиск, когда индикатор мигает синим.";
        hiBleStatus.Dock = DockStyle.Top;
        hiBleStatus.Height = 54;
        hiBleStatus.ForeColor = Color.Gainsboro;

        var bar = HiButtons();
        hiBleScanButton.Text = "Сканировать BLE (20 секунд)";
        StyleBleButton(hiBleScanButton);
        hiBleScanButton.Click += async (_, _) => await ScanHiBle();
        bar.Controls.Add(hiBleScanButton);

        hiBleGattButton.Text = "Прочитать GATT выбранных очков";
        StyleBleButton(hiBleGattButton);
        hiBleGattButton.Enabled = false;
        hiBleGattButton.Click += async (_, _) => await ReadHiBleGatt();
        bar.Controls.Add(hiBleGattButton);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            Size = new Size(1000, 600),
            SplitterDistance = 390,
            BackColor = Color.FromArgb(17, 17, 17),
            FixedPanel = FixedPanel.Panel1
        };
        hiBleDevices.Dock = DockStyle.Fill;
        hiBleDevices.BackColor = Color.FromArgb(5, 5, 5);
        hiBleDevices.ForeColor = Color.Gainsboro;
        hiBleDevices.Font = new Font("Consolas", 9);
        hiBleDevices.SelectedIndexChanged += (_, _) => hiBleGattButton.Enabled = !hiBleScanning && hiBleDevices.SelectedItem is BleAdvertisementEntry;
        split.Panel1.Controls.Add(hiBleDevices);

        hiBleOutput.Dock = DockStyle.Fill;
        hiBleOutput.Multiline = true;
        hiBleOutput.ReadOnly = true;
        hiBleOutput.ScrollBars = ScrollBars.Both;
        hiBleOutput.WordWrap = false;
        hiBleOutput.BackColor = Color.FromArgb(5, 5, 5);
        hiBleOutput.ForeColor = Color.Gainsboro;
        hiBleOutput.Font = new Font("Consolas", 9);
        split.Panel2.Controls.Add(hiBleOutput);

        var note = new Label
        {
            Text = "Только чтение. Поиск BLE не равен привязке к учётной записи Hi Rokid. Чтение GATT может кратковременно открыть BLE-соединение, но не выполняет Pair/Unpair, не меняет настройки и не отключает Bluetooth-аудио. В отчёт не записываются ключи или содержимое пользовательских данных.",
            Dock = DockStyle.Top,
            Height = 54,
            ForeColor = Color.Silver
        };
        p.Controls.Add(split);
        p.Controls.Add(note);
        p.Controls.Add(hiBleStatus);
        p.Controls.Add(bar);
        p.Controls.Add(title);
        return p;
    }

    static void StyleBleButton(Button button)
    {
        button.AutoSize = true;
        button.Height = 32;
        button.FlatStyle = FlatStyle.Flat;
        button.BackColor = Color.FromArgb(38, 38, 38);
        button.ForeColor = Color.White;
        button.Margin = new Padding(0, 0, 7, 5);
        button.FlatAppearance.BorderColor = Color.FromArgb(75, 75, 75);
    }

    async Task ScanHiBle()
    {
        if (hiBleScanning) return;
        hiBleScanning = true;
        hiBleScanButton.Enabled = false;
        hiBleGattButton.Enabled = false;
        hiBleDevices.Items.Clear();
        hiBleOutput.Clear();
        lock (hiBleGate) hiBleFound.Clear();

        BluetoothLEAdvertisementWatcher? watcher = null;
        try
        {
            watcher = new BluetoothLEAdvertisementWatcher
            {
                ScanningMode = BluetoothLEScanningMode.Active
            };
            hiBleWatcher = watcher;
            watcher.Received += (_, args) =>
            {
                var advertisement = args.Advertisement;
                var entry = new BleAdvertisementEntry(
                    args.BluetoothAddress,
                    advertisement.LocalName ?? string.Empty,
                    args.RawSignalStrengthInDBm,
                    string.Join(", ", advertisement.ServiceUuids.Select(x => x.ToString())),
                    string.Join(", ", advertisement.ManufacturerData.Select(x => $"0x{x.CompanyId:X4}")),
                    string.Join(" | ", advertisement.ManufacturerData.Select(x => $"0x{x.CompanyId:X4}:{BufferToHex(x.Data)}")),
                    string.Join(" | ", advertisement.DataSections.Select(x => $"type=0x{x.DataType:X2}:{BufferToHex(x.Data)}")),
                    DateTime.UtcNow);

                lock (hiBleGate)
                {
                    if (hiBleFound.TryGetValue(entry.Address, out var old))
                    {
                        if (string.IsNullOrWhiteSpace(entry.Name)) entry = entry with { Name = old.Name };
                        if (string.IsNullOrWhiteSpace(entry.ServiceUuids)) entry = entry with { ServiceUuids = old.ServiceUuids };
                        if (string.IsNullOrWhiteSpace(entry.ManufacturerIds)) entry = entry with { ManufacturerIds = old.ManufacturerIds };
                        if (string.IsNullOrWhiteSpace(entry.ManufacturerPayloads)) entry = entry with { ManufacturerPayloads = old.ManufacturerPayloads };
                        if (string.IsNullOrWhiteSpace(entry.AdvertisementDataSections)) entry = entry with { AdvertisementDataSections = old.AdvertisementDataSections };
                    }
                    hiBleFound[entry.Address] = entry;
                }
            };

            watcher.Stopped += (_, args) =>
            {
                if (args.Error != BluetoothError.Success)
                    WriteLog("[HI ROKID/BLE] Сканер остановлен с кодом " + args.Error);
            };

            hiBleStatus.Text = "Идёт BLE-поиск 20 секунд. Оставьте очки в режиме мигающего синего индикатора…";
            watcher.Start();
            WriteLog("[HI ROKID/BLE] Начат 20-секундный поиск BLE-рекламы.");
            await Task.Delay(TimeSpan.FromSeconds(20));
            watcher.Stop();

            List<BleAdvertisementEntry> results;
            lock (hiBleGate)
                results = hiBleFound.Values
                    .OrderByDescending(x => x.Name.Contains("Rokid", StringComparison.OrdinalIgnoreCase))
                    .ThenByDescending(x => x.Rssi)
                    .ToList();

            foreach (var entry in results)
                hiBleDevices.Items.Add(entry);

            var rokidCount = results.Count(x => x.Name.Contains("Rokid", StringComparison.OrdinalIgnoreCase));
            hiBleStatus.Text = results.Count == 0
                ? "За 20 секунд BLE-реклама не обнаружена. Это ещё не доказывает отсутствие BLE: возможны ограничения адаптера, драйвера или режима рекламы."
                : $"Найдено BLE-устройств: {results.Count}; с именем Rokid: {rokidCount}. Выберите подходящую запись слева и запросите GATT.";
            hiBleOutput.Text = BuildBleAdvertisementReport(results);
            WriteLog($"[HI ROKID/BLE] Поиск завершён. Устройств: {results.Count}; Rokid: {rokidCount}.");
        }
        catch (Exception ex)
        {
            hiBleStatus.Text = "Ошибка BLE-поиска: " + ex.Message;
            hiBleOutput.Text = ex.ToString();
            WriteLog("[HI ROKID/BLE] Ошибка сканирования: " + ex);
        }
        finally
        {
            try { watcher?.Stop(); } catch { }
            watcher = null;
            hiBleWatcher = null;
            hiBleScanning = false;
            hiBleScanButton.Enabled = true;
            hiBleGattButton.Enabled = hiBleDevices.SelectedItem is BleAdvertisementEntry;
        }
    }

    static byte[] BufferToBytes(IBuffer buffer)
    {
        if (buffer.Length == 0) return Array.Empty<byte>();
        var bytes = new byte[buffer.Length];
        using var reader = DataReader.FromBuffer(buffer);
        reader.ReadBytes(bytes);
        return bytes;
    }

    static string BufferToHex(IBuffer buffer)
    {
        var bytes = BufferToBytes(buffer);
        return bytes.Length == 0 ? "(empty)" : Convert.ToHexString(bytes);
    }

    static string BuildBleAdvertisementReport(IEnumerable<BleAdvertisementEntry> entries)
    {
        var sb = new StringBuilder();
        sb.AppendLine("RGRV101DC / BLE ADVERTISEMENT SCAN");
        sb.AppendLine("UTC: " + DateTime.UtcNow.ToString("O"));
        sb.AppendLine("Mode: active, 20 seconds; read-only");
        foreach (var item in entries)
        {
            sb.AppendLine();
            sb.AppendLine("Device: " + (string.IsNullOrWhiteSpace(item.Name) ? "(без имени)" : item.Name));
            sb.AppendLine("Address: " + item.Address.ToString("X12"));
            sb.AppendLine("RSSI: " + item.Rssi + " dBm");
            sb.AppendLine("Service UUIDs: " + (item.ServiceUuids.Length == 0 ? "(не переданы в рекламе)" : item.ServiceUuids));
            sb.AppendLine("Manufacturer IDs: " + (item.ManufacturerIds.Length == 0 ? "(не переданы в рекламе)" : item.ManufacturerIds));
            sb.AppendLine("Manufacturer payloads (hex): " + (item.ManufacturerPayloads.Length == 0 ? "(нет)" : item.ManufacturerPayloads));
            sb.AppendLine("Advertisement data sections (hex): " + (item.AdvertisementDataSections.Length == 0 ? "(нет)" : item.AdvertisementDataSections));
            sb.AppendLine("Last seen UTC: " + item.SeenUtc.ToString("O"));
        }
        return sb.ToString();
    }

    async Task ReadHiBleGatt()
    {
        if (hiBleDevices.SelectedItem is not BleAdvertisementEntry selected) return;
        hiBleGattButton.Enabled = false;
        hiBleStatus.Text = "Запрашиваю GATT-службы. Это может занять несколько секунд…";
        var sb = new StringBuilder();
        sb.AppendLine("RGRV101DC / BLE GATT READ-ONLY INSPECTION");
        sb.AppendLine("UTC: " + DateTime.UtcNow.ToString("O"));
        sb.AppendLine("Name: " + selected.Name);
        sb.AppendLine("Address: " + selected.Address.ToString("X12"));
        sb.AppendLine("RSSI at discovery: " + selected.Rssi + " dBm");
        sb.AppendLine();

        BluetoothLEDevice? device = null;
        GattSession? session = null;
        try
        {
            device = await BluetoothLEDevice.FromBluetoothAddressAsync(selected.Address);
            if (device == null)
            {
                sb.AppendLine("Windows не смог создать BLE-объект для этого адреса.");
                hiBleStatus.Text = "Windows не вернул BLE-устройство. Смотрите отчёт справа.";
                return;
            }

            sb.AppendLine("Resolved name: " + device.Name);
            sb.AppendLine("Device ID: " + device.DeviceId);
            sb.AppendLine("Bluetooth address type: " + device.BluetoothAddressType);
            sb.AppendLine("Connection status before GATT query: " + device.ConnectionStatus);
            sb.AppendLine("Device access status: " + device.DeviceAccessInformation.CurrentStatus);
            sb.AppendLine("Windows BLE pairing IsPaired: " + device.DeviceInformation.Pairing.IsPaired);
            sb.AppendLine("Windows BLE pairing CanPair: " + device.DeviceInformation.Pairing.CanPair);

            // Ask Windows to maintain a GATT session before uncached service discovery.
            // This does not pair the device and does not write to any GATT characteristic.
            session = await GattSession.FromDeviceIdAsync(device.BluetoothDeviceId);
            sb.AppendLine("GATT session created: " + (session != null));
            if (session != null)
            {
                sb.AppendLine("GATT session CanMaintainConnection: " + session.CanMaintainConnection);
                sb.AppendLine("GATT session status before request: " + session.SessionStatus);
                session.MaintainConnection = true;
                for (var attempt = 0; attempt < 20 && session.SessionStatus != GattSessionStatus.Active; attempt++)
                    await Task.Delay(250);
                sb.AppendLine("GATT session status after up to 5s: " + session.SessionStatus);
                sb.AppendLine("Connection status before service discovery: " + device.ConnectionStatus);
            }

            var servicesResult = await device.GetGattServicesAsync(BluetoothCacheMode.Uncached);
            sb.AppendLine("GATT status (uncached): " + servicesResult.Status);
            sb.AppendLine("Services returned (uncached): " + servicesResult.Services.Count);
            if (servicesResult.Status != GattCommunicationStatus.Success)
            {
                try
                {
                    var cachedResult = await device.GetGattServicesAsync(BluetoothCacheMode.Cached);
                    sb.AppendLine("GATT status (cached diagnostic only): " + cachedResult.Status);
                    sb.AppendLine("Cached services returned: " + cachedResult.Services.Count);
                    var cachedHasRokidService = false;
                    foreach (var cachedService in cachedResult.Services)
                    {
                        sb.AppendLine();
                        sb.AppendLine("CACHED SERVICE " + cachedService.Uuid);
                        if (cachedService.Uuid == Guid.Parse("00009100-0000-1000-8000-00805f9b34fb"))
                            cachedHasRokidService = true;
                        try
                        {
                            var cachedChars = await cachedService.GetCharacteristicsAsync(BluetoothCacheMode.Cached);
                            sb.AppendLine("  Cached characteristics status: " + cachedChars.Status);
                            sb.AppendLine("  Cached characteristics: " + cachedChars.Characteristics.Count);
                            foreach (var cachedChar in cachedChars.Characteristics)
                            {
                                sb.AppendLine("    UUID: " + cachedChar.Uuid);
                                sb.AppendLine("    Properties: " + cachedChar.CharacteristicProperties);

                                // Read only the two documented-as-readable Rokid vendor characteristics
                                // from the Windows GATT cache. Never write or enable notifications.
                                if (cachedService.Uuid == Guid.Parse("00009100-0000-1000-8000-00805f9b34fb")
                                    && (cachedChar.Uuid == Guid.Parse("00009300-0000-1000-8000-00805f9b34fb")
                                        || cachedChar.Uuid == Guid.Parse("00009301-0000-1000-8000-00805f9b34fb")))
                                {
                                    sb.AppendLine("    Cached value read requested: True");
                                    try
                                    {
                                        var cachedValue = await cachedChar.ReadValueAsync(BluetoothCacheMode.Cached);
                                        sb.AppendLine("    Cached read status: " + cachedValue.Status);
                                        if (cachedValue.Status == GattCommunicationStatus.Success)
                                        {
                                            var bytes = BufferToBytes(cachedValue.Value);
                                            sb.AppendLine("    Cached value length: " + bytes.Length + " bytes");
                                            sb.AppendLine("    Cached value (hex): " + (bytes.Length == 0 ? "(empty)" : Convert.ToHexString(bytes)));
                                            var decoded = Encoding.UTF8.GetString(bytes);
                                            var printable = new string(decoded.Select(ch => char.IsControl(ch) ? ' ' : ch).ToArray()).Trim();
                                            sb.AppendLine("    Cached value (UTF-8, best-effort): " + (printable.Length == 0 ? "(empty or non-text data)" : printable));
                                        }
                                        else
                                        {
                                            sb.AppendLine("    Cached value: (not available; Windows returned " + cachedValue.Status + ")");
                                        }
                                    }
                                    catch (Exception cachedReadEx)
                                    {
                                        sb.AppendLine("    Cached read error: " + cachedReadEx.GetType().Name + ": " + cachedReadEx.Message);
                                    }
                                }
                            }
                        }
                        catch (Exception cachedCharEx)
                        {
                            sb.AppendLine("  Cached characteristics error: " + cachedCharEx.Message);
                        }
                        cachedService.Dispose();
                    }
                    sb.AppendLine("Cached Rokid vendor service 9100 present: " + cachedHasRokidService);
                    sb.AppendLine("Cached characteristic values 9300/9301 were requested read-only when present; cache freshness is not guaranteed. No writes or notifications.");
                }
                catch (Exception cacheEx)
                {
                    sb.AppendLine("Cached GATT diagnostic error: " + cacheEx.Message);
                }
            }
            if (servicesResult.Status == GattCommunicationStatus.Success)
            {
                foreach (var service in servicesResult.Services)
                {
                    sb.AppendLine();
                    sb.AppendLine("SERVICE " + service.Uuid);
                    sb.AppendLine("  Attribute handle: " + service.AttributeHandle);
                    var charsResult = await service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached);
                    sb.AppendLine("  Characteristics status: " + charsResult.Status);
                    sb.AppendLine("  Characteristics: " + charsResult.Characteristics.Count);
                    if (charsResult.Status == GattCommunicationStatus.Success)
                    {
                        foreach (var characteristic in charsResult.Characteristics)
                        {
                            sb.AppendLine("    UUID: " + characteristic.Uuid);
                            sb.AppendLine("    Properties: " + characteristic.CharacteristicProperties);

                            // The Rokid vendor service exposes two explicitly readable
                            // characteristics. Read only those two; never write or subscribe.
                            if (service.Uuid == Guid.Parse("00009100-0000-1000-8000-00805f9b34fb")
                                && (characteristic.Uuid == Guid.Parse("00009300-0000-1000-8000-00805f9b34fb")
                                    || characteristic.Uuid == Guid.Parse("00009301-0000-1000-8000-00805f9b34fb")))
                            {
                                try
                                {
                                    var valueResult = await characteristic.ReadValueAsync(BluetoothCacheMode.Uncached);
                                    sb.AppendLine("    Read status: " + valueResult.Status);
                                    sb.AppendLine("    Value (hex): " + (valueResult.Status == GattCommunicationStatus.Success
                                        ? BufferToHex(valueResult.Value)
                                        : "(not available)"));
                                }
                                catch (Exception readEx)
                                {
                                    sb.AppendLine("    Read error: " + readEx.Message);
                                }
                            }
                        }
                    }
                    service.Dispose();
                }
            }
            sb.AppendLine();
            sb.AppendLine("Connection status after GATT query: " + device.ConnectionStatus);
            sb.AppendLine("GATT session status at end: " + (session?.SessionStatus.ToString() ?? "(not created)"));
            sb.AppendLine("Read-only scope: vendor characteristics 9300/9301 are read when available (uncached live result, or cached fallback if live discovery fails). No characteristic values were written; no notifications were enabled.");
            hiBleStatus.Text = servicesResult.Status == GattCommunicationStatus.Success
                ? $"GATT-опрос завершён. Служб: {servicesResult.Services.Count}. Запись не выполнялась."
                : "GATT-опрос завершился статусом " + servicesResult.Status + ".";
            WriteLog($"[HI ROKID/BLE] GATT прочитан для {selected.Address:X12}; status={servicesResult.Status}; services={servicesResult.Services.Count}.");
        }
        catch (Exception ex)
        {
            sb.AppendLine("ERROR: " + ex);
            hiBleStatus.Text = "Ошибка GATT: " + ex.Message;
            WriteLog("[HI ROKID/BLE] Ошибка GATT для " + selected.Address.ToString("X12") + ": " + ex);
        }
        finally
        {
            if (session != null)
            {
                try { session.MaintainConnection = false; } catch { }
                session.Dispose();
            }
            device?.Dispose();
            hiBleOutput.Text = sb.ToString();
            hiBleGattButton.Enabled = hiBleDevices.SelectedItem is BleAdvertisementEntry;
        }
    }
}
