using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using IctBaden.Modbus;
using ModbusExplorer.Server;

// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global
// ReSharper disable MemberCanBePrivate.Global

namespace ModbusExplorer;

[SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation")]
public class ModbusDeviceModel
{
    public string Id { get; } = Guid.NewGuid().ToString("N");
    public string Name { get; init; } = string.Empty;
    public string Info => Parameters.ToString();
    public ModbusConnectionParameters Parameters { get; init; } = new();

    public List<ModbusUnitModel> Units { get; } = [];
    public DeviceProfile? Profile { get; set; }

    /// <summary>
    /// Running profile server. Null for devices opened as clients.
    /// </summary>
    public ProfileModbusServer? Server { get; set; }

    public bool IsServer => Server != null;
    
    
    public string Class => IsSelected ? "tree-selected" : string.Empty;
    public bool IsSelected;
    public void Select(bool selected) => IsSelected = selected;
}