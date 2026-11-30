using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using IctBaden.Framework.Logging;
using IctBaden.Modbus;
using ModbusExplorer.ViewModels;

// ReSharper disable PropertyCanBeMadeInitOnly.Global

// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global

namespace ModbusExplorer;

// ReSharper disable once ClassNeverInstantiated.Global
[SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation")]
public class ModbusUnitModel
{
    public byte Id { get; set; }
    public string Name { get; set; } = string.Empty;
    
    /// [ms] Delay prior to sending request  
    public int PreRequestDelay { get; set; }
    /// [ms] Timeout waiting for response  
    public int ResponseTimeout { get; set; } = 1000;
    public ushort Offset { get; set; }
    /// Explicit size if not 0 
    public ushort Size { get; set; }
    public List<ModbusItemModel> Items { get; set; } = [];

    /// <summary>
    /// In-process data of a profile server. Reads and writes stay local.
    /// </summary>
    [JsonIgnore]
    public IDataAccess? LocalAccess { get; set; }

    /// <summary>
    /// Writable image behind <see cref="LocalAccess"/>. Input registers and discrete inputs are updated here.
    /// </summary>
    [JsonIgnore]
    public InMemoryDataModel? LocalMemory { get; set; }

#pragma warning disable MA0046
    /// <summary>
    /// Raised when a Modbus client successfully writes coils or registers of this unit.
    /// </summary>
    public event EventHandler? ClientWrote;
#pragma warning restore MA0046

    internal void RaiseClientWrote() => ClientWrote?.Invoke(this, EventArgs.Empty);

    public ModbusUnitModel()
    {
        // for deserialization only
    }
    public ModbusUnitModel(List<ModbusItemModel> items)
    {
        Items = items;
    }

    public async Task<List<ModbusItemVm>> PeekData(ConnectedUnit device)
    {
        var data = new List<ModbusItemVm>();
        var deviceId = $"{device.Parameters} #{Id}";

        var result = await device.ReadCoils(0, 16).ConfigureAwait(false);
        var coils = result.Success ? result.Coils : []; 
        data.Add(new ModbusItemVm(deviceId)
        {
            Name = $"[{(int)ModbusFunctionCode.ReadCoils}] Coils",
            Access = nameof(ModbusDataAccess.RO),
            Value = coils.Length != 0
                ? string.Join(" ", coils.Select(c => c ? "1" : "0"))
                : "not supported"
        });
        result = await device.ReadHoldingRegisters(0, 16).ConfigureAwait(false);
        var holdingRegisters = result.Success ? result.Registers : []; 
        data.Add(new ModbusItemVm(deviceId)
        {
            Name = $"[{(int)ModbusFunctionCode.ReadHoldingRegisters}] Registers",
            Access = nameof(ModbusDataAccess.RO),
            Value = holdingRegisters.Length != 0
                ? string.Join(" ", holdingRegisters.Select(r => $"{r:X4}"))
                : "not supported"
        });
        result = await device.ReadInputRegisters(0, 16).ConfigureAwait(false);
        var inputRegisters = result.Success ? result.Registers : [];
        data.Add(new ModbusItemVm(deviceId)
        {
            Name = $"[{(int)ModbusFunctionCode.ReadInputRegisters}] Inputs",
            Access = nameof(ModbusDataAccess.RO),
            Value = inputRegisters.Length != 0
                ? string.Join(" ", inputRegisters.Select(r => $"{r:X4}"))
                : "not supported"
        });
        return data;
    }

#pragma warning disable MA0051
    public async Task<IDataAccess> GetCachedData(IDataAccess device, ushort offset)
#pragma warning restore MA0051
    {
        var inputDiscretes = new RegionCollection();
        var coilStates = new RegionCollection();
        var inputRegisters = new RegionCollection();
        var holdingRegisters = new RegionCollection();

        foreach (var item in Items)
        {
            var size = item.Size > 0
                ? item.Size
                : ModbusValue.GetSize(item.DataType);

            if ((ModbusFunctionCode)item.Function == ModbusFunctionCode.ReadInputRegisters)
            {
                var prev = inputRegisters.FirstOrDefault(r => item.Address == r.Address + r.Size);
                if (prev != null)
                {
                    prev.Size += size;
                }
                else
                {
                    prev = inputRegisters.FirstOrDefault(r => item.Address == r.Address + r.Size + 1);
                    if (prev != null)
                    {
                        prev.Size += (ushort)(size + 1);
                    }
                    else
                    {
                        inputRegisters.Add(new Region(item.Address, size));
                    }
                }
            }
            else if ((ModbusFunctionCode)item.Function == ModbusFunctionCode.ReadHoldingRegisters || 
                     (ModbusFunctionCode)item.Function == ModbusFunctionCode.WriteSingleRegister || 
                     (ModbusFunctionCode)item.Function == ModbusFunctionCode.WriteMultipleRegisters)
            {
                var prev = holdingRegisters.FirstOrDefault(r => item.Address == r.Address + r.Size);
                if (prev != null)
                {
                    prev.Size += size;
                }
                else
                {
                    prev = holdingRegisters.FirstOrDefault(r => item.Address == r.Address + r.Size + 1);
                    if (prev != null)
                    {
                        prev.Size += (ushort)(size + 1);
                    }
                    else
                    {
                        holdingRegisters.Add(new Region(item.Address, size));
                    }
                }
            }
            else if ((ModbusFunctionCode)item.Function == ModbusFunctionCode.ReadDiscreteInputs)
            {
                var prev = inputDiscretes.FirstOrDefault(r => item.Address == r.Address + r.Size);
                if (prev != null)
                {
                    prev.Size += size;
                }
                else
                {
                    prev = inputDiscretes.FirstOrDefault(r => item.Address == r.Address + r.Size + 1);
                    if (prev != null)
                    {
                        prev.Size += (ushort)(size + 1);
                    }
                    else
                    {
                        inputDiscretes.Add(new Region(item.Address, size));
                    }
                }
            }
            else if ((ModbusFunctionCode)item.Function == ModbusFunctionCode.ReadCoils || 
                     (ModbusFunctionCode)item.Function == ModbusFunctionCode.WriteSingleCoil || 
                     (ModbusFunctionCode)item.Function == ModbusFunctionCode.WriteMultipleCoils)
            {
                var prev = coilStates.FirstOrDefault(r => item.Address == r.Address + r.Size);
                if (prev != null)
                {
                    prev.Size += size;
                }
                else
                {
                    prev = coilStates.FirstOrDefault(r => item.Address == r.Address + r.Size + 1);
                    if (prev != null)
                    {
                        prev.Size += (ushort)(size + 1);
                    }
                    else
                    {
                        coilStates.Add(new Region(item.Address, size));
                    }
                }
            }
            else
            {
                Debugger.Break();
                throw new NotSupportedException();
            }
        }

        var logger = Logger.DefaultFactory.CreateLogger("ModbusUnitModel");
        var model = new SeparateDataModel(
            new DataBlock
            {
                Offset = (ushort)(inputDiscretes.Count != 0
                    ? inputDiscretes.Min(i => i.Address)
                    : 0), 
                Size = (ushort)(inputDiscretes.Count != 0
                    ? inputDiscretes.Max(i => i.Address + i.Size)
                    : 0)
            },
            new DataBlock
            {
                Offset = (ushort)(coilStates.Count != 0
                    ? coilStates.Min(i => i.Address)
                    : 0),
                Size = (ushort)(coilStates.Count != 0
                    ? coilStates.Max(i => i.Address + i.Size)
                    : 0)
            },
            new DataBlock
            {
                Offset = (ushort)(inputRegisters.Count != 0
                    ? inputRegisters.Min(i => i.Address)
                    : 0),
                Size = (ushort)(inputRegisters.Count != 0
                    ? inputRegisters.Max(i => i.Address + i.Size)
                    : 0)
            },
            new DataBlock
            {
                Offset = (ushort)(holdingRegisters.Count != 0
                    ? holdingRegisters.Min(i => i.Address)
                    : 0),
                Size = (ushort)(holdingRegisters.Count != 0
                    ? holdingRegisters.Max(i => i.Address + i.Size)
                    : 0)
            }
        );
        var dataModel = new InMemoryDataModel(logger, model);

        foreach (var region in inputRegisters)
        {
            await Task.Delay(PreRequestDelay).ConfigureAwait(false);
            var result = await device.ReadInputRegisters((ushort)(region.Address + offset), region.Size).ConfigureAwait(false);
            if (!result.Success) return device;
            dataModel.SetInputRegisters(region.Address, result.Registers);
        }

        foreach (var region in holdingRegisters)
        {
            await Task.Delay(PreRequestDelay).ConfigureAwait(false);
            var result = await device.ReadHoldingRegisters((ushort)(region.Address + offset), region.Size).ConfigureAwait(false);
            if (!result.Success) return device;
            await dataModel.WriteRegisters(region.Address, result.Registers).ConfigureAwait(false);
        }

        foreach (var region in coilStates)
        {
            await Task.Delay(PreRequestDelay).ConfigureAwait(false);
            var result = await device.ReadCoils((ushort)(region.Address + offset), region.Size).ConfigureAwait(false);
            if (!result.Success) return device;
            await dataModel.WriteCoils(region.Address, result.Coils).ConfigureAwait(false);
        }

        foreach (var region in inputDiscretes)
        {
            await Task.Delay(PreRequestDelay).ConfigureAwait(false);
            var result = await device.ReadInputDiscretes((ushort)(region.Address + offset), region.Size).ConfigureAwait(false);
            if (!result.Success) return device;
            dataModel.SetInputDiscretes(region.Address, result.Coils);
        }

        return dataModel;
    }
}
