using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Net;
using IctBaden.Modbus;
using IctBaden.Modbus.Udp;
using Microsoft.Extensions.Logging;

namespace ModbusExplorer.Server;

/// <summary>
/// Modbus TCP or UDP server whose register map comes from a device profile.
/// </summary>
public sealed class ProfileModbusServer : IDisposable
{
    public readonly IDisposable ModbusServer;
    private bool _disposed;

    private ProfileModbusServer(IDisposable modbusServer)
    {
        ModbusServer = modbusServer;
    }

    public static bool TryStart(
        ILogger logger,
        string name,
        ModbusConnectionParameters parameters,
        DeviceProfile profile,
        ushort addressOffset,
        [NotNullWhen(true)] out ProfileModbusServer? server,
        out string error)
    {
        server = null;
        error = string.Empty;

        if (parameters.ConnectionType is not (ModbusType.Tcp or ModbusType.Udp))
        {
            error = "Only TCP and UDP servers are supported";
            return false;
        }

        if (!IPAddress.TryParse(parameters.IPAddress, out var address))
        {
            error = "Invalid address";
            return false;
        }

        var duplicate = profile.Units
            .GroupBy(unit => unit.Id)
            .FirstOrDefault(group => group.Count() > 1);
        if (duplicate != null)
        {
            error = $"Profile contains duplicate unit id {duplicate.Key}";
            return false;
        }

        var units = new List<ModbusUnit>();
        foreach (var unitModel in profile.Units)
        {
            unitModel.Offset = addressOffset;
            if (!TryCreateUnit(logger, unitModel, out var unit, out error))
            {
                ClearLocalAccess(profile);
                return false;
            }

            unitModel.LocalAccess = unit;
            units.Add(unit);
        }

        var serverName = string.IsNullOrWhiteSpace(name) ? profile.Name : name;
        IDisposable? started = parameters.ConnectionType == ModbusType.Udp
            ? StartUdp(logger, serverName, address, parameters.IPPort, units, out error)
            : StartTcp(logger, serverName, address, parameters.IPPort, units, out error);

        if (started == null)
        {
            ClearLocalAccess(profile);
            return false;
        }

        server = new ProfileModbusServer(started);
        return true;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        ModbusServer.Dispose();
    }

    private static void ClearLocalAccess(DeviceProfile profile)
    {
        foreach (var unit in profile.Units)
        {
            unit.LocalAccess = null;
            unit.LocalMemory = null;
        }
    }

    private static bool TryCreateUnit(ILogger logger, ModbusUnitModel unitModel, out ModbusUnit unit, out string error)
    {
        unit = null!;
        if (!TryExclusiveEnd(unitModel, ModbusArea.Discrete, out var discreteEnd, out error) ||
            !TryExclusiveEnd(unitModel, ModbusArea.Coil, out var coilEnd, out error) ||
            !TryExclusiveEnd(unitModel, ModbusArea.Input, out var inputEnd, out error) ||
            !TryExclusiveEnd(unitModel, ModbusArea.Holding, out var holdingEnd, out error))
        {
            return false;
        }

        var size = Math.Max(Math.Max(discreteEnd, coilEnd), Math.Max(inputEnd, holdingEnd));
        var model = new UnifiedDataModel(0, (ushort)(size + 1));
        var memory = new InMemoryDataModel(logger, model);

        foreach (var item in unitModel.Items)
        {
            if (string.IsNullOrWhiteSpace(item.CurrentValue)) continue;
            if (!TrySeed(memory, unitModel, item, out error)) return false;
        }

        unitModel.LocalMemory = memory;
        var clientAccess = new ClientWriteAccess(memory, unitModel.RaiseClientWrote);
        unit = new ModbusUnit(clientAccess, unitModel.Id);
        return true;
    }

    private static bool TrySeed(InMemoryDataModel memory, ModbusUnitModel unitModel, ModbusItemModel item, out string error)
    {
        error = string.Empty;
        ushort[] words;
        try
        {
            words = ModbusValue.GetData(item.CurrentValue, item.DataType, item.DataFormat);
        }
        catch (Exception ex)
        {
            error = $"{item.Name}: {ex.Message}";
            return false;
        }

        var wireAddress = (ushort)(item.Address + unitModel.Offset);
        switch (Classify(item.Function))
        {
            case ModbusArea.Coil:
                memory.WriteCoils(wireAddress, words.Select(word => word != 0).ToArray()).GetAwaiter().GetResult();
                break;
            case ModbusArea.Discrete:
                memory.SetInputDiscretes(wireAddress, words.Select(word => word != 0).ToArray());
                break;
            case ModbusArea.Input:
                memory.SetInputRegisters(wireAddress, words);
                break;
            case ModbusArea.Holding:
                memory.WriteRegisters(wireAddress, words).GetAwaiter().GetResult();
                break;
            default:
                error = $"Function {item.Function} of '{item.Name}' is not supported";
                return false;
        }

        return true;
    }

    private static bool TryExclusiveEnd(ModbusUnitModel unitModel, ModbusArea area, out ushort end, out string error)
    {
        error = string.Empty;
        var last = 0;
        foreach (var item in unitModel.Items)
        {
            var itemArea = Classify(item.Function);
            if (itemArea == ModbusArea.None)
            {
                end = 0;
                error = $"Function {item.Function} of '{item.Name}' is not supported";
                return false;
            }

            if (itemArea != area) continue;

            var size = item.Size > 0 ? item.Size : ModbusValue.GetSize(item.DataType);
            if (size < 1) size = 1;

            var wireAddress = item.Address + unitModel.Offset;
            if (wireAddress < 0 || wireAddress + size > ushort.MaxValue)
            {
                end = 0;
                error = $"'{item.Name}' exceeds the Modbus address space";
                return false;
            }

            var itemEnd = wireAddress + size;
            if (itemEnd > last) last = itemEnd;
        }

        end = (ushort)last;
        return true;
    }

    private static ModbusArea Classify(byte function) => (ModbusFunctionCode)function switch
    {
        ModbusFunctionCode.ReadCoils or
            ModbusFunctionCode.WriteSingleCoil or
            ModbusFunctionCode.WriteMultipleCoils => ModbusArea.Coil,
        ModbusFunctionCode.ReadDiscreteInputs => ModbusArea.Discrete,
        ModbusFunctionCode.ReadInputRegisters => ModbusArea.Input,
        ModbusFunctionCode.ReadHoldingRegisters or
            ModbusFunctionCode.WriteSingleRegister or
            ModbusFunctionCode.WriteMultipleRegisters or
            ModbusFunctionCode.ReadWriteMultipleRegisters => ModbusArea.Holding,
        _ => ModbusArea.None
    };

    private static IDisposable? StartTcp(
        ILogger logger,
        string name,
        IPAddress address,
        ushort port,
        List<ModbusUnit> units,
        out string error)
    {
        var options = new ModbusTcpServerOptions
        {
            ServerAddress = address,
            Port = port,
            AllowList = [],
            DenyList = []
        };
        ModbusTcpServer? server = null;
        try
        {
            server = new ModbusTcpServer(name, logger, units.ToArray(), options);
            if (!server.Start())
            {
                error = $"Could not start TCP server on {address}:{port}. The port may already be in use.";
                return null;
            }

            error = string.Empty;
            var started = server;
#pragma warning disable IDISP003
            server = null;
#pragma warning restore IDISP003
            return started;
        }
        finally
        {
            server?.Dispose();
        }
    }

    private static IDisposable? StartUdp(
        ILogger logger,
        string name,
        IPAddress address,
        ushort port,
        List<ModbusUnit> units,
        out string error)
    {
        var options = new ModbusUdpServerOptions
        {
            ServerAddress = address,
            Port = port,
            AllowList = [],
            DenyList = []
        };
        ModbusUdpServer? server = null;
        try
        {
            server = new ModbusUdpServer(name, logger, units.ToArray(), options);
            if (!server.Start())
            {
                error = $"Could not start UDP server on {address}:{port}. The port may already be in use.";
                return null;
            }

            error = string.Empty;
            var started = server;
#pragma warning disable IDISP003
            server = null;
#pragma warning restore IDISP003
            return started;
        }
        finally
        {
            server?.Dispose();
        }
    }

    private enum ModbusArea
    {
        None,
        Coil,
        Discrete,
        Input,
        Holding
    }
}
