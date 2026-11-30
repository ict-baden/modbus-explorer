using System;

namespace ModbusExplorer.ViewModels;

public class FlagBitVm
{
    public string Id { get; private set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public int Bit { get; set; }
    public bool Value { get; set; }
}