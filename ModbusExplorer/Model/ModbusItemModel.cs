using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using IctBaden.Modbus;
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global
// ReSharper disable CollectionNeverUpdated.Global

namespace ModbusExplorer;

[DebuggerDisplay("{Name}")]
[SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation")]
// ReSharper disable once ClassNeverInstantiated.Global
public class ModbusItemModel
{
    private ushort _size;
    public string Group { get; set; } = string.Empty;       
    public string Name { get; init; } = string.Empty;
    public string Id { get; init; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ushort Address { get; set; }

    /// Count of registers
    public ushort Size
    {
        get => _size > 0 ? _size : ModbusValue.GetSize(DataType);
        set => _size = value;
    }

    /// Function code to read value
    public byte Function { get; set; }
        
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ModbusDataType DataType { get; set; }
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ModbusDataFormat DataFormat { get; set; }
        
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public ModbusDataAccess Access { get; set; }
    public string Unit { get; set; } = string.Empty;

    [JsonConverter(typeof(ValuesArrayConverter))]
    public Dictionary<string, long> Values { get; set; } = new(System.StringComparer.Ordinal);

    public string CurrentValue { get; set; } = string.Empty;
  
}