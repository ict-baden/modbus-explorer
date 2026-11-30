using System;
using System.Collections.Generic;
using System.Threading;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using IctBaden.Dialogs;
using IctBaden.Framework;
using IctBaden.Framework.AppUtils;
using IctBaden.Framework.IniFile;
using IctBaden.Framework.Logging;
using IctBaden.Framework.Types;
using IctBaden.Modbus;
using IctBaden.Modbus.SunSpec;
using IctBaden.Stonehenge.Core;
using IctBaden.Stonehenge.Extension;
using IctBaden.Stonehenge.Forms.ViewModels;
using IctBaden.Stonehenge.ViewModel;
using Microsoft.Extensions.Logging;

// ReSharper disable UnusedMember.Global
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace ModbusExplorer.ViewModels;

// ReSharper disable once UnusedType.Global
// ReSharper disable once ClassNeverInstantiated.Global
public class ExplorerVm : ActiveViewModel
{
    private readonly ILogger _logger;
    
    [SessionVariable]
    // ReSharper disable once FieldCanBeMadeReadOnly.Local
    private List<ModbusDeviceModel> _devices = [];
    
    private readonly Profile _userSettings;
#pragma warning disable IDISP008
    private ModbusContent? _selectedContent;
#pragma warning restore IDISP008

    // ReSharper disable once NotAccessedField.Local
    private Task? _updater;
    private readonly Lock _serverRefreshGate = new();
    private bool _serverRefreshRunning;
    private bool _serverRefreshAgain;
    private LogFileNameFactory? _logFileNameFactory;

    public bool CanRemove { get; private set; }
    public bool CanAddUnit { get; private set; }
    public bool CanLogData { get; private set; }
    public bool IsLoggingData => _logFileNameFactory != null;
    public bool ShowNewUnit { get; private set; }

    public byte NewUnitId { get; private set; }

    public ushort NewUnitOffset { get; private set; }

    public string[] NewUnitProfiles { get; private set; } = [];
    public string NewUnitProfileName { get; set; } = string.Empty;

    public bool CanUpdateData => SelectedItem is { IsUnit: true, DeviceModel.IsServer: false };
    public bool CanPeekData => SelectedItem is { IsDevice: true, DeviceModel.IsServer: false };

    public string UpdateDataText { get; private set; } = string.Empty;
    
    public TreeView DeviceTree { get; } = new();
    public ModbusItem? SelectedItem { get; private set; }
    
    public Splitter Splitter { get; private set; } = new();
    
    [SessionVariable]
    public int WidthLeft { get; private set; } = 25;
    [SessionVariable]
    public int WidthRight { get; private set; }


    public ModbusContent? SelectedContent
    {
        get => _selectedContent;
        private set
        {
            if(_selectedContent?.Device is not { IsConnected: true })
            {
                _selectedContent?.Dispose();
            }
            _selectedContent = value;
        }
    }

    public IList<ModbusItemVm> SelectedData { get; private set; } = new List<ModbusItemVm>();
    public bool LoadingData => _updater != null;

#pragma warning disable IDISP006
    public NewDeviceDlg NewDeviceDlg { get; }
    public NewServerDlg NewServerDlg { get; }
#pragma warning restore IDISP006

    public ExplorerVm(ILogger logger, AppSession session, Profile userSettings)
        : base(session)
    {
        _logger = logger;
        _userSettings = userSettings;
        
        NewDeviceDlg = new NewDeviceDlg(logger, userSettings);
        NewDeviceDlg.OnNewDeviceAdded += OnNewDeviceAdded;
        NewServerDlg = new NewServerDlg(logger, userSettings);
        NewServerDlg.OnNewServerAdded += OnNewServerAdded; 
        
        Splitter.SplitterMoved += OnSplitterMoved;
        DeviceTree.SelectionChanged += SelectionChanged;
        
        WidthLeft = Program.AppState["ExplorerView"].Get("WidthLeft", WidthLeft);
        WidthRight = 100 - WidthLeft;
    }

    private void OnSplitterMoved(int left, int right)
    {
        var total = left + right;
        WidthLeft = 100 * left / total;
        WidthRight = 100 * right / total;
        
        Program.AppState["ExplorerView"].Set("WidthLeft", WidthLeft);
    }
    
    private void OnNewDeviceAdded(ModbusDeviceModel device)
    {
        _devices.Add(device);
        Session["SelectedDeviceId"] = device.Id;
        UpdateDevices();
    }

    private void OnNewServerAdded(ModbusDeviceModel device)
    {
        WatchServer(device);
        _devices.Add(device);
        Session["Devices"] = _devices;
        Session["SelectedDeviceId"] = device.Id;
        UpdateDevices();
    }

    public override void OnDispose()
    {
        _selectedContent?.Dispose();
        _selectedContent = null;

        Program.Explorer = null;

        foreach (var device in _devices)
        {
            StopServer(device);
        }

        NewDeviceDlg.OnNewDeviceAdded -= OnNewDeviceAdded; 
        NewDeviceDlg.Dispose();
        NewServerDlg.OnNewServerAdded -= OnNewServerAdded;
        NewServerDlg.Dispose();
    }

    public override void OnLoad()
    {
        Program.Explorer = this;
        Session["Devices"] = _devices;

        var modbusRoot = new ModbusItem
        {
            Id = Guid.Empty.ToString("N"),
            Name = "Modbus",
            Icon = "modbus-star",
            Content = new ModbusContent(_logger) { Title = "Add a new device, start a server from a profile, or scan for existing devices." }
        };
        DeviceTree.SetRootNodes([new TreeNode(null, modbusRoot)], true);
        
        SetUpdateData(0);
        UpdateDevices();
    }

    private void UpdateDevices()
    {
        var modbus = DeviceTree.RootNodes.First();
        modbus.Children.Clear();

        if (!string.IsNullOrWhiteSpace(Program.Profile))
        {
            NewDeviceDlg.OnLoad();
            NewDeviceDlg.LoadRecent(Program.Profile);
            var parameters = NewDeviceDlg.Validate();
            if (parameters != null)
            {
                var device = NewDeviceDlg.GetModbusDeviceModel(parameters);
                _devices.Add(device);
                Session["SelectedDeviceId"] = device.Id;
            }
            Program.Profile = string.Empty;
        }
        
        foreach (var device in _devices)
        {
            var deviceVm = new TreeNode(modbus, new ModbusDevice(device))
            {
                Tooltip = string.IsNullOrEmpty(device.Name)
                    ? device.Profile?.Name ?? string.Empty
                    : $"{device.Name} ({device.Profile?.Name ?? string.Empty})"
            };
            deviceVm.SetExpanded(true);
            foreach (var deviceUnit in device.Units)
            {
                var unitVm = new TreeNode(deviceVm, new ModbusUnitVm(device, deviceUnit))
                {
                    Tooltip = deviceUnit.Offset == 0 
                        ? $"{deviceVm.Tooltip} Unit {deviceUnit.Id} : {deviceUnit.Name}"
                        : $"{deviceVm.Tooltip} Unit {deviceUnit.Id}, Offset {deviceUnit.Offset} : {deviceUnit.Name}"
                };
                deviceVm.Children.Add(unitVm);
            }

            modbus.Children.Add(deviceVm);
        }

        NotifyAllPropertiesChanged();

        var selected = Session["SelectedDeviceId"] as string;
        if (!string.IsNullOrEmpty(selected))
        {
            var node = modbus.Children.FirstOrDefault(n =>
                n.Item is ModbusDevice deviceVm && string.Equals(deviceVm.DeviceModel?.Id, selected, StringComparison.OrdinalIgnoreCase));

            if (node is { HasChildren: true, Children.Count: 1 })
            {
                node = node.Children.First();
            }

            if (node != null) TreeSelect(node.Id);
        }
        else
        {
            TreeSelect(DeviceTree.RootNodes.First().Id);
        }
    }


    [ActionMethod]
    public void TreeSelect(string nodeId)
    {
        DeviceTree.TreeSelect(nodeId);
    }

    [ActionMethod]
    public void TreeToggle(string nodeId)
    {
        DeviceTree.TreeToggle(nodeId);
    }

    private void SelectionChanged(TreeNode node)
    {
        SelectedItem = DeviceTree.SelectedNode?.Item as ModbusItem;
        Session["SelectedDeviceId"] = SelectedItem?.DeviceModel?.Id;

        CanRemove = SelectedItem != null && (SelectedItem.IsDevice || SelectedItem.IsUnit);
        CanAddUnit = SelectedItem is { IsDevice: true, DeviceModel.IsServer: false };
        CanLogData = SelectedItem?.IsUnit ?? false;

        if (SelectedItem is { IsDevice: true, DeviceModel.IsServer: true })
        {
            SelectedContent = new ModbusContent(_logger)
            {
                Title = SelectedItem.Name,
                Message = "Modbus server is running. Select a unit to view or edit the served values."
            };
            SelectedData = [];
            return;
        }

        UpdateData();
    }

    [ActionMethod]
    public void SelectData(string id)
    {
        foreach (var itemVm in SelectedData)
        {
            itemVm.IsSelected = string.Equals(itemVm.Id, id, StringComparison.OrdinalIgnoreCase);
        }
    }
    
    [ActionMethod]
    public void UpdateData()
    {
        NotifyPropertyChanged(nameof(LoadingData));

        _updater = Task.Run(async () =>
        {
            await UpdateTask()
                .ConfigureAwait(false);
        }).ContinueWith(_ =>
        {
            _updater = null;
            NotifyPropertyChanged(nameof(SelectedData));
            NotifyPropertyChanged(nameof(SelectedContent));
            Session.UpdatePropertyImmediately(nameof(LoadingData));
            
            DoLogData();
        });
    }

    private async Task UpdateTask()
    {
        try
        {
            if (SelectedItem is not { IsUnit: true }) return;

            var deviceModel = SelectedItem.DeviceModel;
            var unitModel = SelectedItem.UnitModel;

            SelectedItem.Content ??= new ModbusContent(_logger);
            var selectedAddress = SelectedItem.Content.Data
                .FirstOrDefault(i => i.IsSelected)?.Address ?? 0xFFFFF;

            if (deviceModel is { Profile: not null } && unitModel != null)
            {
                await SelectedItem.Content.UpdateFromProfile(deviceModel, unitModel).ConfigureAwait(false);
            }

            if ((SelectedItem.Content == null || SelectedItem.Content.Data.Count == 0) && 
                deviceModel != null && unitModel != null &&
                string.IsNullOrEmpty(SelectedItem.Content?.Message))
            {
                var options = new ModbusClientOptions
                {
                    Retries = 3
                };
                using var client = new ModbusTcpClient(_logger, options, "Explorer");
                using var device = await client.Connect(deviceModel.Parameters, 1).ConfigureAwait(false);
                SelectedItem.Content ??= new ModbusContent(_logger);
                SelectedItem.Content.Data = await unitModel.PeekData(device).ConfigureAwait(false);
            }

            SelectedItem.Content ??= new ModbusContent(_logger);
            SelectedContent = SelectedItem.Content;
            SelectedData = SelectedItem.Content.Data;
            if (selectedAddress != 0xFFFFF)
            {
                var item = SelectedData.FirstOrDefault(i => i.Address == selectedAddress);
                if (item != null) item.IsSelected = true;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.Message);
            SelectedContent = new ModbusContent(_logger);
            SelectedContent.Title = ex.Message;
            SelectedContent.Message = ex.StackTrace ?? string.Empty;
            Debugger.Break();
        }
    }

    [ActionMethod]
    public void Remove()
    {
        if (!CanRemove) return;
        
        DeviceTree.SelectedNode?.Parent?.Children.Remove(DeviceTree.SelectedNode);
        if (SelectedItem is { IsDevice: true })
        {
            if (SelectedItem.DeviceModel != null)
            {
                StopServer(SelectedItem.DeviceModel);
                _devices.Remove(SelectedItem.DeviceModel);
            }

            Session["SelectedDeviceId"] = string.Empty;
        }

        if (SelectedItem is { IsUnit: true })
        {
            if (SelectedItem.DeviceModel != null && SelectedItem.UnitModel != null)
            {
                SelectedItem.DeviceModel.Units.Remove(SelectedItem.UnitModel);
                Session["SelectedDeviceId"] = SelectedItem.DeviceModel.Id;
            }
            else
            {
                Session["SelectedDeviceId"] = string.Empty;
            }
        }

        SelectedContent = new ModbusContent(_logger);
        SelectedData = [];

        UpdateDevices();
    }

    [ActionMethod]
    public void NewDevice()
    {
        NewDeviceDlg.Show();
    }

    [ActionMethod]
    public void NewServer()
    {
        Session["Devices"] = _devices;
        NewServerDlg.Show();
    }

    [ActionMethod]
    public void StartNewUnit()
    {
        if (SelectedItem is not { IsDevice: true }) return;

        if (SelectedItem.DeviceModel != null)
        {
            NewUnitId = SelectedItem.DeviceModel.Units.Any()
                ? (byte)(SelectedItem.DeviceModel.Units
                    .Max(u => u.Id) + 1)
                : (byte)1;
        }

        NewUnitProfiles = DeviceProfileLoader.GetAvailableUnitNames();
        var profile = _userSettings[Session.UserIdentity].Get("Profile", string.Empty);
        profile = $"{profile} : ";
        NewUnitProfileName = NewUnitProfiles.FirstOrDefault(p => p.StartsWith(profile, StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        NewUnitOffset = 0;

        ShowNewUnit = true;
    }

    [ActionMethod]
    public void AddNewUnit(byte newUnitId, string newUnitName, string newUnitProfile)
    {
        if (SelectedItem is not { IsDevice: true }) return;
        if (SelectedItem.DeviceModel == null) return;

        CloseNewUnit();

        ModbusUnitModel? unit;
        if (SelectedItem.DeviceModel?.Name.StartsWith("SunSpec", StringComparison.InvariantCultureIgnoreCase) ?? false)
        {
            unit = CreateSunSpecUnit(_logger, SelectedItem.DeviceModel!.Parameters, NewUnitOffset).Result;
            if (unit != null)
            {
                unit.Id = newUnitId;
                unit.Offset = NewUnitOffset;
            }
        }
        else
        {
            unit = string.IsNullOrEmpty(newUnitProfile)
                ? new ModbusUnitModel([]) { Name = newUnitName }
                : DeviceProfileLoader.GetUnitModelByName(newUnitProfile);

            unit.Id = newUnitId;
            unit.Offset = NewUnitOffset;
        }

        if(unit == null) return;
        SelectedItem.DeviceModel?.Units.Add(unit);
        UpdateDevices();
    }

    internal static async Task<ModbusUnitModel?> CreateSunSpecUnit(ILogger logger, ModbusConnectionParameters connectionParameters, ushort offset)
    {
        var options = new ModbusClientOptions { Retries = 3 };
        using var client = new ModbusTcpClient(logger, options, "Explorer");
        using var device = await client.Connect(connectionParameters, 1).ConfigureAwait(false);
        var nextModelId = await device.ReadHoldingRegisters(offset, 2).ConfigureAwait(false);
        if (nextModelId.IsFailed)
        {
            return null;
        }

        var modelId = nextModelId.Registers[0];
        var modelFile = Path.Combine(ApplicationInfo.ApplicationDirectory, "SunSpecModels", $"model_{modelId}.json");
        var loader = new SunSpecModelLoader(logger);
        var model = loader.LoadFromJsonFile(modelFile);
        if (model == null)
        {
            return null;
        }

        var unit = DeviceProfileLoader.GetUnitModelFromSunSpecModel(0, model);
        unit.Size = (ushort)(nextModelId.Registers[1] + 2);   // ID and length
        return unit;
    }

    [ActionMethod]
    public void NewUnitIdChanged(ushort id)
    {
        NewUnitId = (byte)id;
        NewUnitOffset = 0;
        
        var existingUnits = SelectedItem?.DeviceModel?.Units
            .Where(u => u.Id == id)
            .ToArray();

        // ReSharper disable once UseNullPropagation
        if (existingUnits == null || existingUnits.Length == 0) return;

        NewUnitOffset = GetNextUnitOffset(existingUnits);
        NotifyPropertiesChanged([
            nameof(NewUnitId),
            nameof(NewUnitOffset)
        ]);
    }

    internal static ushort GetNextUnitOffset(ModbusUnitModel[] units)
    {
        ushort nextUnitOffset = 0;
        foreach (var unit in units)
        {
            if (unit.Size > 0)
            {
                var last = unit.Offset + unit.Size;
                if (last > nextUnitOffset)
                {
                    nextUnitOffset = (ushort)last;
                }
            }
            else
            {
                foreach (var item in unit.Items)
                {
                    var last = (ushort)(item.Address + item.Size + unit.Offset);
                    if (last > nextUnitOffset)
                    {
                        nextUnitOffset = last;
                    }
                }
            }
        }
        return nextUnitOffset;
    }
    
    [ActionMethod]
    public void CloseNewUnit()
    {
        ShowNewUnit = false;
    }

    [ActionMethod]
    public void UpdateRawValue(string id, string rawValue)
    {
        var data = SelectedData.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
        if (data == null) return;

        data.RawValue = rawValue;

        var newValue = UniversalConverter.ConvertTo<ulong>(rawValue);
        foreach (var flag in data.FlagValues)
        {
            var mask = (ulong)1 << flag.Bit;
            flag.Value = (newValue & mask) != 0;
        }
    }

    [ActionMethod]
    public void ToggleBit(string id, string value, int bit)
    {
        var data = SelectedData.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
        if (data == null) return;

        var mask = (ulong)1 << bit;
        var oldValue = UniversalConverter.ConvertTo<ulong>(value);
        var oldBit = (oldValue & mask) != 0;
        var newValue = oldBit
            ? oldValue & ~mask
            : oldValue | mask;

        data.RawValue = newValue.ToString();
    }

    [ActionMethod]
    public async Task SetValue(string id, string newValue)
    {
        var data = SelectedData.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.Ordinal));
        if (data == null) return;

        var deviceModel = _devices.FirstOrDefault(d => string.Equals(d.Id, data.DeviceId, StringComparison.OrdinalIgnoreCase));
        if (deviceModel == null) return;

        var item = data.ItemModel;
        if (item.DataFormat == ModbusDataFormat.ENUM)
        {
            var enumValue = item.Values
                .FirstOrDefault(e => string.Equals(e.Key, newValue, StringComparison.Ordinal) || 
                                     string.Equals(e.Value.ToString(System.Globalization.CultureInfo.CurrentUICulture), newValue, StringComparison.OrdinalIgnoreCase));
            if (string.IsNullOrEmpty(enumValue.Key)) return;
            newValue = enumValue.Value.ToString(System.Globalization.CultureInfo.CurrentUICulture);
        }

        var memory = SelectedItem?.UnitModel?.LocalMemory;
        if (memory != null && !string.IsNullOrEmpty(newValue))
        {
            await WriteServerValue(memory, item, (ushort)(item.Address + data.Offset), newValue).ConfigureAwait(false);
            UpdateData();
            return;
        }

        var device = SelectedItem?.Content?.Device;
        if (device != null && !string.IsNullOrEmpty(newValue))
        {
            var words = ModbusValue.GetData(newValue, item.DataType, item.DataFormat);
            if ((ModbusFunctionCode)item.Function == ModbusFunctionCode.ReadCoils)
            {
                var coils = words.Select(w => w != 0).ToArray();
                var result = await device.WriteCoils((ushort)(item.Address + data.Offset), coils).ConfigureAwait(false); 
                if (result.Success)
                {
                    item.CurrentValue = ModbusValue.Format(words, item.DataType, item.DataFormat, item.Values);
                }
            }
            else
            {
                var result = await device.WriteRegisters((ushort)(item.Address + data.Offset), words).ConfigureAwait(false); 
                if (result.Success)
                {
                    item.CurrentValue = ModbusValue.Format(words, item.DataType, item.DataFormat, item.Values);
                }
            }
        }

        UpdateData();
    }

    private void StopServer(ModbusDeviceModel device)
    {
        UnwatchServer(device);
        var server = device.Server;
        device.Server = null;
#pragma warning disable IDISP007
        server?.Dispose();
#pragma warning restore IDISP007
    }

    private void WatchServer(ModbusDeviceModel device)
    {
        foreach (var unit in device.Units)
        {
            unit.ClientWrote += OnServerClientWrote;
        }
    }

    private void UnwatchServer(ModbusDeviceModel device)
    {
        foreach (var unit in device.Units)
        {
            unit.ClientWrote -= OnServerClientWrote;
        }
    }

    private void OnServerClientWrote(object? sender, EventArgs e)
    {
        if (sender is not ModbusUnitModel unit) return;
        if (!ReferenceEquals(SelectedItem?.UnitModel, unit)) return;
        ScheduleServerRefresh(unit);
    }

    private void ScheduleServerRefresh(ModbusUnitModel unit)
    {
        lock (_serverRefreshGate)
        {
            if (_serverRefreshRunning)
            {
                _serverRefreshAgain = true;
                return;
            }

            _serverRefreshRunning = true;
        }

        _ = RefreshServerLoop(unit);
    }

    private async Task RefreshServerLoop(ModbusUnitModel unit)
    {
        try
        {
            bool again;
            do
            {
                lock (_serverRefreshGate) _serverRefreshAgain = false;
                await RefreshShownServerUnit(unit).ConfigureAwait(false);
                lock (_serverRefreshGate) again = _serverRefreshAgain;
            }
            while (again);
        }
        finally
        {
            bool restart;
            lock (_serverRefreshGate)
            {
                restart = _serverRefreshAgain;
                _serverRefreshAgain = false;
                _serverRefreshRunning = restart;
            }

            if (restart) _ = RefreshServerLoop(unit);
        }
    }

    private async Task RefreshShownServerUnit(ModbusUnitModel unit)
    {
        var selected = SelectedItem;
        if (selected is not { IsUnit: true, DeviceModel: { IsServer: true, Profile: not null } device } ||
            !ReferenceEquals(selected.UnitModel, unit))
        {
            return;
        }

        selected.Content ??= new ModbusContent(_logger);
        var selectedAddress = selected.Content.Data.FirstOrDefault(item => item.IsSelected)?.Address ?? 0xFFFFF;
        await selected.Content.UpdateFromProfile(device, unit).ConfigureAwait(false);
        if (!ReferenceEquals(SelectedItem, selected)) return;

        SelectedContent = selected.Content;
        SelectedData = selected.Content.Data;
        if (selectedAddress != 0xFFFFF)
        {
            var item = SelectedData.FirstOrDefault(data => data.Address == selectedAddress);
            if (item != null) item.IsSelected = true;
        }

        NotifyPropertyChanged(nameof(SelectedData));
        NotifyPropertyChanged(nameof(SelectedContent));
        Session.UpdatePropertyImmediately(nameof(SelectedData));
    }

    private static async Task WriteServerValue(InMemoryDataModel memory, ModbusItemModel item, ushort address, string newValue)
    {
        var words = ModbusValue.GetData(newValue, item.DataType, item.DataFormat);
        var formatted = ModbusValue.Format(words, item.DataType, item.DataFormat, item.Values);
        switch ((ModbusFunctionCode)item.Function)
        {
            case ModbusFunctionCode.ReadCoils:
            case ModbusFunctionCode.WriteSingleCoil:
            case ModbusFunctionCode.WriteMultipleCoils:
                var coils = words.Select(word => word != 0).ToArray();
                var coilResult = await memory.WriteCoils(address, coils).ConfigureAwait(false);
                if (coilResult.Success) item.CurrentValue = formatted;
                break;
            case ModbusFunctionCode.ReadDiscreteInputs:
                memory.SetInputDiscretes(address, words.Select(word => word != 0).ToArray());
                item.CurrentValue = formatted;
                break;
            case ModbusFunctionCode.ReadInputRegisters:
                memory.SetInputRegisters(address, words);
                item.CurrentValue = formatted;
                break;
            default:
                var result = await memory.WriteRegisters(address, words).ConfigureAwait(false);
                if (result.Success) item.CurrentValue = formatted;
                break;
        }
    }

    [ActionMethod]
    public void SetUpdateData(int seconds)
    {
        UpdateDataText = seconds switch
        {
            0 => "Off",
            60 => "1min",
            _ => $"{seconds}sec"
        };
        UpdateData();
        if (seconds == 0)
            StopUpdateTimer();
        else
            SetUpdateTimer(TimeSpan.FromSeconds(seconds));
    }

    public override void OnUpdateTimer()
    {
        if (LoadingData) return;
        UpdateData();
    }

    [ActionMethod]
    public void PeekValue()
    {
        var item = SelectedItem?.DeviceModel;
        if (item == null) return;

        Session["SelectedDevice"] = item;
        NavigateTo("peek");
    }

    private ModbusItemVm[] GetItemModel(string nameOrId) =>
        SelectedData
            .Where(item => string.Equals(item.Name, nameOrId, StringComparison.InvariantCultureIgnoreCase) ||
                           string.Equals(item.Id, nameOrId, StringComparison.InvariantCultureIgnoreCase))
            .ToArray();


    public ModbusItemModel[] GetAllItems() =>
        SelectedData
        .Select(item => item.ItemModel)
        .ToArray();


    public Result<ModbusItemModel> GetItemValue(string nameOrId)
    {
        var item = GetItemModel(nameOrId).FirstOrDefault();
        if(item == null) return Result<ModbusItemModel>.Failed("Item not found.");

        var model = item.ItemModel;
        model.CurrentValue = item.RawValue;
        return Result<ModbusItemModel>.Ok(model);
    }

    public Result<bool> SetItemValue(string nameOrId, string value)
    {
        var item = GetItemModel(nameOrId).FirstOrDefault();
        if(item == null) return Result<bool>.Failed("Item not found.");

        SetValue(item.Id, value).Wait();
        return Result<bool>.Ok(data: true);
    }


    [ActionMethod]
    public void StartLogData()
    {
        var name = SelectedContent?.Title;
        if(string.IsNullOrEmpty(name)) return;
        
        var options = new FileDialogOptions
        {
            Directory = ApplicationInfo.ApplicationDirectory,
            MustExist = true
        };
        var dialog = OsDialogs.SelectFolder("Select folder for log files", options);
        if(dialog.IsCanceled) return;

        _logFileNameFactory = new LogFileNameFactory($"{dialog.Value}", LogFileCycle.Daily, name, "csv");
    }

    [ActionMethod]
    public void StopLogData()
    {
        _logFileNameFactory = null;
    }
    
    private void DoLogData()
    {
        if(_logFileNameFactory == null) return;

        var fileName = _logFileNameFactory.GetLogFileName();
        if (!File.Exists(fileName))
        {
            WriteFileHeader(fileName);
        }
        WriteFileData(fileName);
    }

    private void WriteFileHeader(string fileName)
    {
        if (SelectedContent == null) return;
        
        var fields = SelectedContent.Data.Select(d => d.Name).ToArray();
        File.WriteAllLines(fileName, ["Time\t" + string.Join("\t", fields)]);
    }
    
    private void WriteFileData(string fileName)
    {
        if (SelectedContent == null) return;
        
        var values = SelectedContent.Data.Select(d => d.Value).ToArray();
        File.AppendAllLines(fileName, [DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + "\t" + string.Join('\t', values)]);
    }

}