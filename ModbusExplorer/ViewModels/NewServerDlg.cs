using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using IctBaden.Framework.IniFile;
using IctBaden.Modbus;
using IctBaden.Stonehenge.Types;
using IctBaden.Stonehenge.ViewModel;
using Microsoft.Extensions.Logging;
using ModbusExplorer.Server;

// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable UnusedMember.Global

namespace ModbusExplorer.ViewModels;

public class NewServerDlg : StonehengeComponent
{
    private readonly ILogger _logger;
    private readonly ProfileSection _settings;
    private List<ModbusDeviceModel> _devices = [];

    public string Caption => "Add New Server";
    public bool Visible { get; private set; }

    public SelectionValue[] Types { get; private set; }
    public ModbusType ConnectionType { get; private set; } = ModbusType.Tcp;

    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = "0.0.0.0";
    public int Port { get; set; } = 502;
    public ushort Offset { get; set; }

    public string Profile { get; set; } = string.Empty;
    public string[] AvailableProfiles { get; set; } = [];

    public string Info { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public NewServerDlg(ILogger logger, Profile userSettings)
    {
        SupportsEvents = false;
        _logger = logger;
        _settings = userSettings[ProfileSection.UnnamedGlobalSectionName];

        Types = Enum.GetValues<ModbusType>()
            .Where(type => type is ModbusType.Tcp or ModbusType.Udp)
            .Select(type => new SelectionValue((int)type, type.GetDisplayText()))
            .ToArray();
    }

    public void Show()
    {
        Visible = true;
        LoadSettings();
        NotifyPropertyChanged(nameof(Visible));
    }

    [ActionMethod]
    public void Cancel() => Visible = false;

#pragma warning disable MA0046
    public event Action<ModbusDeviceModel>? OnNewServerAdded;
#pragma warning restore MA0046

    public override void OnLoad()
    {
        _devices = Session["Devices"] as List<ModbusDeviceModel> ?? [];
        LoadSettings();
    }

    [ActionMethod]
    public void ChangeType(int connectionType)
    {
        ConnectionType = (ModbusType)connectionType;
        Message = string.Empty;
    }

    [ActionMethod]
    public void Ok()
    {
        var device = CreateServer();
        if (device == null)
        {
            Info = "Error";
            return;
        }

        Visible = false;
        Session["SelectedDeviceId"] = device.Id;
        OnNewServerAdded?.Invoke(device);
        Cancel();
    }

    private void LoadSettings()
    {
        AvailableProfiles = DeviceProfileLoader.GetAvailableProfileNames();
        Name = _settings.Get<string>("ServerName") ?? string.Empty;
        Address = _settings.Get<string>("ServerAddress") ?? "0.0.0.0";
        Port = _settings.Get("ServerPort", 502);
        Offset = _settings.Get("ServerOffset", (ushort)0);
        ConnectionType = (ModbusType)_settings.Get("ServerType", (int)ModbusType.Tcp);
        if (ConnectionType is not (ModbusType.Tcp or ModbusType.Udp))
        {
            ConnectionType = ModbusType.Tcp;
        }

        Profile = _settings.Get<string>("ServerProfile") ?? string.Empty;
        if (string.IsNullOrEmpty(Profile) || AvailableProfiles.All(name => !string.Equals(name, Profile, StringComparison.OrdinalIgnoreCase)))
        {
            Profile = AvailableProfiles.FirstOrDefault(name => name.Contains("Simulator", StringComparison.OrdinalIgnoreCase))
                      ?? AvailableProfiles.FirstOrDefault()
                      ?? string.Empty;
        }

        Info = string.Empty;
        Message = string.Empty;
    }

    private ModbusDeviceModel? CreateServer()
    {
        Info = string.Empty;
        Message = string.Empty;

        if (!TryCreateParameters(out var parameters)) return null;

        var profile = DeviceProfileLoader.Load(Profile);
        if (!string.IsNullOrEmpty(DeviceProfileLoader.LastError))
        {
            Message = DeviceProfileLoader.LastError;
            return null;
        }

        Remember();

        if (!ProfileModbusServer.TryStart(_logger, Name, parameters, profile, Offset, out var server, out var error))
        {
            Message = error;
            return null;
        }

        var device = new ModbusDeviceModel
        {
            Name = Name,
            Parameters = parameters,
            Profile = profile,
            Server = server
        };
        foreach (var unit in profile.Units)
        {
            device.Units.Add(unit);
        }

        return device;
    }

    private bool TryCreateParameters(out ModbusConnectionParameters parameters)
    {
        parameters = new ModbusConnectionParameters();
        _devices = Session["Devices"] as List<ModbusDeviceModel> ?? _devices;

        if (!IPAddress.TryParse(Address, out var address))
        {
            Message = "Invalid address";
            return false;
        }

        if (Port is < 1 or > 65535)
        {
            Message = "Invalid port. Valid range is 1..65535";
            return false;
        }

        if (string.IsNullOrWhiteSpace(Profile))
        {
            Message = "Select a profile";
            return false;
        }

        var created = new ModbusConnectionParameters(address, (ushort)Port, ConnectionType);
        parameters = created;
        var existing = _devices.FirstOrDefault(device =>
            device.IsServer &&
            device.Parameters.ConnectionType == created.ConnectionType &&
            device.Parameters.IPPort == created.IPPort &&
            string.Equals(device.Parameters.IPAddress, created.IPAddress, StringComparison.OrdinalIgnoreCase));
        if (existing == null) return true;

        Message = string.IsNullOrEmpty(existing.Name)
            ? "A server is already listening on this endpoint"
            : $"A server is already listening on this endpoint ({existing.Name})";
        return false;
    }

    private void Remember()
    {
        _settings.Set("ServerName", Name);
        _settings.Set("ServerAddress", Address);
        _settings.Set("ServerPort", Port);
        _settings.Set("ServerOffset", Offset);
        _settings.Set("ServerType", (int)ConnectionType);
        _settings.Set("ServerProfile", Profile);
    }
}
