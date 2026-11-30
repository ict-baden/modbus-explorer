using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading.Tasks;
using IctBaden.Modbus;
using IctBaden.Modbus.Rtu;
using IctBaden.Modbus.Udp;
using Microsoft.Extensions.Logging;

// ReSharper disable UnusedMember.Global
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Local
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global

// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace ModbusExplorer.ViewModels;

[SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation")]
public sealed class ModbusContent : IDisposable
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Timestamp { get; private set; } = string.Empty;
    public string Duration { get; private set; } = string.Empty;

    public ConnectedUnit? Device { get; private set; }
    public List<ModbusItemVm> Data { get; set; } = [];

    private ModbusClient? _client;
    private readonly ILogger _logger;

    public ModbusContent(ILogger logger)
    {
        _logger = logger;
    }

    public void Dispose()
    {
        Device?.Dispose();
        Device = null;

        _client?.Dispose();
        _client = null;
    }

#pragma warning disable MA0051
    public async Task UpdateFromProfile(ModbusDeviceModel deviceModel, ModbusUnitModel unitModel)
#pragma warning restore MA0051
    {
        Data.Clear();

        var profile = deviceModel.Profile;
        if (profile == null) return;

        Title = $"{profile.Name} - Unit {unitModel.Id}";
        if (!string.IsNullOrEmpty(unitModel.Name))
        {
            Title += $" - {unitModel.Name}";
        }

        IDataAccess dataAccess;
        if (unitModel.LocalAccess != null)
        {
            dataAccess = unitModel.LocalAccess;
            Message = "Clients connected: ";
            if (deviceModel.Server?.ModbusServer is ModbusTcpServer modbusServer)
            {
                var clients = modbusServer.GetConnectedClients()
                    .Select(c => c.RemoteEndPoint);
                Message += string.Join(", ", clients);
            }
        }
        else
        {
            if (_client == null)
            {
                var options = new ModbusClientOptions
                {
                    Retries = 3,
                    ResponseTimeout = (ushort)unitModel.ResponseTimeout
                };
                _client = deviceModel.Parameters.ConnectionType switch
                {
                    ModbusType.Tcp => new ModbusTcpClient(_logger, options, "Explorer"),
                    ModbusType.TcpSecurity => new ModbusTcpClient(_logger, options, "Explorer"),
                    ModbusType.Udp => new ModbusUdpClient(_logger, options, "Explorer"),
                    ModbusType.Rtu => new ModbusRtuClient(_logger, options, "Explorer"),
#pragma warning disable MA0025
                    ModbusType.Ascii => throw new NotImplementedException(),
#pragma warning restore MA0025
#pragma warning disable MA0015
                    _ => throw new ArgumentOutOfRangeException(nameof(ModbusConnectionParameters.ConnectionType), @"Not implemented")
#pragma warning restore MA0015
                };
            }

            if (Device is not { IsConnected: true })
            {
                Device?.Disconnect();
                Device?.Dispose();
                Device = await _client.Connect(deviceModel.Parameters, unitModel.Id).ConfigureAwait(false);
                if (Device == null || !Device.WaitConnected(TimeSpan.FromSeconds(10)))
                {
                    var dt = DateTime.Now.ToString("g", System.Globalization.CultureInfo.CurrentUICulture);
                    var err = _client.LastError;
                    if (string.IsNullOrEmpty(err))
                    {
                        err = $"Failed to connect to {Device}";
                    }
                    Message = $"{dt}  -  {err}";
                    return;
                }
            }

            dataAccess = unitModel.Items.Count != 0 && Device.Parameters.ConnectionType is ModbusType.Tcp or ModbusType.TcpSecurity
                ? unitModel.GetCachedData(Device, unitModel.Offset).Result
                : Device;
            Message = string.Empty;
        }

        var duration = new Stopwatch();
        duration.Start();

        var group = string.Empty;
        var items = unitModel.Items;

        foreach (var item in items)
        {
            var exceptionCode = ModbusExceptionCode.None;

            var size = item.Size > 0
                ? item.Size
                : ModbusValue.GetSize(item.DataType);

            ushort[]? registers = null;
            var address = unitModel.LocalAccess != null
                ? (ushort)(item.Address + unitModel.Offset)
                : item.Address;
            if (item.Access != ModbusDataAccess.WO || unitModel.LocalAccess != null)
            {
                switch ((ModbusFunctionCode)item.Function)
                {
                    case ModbusFunctionCode.ReadInputRegisters:
                        var resultReadInputRegisters = await dataAccess.ReadInputRegisters(address, size).ConfigureAwait(false);
                        exceptionCode = resultReadInputRegisters.ModbusExceptionCode;
                        registers = resultReadInputRegisters.Registers;
                        break;
                    case ModbusFunctionCode.ReadHoldingRegisters:
                    case ModbusFunctionCode.WriteSingleRegister:
                    case ModbusFunctionCode.WriteMultipleRegisters:
                        var resultReadHoldingRegisters = await dataAccess.ReadHoldingRegisters(address, size).ConfigureAwait(false);
                        exceptionCode = resultReadHoldingRegisters.ModbusExceptionCode;
                        registers = resultReadHoldingRegisters.Registers;
                        break;
                    case ModbusFunctionCode.ReadCoils:
                    case ModbusFunctionCode.WriteSingleCoil:
                    case ModbusFunctionCode.WriteMultipleCoils:
                        var resultReadCoils = await dataAccess.ReadCoils(address, size).ConfigureAwait(false);
                        exceptionCode = resultReadCoils.ModbusExceptionCode;
                        registers = resultReadCoils.Coils
                            .Select(coil => (ushort)(coil ? 1 : 0))
                            .ToArray();
                        break;
                    case ModbusFunctionCode.ReadDiscreteInputs:
                        var resultReadInputDiscretes = await dataAccess.ReadInputDiscretes(address, size).ConfigureAwait(false);
                        exceptionCode = resultReadInputDiscretes.ModbusExceptionCode;
                        registers = resultReadInputDiscretes.Coils
                            .Select(coil => (ushort)(coil ? 1 : 0))
                            .ToArray();
                        break;
                }
            }

            ulong rawValue = 0;
            if (registers != null)
            {
                rawValue = ModbusValue.GetRawValue(registers);
            }

            Timestamp = DateTime.Now.ToString("G", System.Globalization.CultureInfo.CurrentUICulture);

            var data = new ModbusItemVm(deviceModel, unitModel, item,
                !string.Equals(item.Group, group, StringComparison.OrdinalIgnoreCase) ? item.Group : string.Empty,
                exceptionCode, registers ?? [], rawValue);
            Data.Add(data);
            group = item.Group;
        }
        
        duration.Stop();
        Duration = duration.ElapsedMilliseconds > 2000
            ? $"{duration.ElapsedMilliseconds / 1000:F3}s"
            : $"{duration.ElapsedMilliseconds}ms"; 
    }
}