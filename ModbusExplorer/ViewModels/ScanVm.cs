using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using IctBaden.Stonehenge.Core;
using IctBaden.Stonehenge.ViewModel;
using Microsoft.Extensions.Logging;

// ReSharper disable MemberCanBePrivate.Global

// ReSharper disable UnusedMember.Global

namespace ModbusExplorer.ViewModels;

public class ScanVm : ActiveViewModel
{
    private readonly ILogger _logger;
#pragma warning disable IDISP006
    private readonly DeviceScanner _deviceScanner;
    private readonly UnitScanner _unitScanner;
#pragma warning restore IDISP006

    public ScanAddress[] IpAddresses { get; private set; } = [];

    public bool CanStartDeviceScan => IpAddresses.Any(a => a.IsSelected);
    public bool DeviceScannerActive => _deviceScanner.IsActive;
    public bool UnitScannerActive => _unitScanner.IsActive;
    public int Progress { get; private set; }
    public IList<ModbusDeviceModel> Devices { get; private set; } = new List<ModbusDeviceModel>();
    public ModbusDeviceModel? SelectedDevice { get; private set; }

    
    public bool CanStartUnitScan => Devices.FirstOrDefault(d => d.IsSelected) != null;
    
    
    public ScanVm(ILogger logger, AppSession session)
    : base(session)
    {
        _logger = logger;
        _deviceScanner = new DeviceScanner();
        _unitScanner = new UnitScanner(logger);
    }

    public override void OnDispose()
    {
        _deviceScanner.Terminate();
        _deviceScanner.Dispose();
    }

    public override void OnLoad()
    {
        IpAddresses = _deviceScanner.IpAddresses
            .Select(ip => new ScanAddress(ip))
            .ToArray();
    }

    [ActionMethod]
    public void SelectIpAddress(string ipAddress, bool selected)
    {
        var addr = IpAddresses.FirstOrDefault(a => string.Equals(a.IpAddress, ipAddress, System.StringComparison.OrdinalIgnoreCase));
        if (addr != null)
        {
            addr.IsSelected = selected;
        }
    }

    [ActionMethod]
    public void SelectDevice(string deviceId)
    {
        foreach (var device in Devices)
        {
            device.Select(string.Equals(device.Id, deviceId, System.StringComparison.OrdinalIgnoreCase));
        }
        SelectedDevice = Devices.FirstOrDefault(d => string.Equals(d.Id, deviceId, System.StringComparison.OrdinalIgnoreCase));
    }

    [ActionMethod]
    public void AddSelectedDevice()
    {
        var device = Devices.FirstOrDefault(a => a.IsSelected);
        if (device == null) return;
        
        AddDevice(device.Id);
    }
    
    [ActionMethod]
    public void AddDevice(string deviceId)
    {
        var device = Devices.FirstOrDefault(a => string.Equals(a.Id, deviceId, System.StringComparison.OrdinalIgnoreCase));
        if (device == null) return;
        
        var devices = Session["Devices"] as List<ModbusDeviceModel> ?? [];
        devices.Add(device);
        Session["Devices"] = devices;
        NavigateTo("explorer");
    }

    [ActionMethod]
    public async Task StartUnitScan()
    {
        var device = Devices.FirstOrDefault(d => d.IsSelected);
        if (device == null) return;

        if (!IPAddress.TryParse(device.Parameters.IPAddress, out var addr)) return;
        
        await _unitScanner.ScanUnits(addr, device.Parameters.IPPort).ConfigureAwait(false);
        
    }

    [ActionMethod]
    public void StartDeviceScan()
    {
        Progress = 0;
        Devices.Clear();
        
        var addresses = IpAddresses
            .Where(a => a.IsSelected)
            .Select(a => a.Address)
            .ToArray();
        
        _deviceScanner.StartScanAddresses(addresses);
        _deviceScanner.Progress += DeviceScannerOnProgress;
        _deviceScanner.Found += DeviceScannerOnFound;
        _deviceScanner.Done += DeviceScannerOnDone;
    }

    [ActionMethod]
    public void StopDeviceScan()
    {
        if (!_deviceScanner.IsActive) return;
        
        _deviceScanner.Terminate();
        DeviceScannerOnDone();
    }

    private void DeviceScannerOnProgress(int progress)
    {
        _logger.LogTrace("ScannerOnProgress: {Progress}%", progress);
        Progress = progress;
        NotifyPropertyChanged(nameof(Progress));
        Session.UpdatePropertiesImmediately();
    }
    private void DeviceScannerOnDone()
    {
        _logger.LogTrace("ScannerOnDone");
        _deviceScanner.Progress -= DeviceScannerOnProgress;
        _deviceScanner.Found -= DeviceScannerOnFound;
        _deviceScanner.Done -= DeviceScannerOnDone;
        
        NotifyAllPropertiesChanged();
        Session.UpdatePropertiesImmediately();
    }

    private void DeviceScannerOnFound(ModbusDeviceModel deviceModel)
    {
        _logger.LogTrace("ScannerOnFound: {Device}", deviceModel.Parameters.ToString());
        Devices.Add(deviceModel);
        Session.UpdatePropertyImmediately(nameof(Devices));
    }


    [ActionMethod]
    public void PeekValue()
    {
        if (SelectedDevice == null) return;
        
        Session["SelectedDevice"] = SelectedDevice;
        NavigateTo("peek");
    }


}