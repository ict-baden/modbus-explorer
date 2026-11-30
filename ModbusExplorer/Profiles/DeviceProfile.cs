using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable UnusedMember.Global
// ReSharper disable CollectionNeverUpdated.Global
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global

namespace ModbusExplorer;

[SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation")]
public class DeviceProfile
{
    public string Name { get; set; } = string.Empty;
    public string ProductUrl { get; set; } = string.Empty;
    public string OrderNumber { get; set; } = string.Empty;
    public string DocumentationUrl { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;

    public List<ModbusUnitModel> Units { get; set; } = new();

}