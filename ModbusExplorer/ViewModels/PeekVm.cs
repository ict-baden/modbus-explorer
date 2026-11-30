using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using IctBaden.Framework.Types;
using IctBaden.Modbus;
using IctBaden.Stonehenge.Core;
using IctBaden.Stonehenge.ViewModel;
using Microsoft.Extensions.Logging;
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global

namespace ModbusExplorer.ViewModels;

// ReSharper disable once UnusedType.Global
public class PeekVm : ActiveViewModel
{
    private readonly ILogger _logger;
    private ModbusDeviceModel _selectedDevice = new();

    public string Registers { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;

    public string UnitId { get; set; } = "1";
    public string Address { get; set; } = "40000";
    public string Size { get; set; } = "8";
    public bool IsString => Type == (int)ModbusDataType.@string; 
    
    public string DeviceName { get; private set; } = string.Empty;

    
    public SelectionValue[] AvailableTypes { get; private set; }
    public SelectionValue[] AvailableFormats { get; private set; }
    
    public int Type { get; set; }
    public int Format { get; set; }
    
    public PeekVm(ILogger logger, AppSession session)
        : base(session)
    {
        _logger = logger;
        
        AvailableTypes = Enum
            .GetValues(typeof(ModbusDataType))
            .Cast<ModbusDataType>()
            .Select(e => new SelectionValue((int)e, e.ToString()))
            .ToArray();
        
        AvailableFormats = Enum
            .GetValues(typeof(ModbusDataFormat))
            .Cast<ModbusDataFormat>()
            .Select(e => new SelectionValue((int)e, e.ToString()))
            .ToArray();
    }

    public override void OnLoad()
    {
        if (Session["SelectedDevice"] is not ModbusDeviceModel selectedDevice)
        {
            return;
        }
        
        _selectedDevice = selectedDevice;
        DeviceName = _selectedDevice.Info;
    }
    
    [ActionMethod]
    public async Task ReadHoldingRegister()
    {
        Registers = string.Empty;
        
        if (!ushort.TryParse(UnitId, out var unitId) || unitId > 254)
        {
            Message = "Invalid Unit ID";
            return;
        }

        if (!ulong.TryParse(Address, out var address) || address > 65534)
        {
            Message = "Invalid Address";
            return;
        }

        if (!ushort.TryParse(Size, out var size) || size > 64)
        {
            Message = "Invalid Size";
            return;
        }

        var type = new ValidatedEnum<ModbusDataType>(Type).Enumeration;
        var format = new ValidatedEnum<ModbusDataFormat>(Format).Enumeration;

        size = IsString ? size : ModbusValue.GetSize(type);

        var options = new ModbusClientOptions { Retries = 1 };
        using var client = new ModbusTcpClient(_logger, options, "Peek");

        using var device = await client.Connect(_selectedDevice.Parameters, (byte)unitId).ConfigureAwait(false);
        var result = await device.ReadHoldingRegisters((ushort)address, size).ConfigureAwait(false);

        if (result.Success)
        {
            Registers = string.Join(", ", result.Registers.Select(r => $"{r:X4}"));
            Message = ModbusValue.Format(result.Registers, type, format, new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase));
        }
        else
        {
            Message = result.ModbusExceptionCode.ToString();
        }
            
    }

    [ActionMethod]
    public void TypeChanged()
    {
        
    }

    [ActionMethod]
    public void Close()
    {
        NavigateTo("explorer");
    }
    
}