using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
// ReSharper disable CollectionNeverUpdated.Global
// ReSharper disable PropertyCanBeMadeInitOnly.Global

// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable CollectionNeverQueried.Global
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Local
// ReSharper disable MemberCanBePrivate.Global

namespace ModbusExplorer.ViewModels;

[SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation")]
public class ModbusItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;

        
    public ModbusContent? Content;
    public bool IsDevice => DeviceModel != null && UnitModel == null;
    public bool IsUnit => DeviceModel != null && UnitModel != null;

    public List<ModbusItem> Children { get; private set; } = [];

    public ModbusDeviceModel? DeviceModel;
    public ModbusUnitModel? UnitModel;

    public IEnumerable<ModbusItem> AllNodes()
    {
        yield return this;
        foreach (var node in Children.SelectMany(child => child.AllNodes()))
        {
            yield return node;
        }
    }

}