using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO.Ports;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using IctBaden.Framework.IniFile;
using IctBaden.Framework.Resource;
using IctBaden.Modbus;
using IctBaden.Modbus.Rtu;
using IctBaden.Modbus.Udp;
using IctBaden.Stonehenge.Forms.ViewModels;
using IctBaden.Stonehenge.Types;
using IctBaden.Stonehenge.ViewModel;
using Microsoft.Extensions.Logging;
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable UnusedMember.Global

namespace ModbusExplorer.ViewModels;

[SuppressMessage("IDisposableAnalyzers.Correctness", "IDISP008:Don\'t assign member with injected and created disposables")]
public class NewDeviceDlg : StonehengeComponent
{
    private readonly ILogger _logger;
    private List<ModbusDeviceModel> _devices = [];
    private readonly Profile _userSettings;
    private readonly ProfileSection _defaultSection;

    public string Caption => "Add New Device"; 
    public bool Visible { get; private set; }


    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public SelectionValue[] Types { get; private set; }
    public ModbusType ConnectionType { get; private set; } = ModbusType.Tcp;


    // ReSharper disable once UnusedMember.Global
    public DropEdit Name { get; set; } = new();

    public string Address { get; set; } = string.Empty;
    public int Port { get; set; }
    public ushort Offset { get; set; }

    public string CertFile { get; set; } = string.Empty;
    public string CertPass { get; set; } = string.Empty;
    
    public DropEdit SerialPort { get; set; } = new([]);
    public DropEdit BaudRate { get; set; } = new([]);
    public DropEdit Format { get; set; } = new([])
    {
        Value = "8N1"
    };
    private int _dataBits;
    private Parity _parity;
    private StopBits _stopBits;

    public string Profile { get; set; } = string.Empty;
    public string[] AvailableProfiles { get; set; } = [];

    public string Info { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public bool IsSunSpecDevice => Profile.StartsWith("SunSpec", StringComparison.InvariantCultureIgnoreCase);
    public bool AddSunSpecModels { get; set; }


    public NewDeviceDlg(ILogger logger, Profile userSettings)
    {
        SupportsEvents = false;

        _logger = logger;
        _userSettings = userSettings;
        _dataBits = 8;
        _defaultSection = _userSettings[ProfileSection.UnnamedGlobalSectionName];
        
        Types = Enum.GetValues<ModbusType>()
            .Where(t => (int)t > 0)
            .Select(t => new SelectionValue((int)t, t.GetDisplayText()))
            .ToArray();
    }
    
    public void Show()
    {
        Visible = true;
        
        Name.OnChange -= LoadRecent;
        Name.Dispose();
        
        Name = new DropEdit();
        var recentNames = _userSettings.Sections
            .Where(s => !string.Equals(s.Name, ProfileSection.UnnamedGlobalSectionName, StringComparison.OrdinalIgnoreCase))
            .Select(s => s.Name)
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        Name.SetValues(recentNames);
        Name.Value = _defaultSection.Get<string>("Name") ?? string.Empty;
        Name.OnChange += LoadRecent;
        
        NotifyPropertyChanged(nameof(Visible));
    }

    [ActionMethod]
    public void Cancel() => Visible = false;

#pragma warning disable MA0046
    public event Action<ModbusDeviceModel>? OnNewDeviceAdded;
#pragma warning restore MA0046
    
    public override void OnLoad()
    {
        _devices = Session["Devices"] as  List<ModbusDeviceModel> ?? [];
        AvailableProfiles = DeviceProfileLoader.GetAvailableProfileNames();

        var availableSerialPorts = System.IO.Ports.SerialPort.GetPortNames();
        SerialPort.SetValues(availableSerialPorts);
        
        string[] availableBaudRates = ["115200", "57600", "38400", "28800", "19200", "9600", "4800", "2400"];
        BaudRate.SetValues(availableBaudRates);
        
        var availableFormats = ResourceLoader
            .LoadString("ModbusExplorer.ViewModels.AvailableFormats.txt")!
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Format.SetValues(availableFormats);

        if (string.IsNullOrEmpty(Profile))
        {
            Profile = AvailableProfiles.FirstOrDefault(p => p.Contains("without", StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        }

        var json = _defaultSection.Get<string>("Parameters") ?? string.Empty;
        var parameters = string.IsNullOrEmpty(json)
            ? new ModbusConnectionParameters()
            : JsonSerializer.Deserialize<ModbusConnectionParameters>(json, _jsonOptions)
              ?? new ModbusConnectionParameters();

        ConnectionType = parameters.ConnectionType;
        Address = parameters.IPAddress;
        Port = parameters.IPPort;
        SerialPort.Value = parameters.SerialPort;
        BaudRate.Value = parameters.BaudRate.ToString(CultureInfo.CurrentUICulture);
        Format.Value = $"{parameters.DataBits}{parameters.Parity.ToString().First()}{(parameters.StopBits == StopBits.Two ? 2 : 1)}";
        CertFile = parameters.CertificateFilename;
        CertPass = parameters.CertificatePassword;
        
        Profile = _defaultSection.Get<string>("Profile") ?? string.Empty;
    }

    [ActionMethod]
    public void ChangeType(int connectionType)
    {
        ConnectionType = (ModbusType)connectionType;

        Message = ConnectionType == ModbusType.Ascii 
            ? "Modbus type ASCII not supported" 
            : string.Empty;
    }

    public void LoadRecent(string name)
    {
        Name.Value = name;
        LoadRecent();
    }
    public void LoadRecent()
    {
        if (_userSettings.Sections.All(s => !string.Equals(s.Name, Name.Value, StringComparison.OrdinalIgnoreCase)))
        {
            // not found
            return;
        }
        
        var section = _userSettings[Name.Value];

        var json = section.Get<string>("Parameters") ?? string.Empty;
        var parameters = string.IsNullOrEmpty(json)
            ? new ModbusConnectionParameters()
            : JsonSerializer.Deserialize<ModbusConnectionParameters>(json, _jsonOptions)
              ?? new ModbusConnectionParameters();

        ConnectionType = parameters.ConnectionType;
        Address = parameters.IPAddress;
        Port = parameters.IPPort;
        SerialPort.Value = parameters.SerialPort;
        BaudRate.Value = parameters.BaudRate.ToString(CultureInfo.CurrentUICulture);
        Format.Value = $"{parameters.DataBits}{parameters.Parity.ToString().First()}{(parameters.StopBits == StopBits.Two ? 2 : 1)}";
        CertFile = parameters.CertificateFilename;
        CertPass = parameters.CertificatePassword;

        Profile = section.Get<string>("Profile") ?? string.Empty;
    }

#pragma warning disable MA0051
    internal ModbusConnectionParameters? Validate()
#pragma warning restore MA0051
    {
        Info = string.Empty;
        Message = string.Empty;

        if (!IPAddress.TryParse(Address, out var address))
        {
            Message = "Invalid address";
            return null;
        }

        if (Port is < 1 or >= 65535)
        {
            Message = "Invalid port. Valid range is 1..65535";
            return null;
        }

        if (!ParseFormat()) return null;

        _defaultSection.Set("Name", Name);

        var parameters = ConnectionType switch
        {
            ModbusType.Tcp => 
                new ModbusConnectionParameters(address, (ushort)Port, ModbusType.Tcp),
            ModbusType.TcpSecurity => 
                new ModbusConnectionParameters(address, (ushort)Port, ModbusType.TcpSecurity)
                {
                    UseTLS = true,
                    CertificateFilename = CertFile,
                    CertificatePassword = CertPass
                },
            ModbusType.Udp => 
                new ModbusConnectionParameters(address, (ushort)Port, ModbusType.Udp),
            ModbusType.Rtu => 
                new ModbusConnectionParameters(SerialPort.Value, int.Parse(BaudRate.Value, CultureInfo.InvariantCulture), _parity, _dataBits, _stopBits),
            ModbusType.Ascii => 
                new ModbusConnectionParameters(SerialPort.Value, int.Parse(BaudRate.Value, CultureInfo.InvariantCulture), _parity, _dataBits, _stopBits),
#pragma warning disable MA0015
            _ => throw new ArgumentOutOfRangeException(nameof(ConnectionType))
#pragma warning restore MA0015
        };
        var json = JsonSerializer.Serialize(parameters, _jsonOptions);
        _defaultSection.Set("Parameters", json);

        _defaultSection.Set("Profile", Profile);

        if (!string.IsNullOrEmpty(Name.Value))
        {
            var section = _userSettings[Name.Value];
            section.Set("Parameters", json);
            section.Set("Profile", Profile);
        }

        var existing = _devices.FirstOrDefault(d => d.Parameters == parameters);
        if (existing != null)
        {
            Message = string.IsNullOrEmpty(existing.Name)
                ? "Device already exists"
                : $"Device already exists as {existing.Name}";
            return null;
        }

        DeviceProfileLoader.Load(Profile);
        Message = DeviceProfileLoader.LastError;

        return string.IsNullOrEmpty(Message)
            ? parameters
            : null;
    }

    [ActionMethod]
#pragma warning disable MA0051
    public async Task IdentifyDevice()
#pragma warning restore MA0051
    {
        var parameters = Validate();
        if (!string.IsNullOrEmpty(Message) || parameters == null)
        {
            Info = "Error";
            return;
        }

        Info = "Device Info";
        var options = new ModbusClientOptions { Retries = 3 };

        using ModbusClient client = parameters.ConnectionType switch
        {
            ModbusType.Tcp or ModbusType.TcpSecurity => 
                new ModbusTcpClient(_logger, options, "Explorer"),
            ModbusType.Udp => 
                new ModbusUdpClient(_logger, options, "Explorer"),
            ModbusType.Rtu => 
                new ModbusRtuClient(_logger, options, "Explorer"),
#pragma warning disable MA0025
            ModbusType.Ascii => throw new NotImplementedException(),
#pragma warning restore MA0025
#pragma warning disable MA0015
            _ => throw new ArgumentOutOfRangeException(nameof(ModbusConnectionParameters.ConnectionType))
#pragma warning restore MA0015
        };
        using var device = await client.Connect(parameters, 1).ConfigureAwait(false);
        if (!device.IsConnected)
        {
            Message = device.LastError;
            if (string.IsNullOrEmpty(Message)) Message = client.LastError;
        }
        else
        {
            var result = await device.ReadDeviceIdentification(ModbusReadDeviceIdCode.BasicDeviceIdentification, ModbusObjectIds.VendorName).ConfigureAwait(false);
            if (result.Success)
            {
                var infos = result.DeviceIdentifications
                    .Where(di => di.ObjectId < 7)
                    .Select(di => di.Value.Trim())
                    .Where(di => !string.IsNullOrEmpty(di));
                Message = "ID = " + string.Join(", ", infos); 
            }
            else
            {
                Message = result.Errors;
            }

            if (result.Success && parameters.ConnectionType == ModbusType.Rtu)
            {
                result = await device.ReportServerId().ConfigureAwait(false);
                Message = result.Success
                    ? $"ID = {result.ServerId}"
                    : result.Errors;
            }
        }

        if (string.IsNullOrEmpty(Message))
        {
            Message = "unknown";
        }
        if(!Message.StartsWith("ID =", StringComparison.OrdinalIgnoreCase))
        {
            Message = "ERROR: " + Message;
        }
    }

    [ActionMethod]
    public void Ok()
    {
        var parameters = Validate();
        if (!string.IsNullOrEmpty(Message) || parameters == null)
        {
            Info = "Error";
            return;
        }

        Visible = false;
        
        var device = GetModbusDeviceModel(parameters);

        Session["SelectedDeviceId"] = device.Id;
        OnNewDeviceAdded?.Invoke(device);

        Cancel();
    }

    internal ModbusDeviceModel GetModbusDeviceModel(ModbusConnectionParameters parameters)
    {
        var device = new ModbusDeviceModel
        {
            Name = Name.Value,
            Parameters = parameters
        };

        if (!string.IsNullOrEmpty(Profile))
        {
            device.Profile = DeviceProfileLoader.Load(Profile);

            foreach (var profileUnit in device.Profile.Units)
            {
                var unit = new ModbusUnitModel(profileUnit.Items)
                {
                    Id = profileUnit.Id,
                    Name = profileUnit.Name,
                    Offset = Offset,
                    ResponseTimeout = profileUnit.ResponseTimeout,
                    PreRequestDelay = profileUnit.PreRequestDelay
                };
                device.Units.Add(unit);
            }

            if (IsSunSpecDevice && AddSunSpecModels)
            {
                while(true)
                {
                    var offset = ExplorerVm.GetNextUnitOffset(device.Units.ToArray());
                    var unit = ExplorerVm.CreateSunSpecUnit(_logger, parameters, offset).Result;
                    if (unit == null) break;
                    
                    unit.Id = 1;
                    unit.Offset = offset;
                    device.Units.Add(unit);
                }
            }
        }

        return device;
    }

    private bool ParseFormat()
    {
        Format.Value = Format.Value.Trim().ToUpper(CultureInfo.CurrentUICulture);
        
        if (Format.Value.Length != 3)
        {
            Message = "Format has to be three characters";
            return false;
        }

        var dataBits = Format.Value[0];
        if (dataBits is < '5' or > '8')
        {
            Message = "Data bits has to be 5 .. 8";
            return false;
        }

        _dataBits = dataBits - '5' + 5;

        var parity = Format.Value[1];
        // ReSharper disable once StringLiteralTypo
        if (!"NOEMS".Contains(parity))
        {
            Message = "Parity should be N, O, E, M or S";
            return false;
        }

        _parity = Enum.GetValues<Parity>()
            .First(p => p.ToString().StartsWith(parity));

        var stopBits = Format.Value[2];
        if (!"12".Contains(stopBits))
        {
            Message = "Stop bits should be 1 or 2";
            return false;
        }

        _stopBits = stopBits == '1' ? StopBits.One : StopBits.Two;

        return true;
    }

}