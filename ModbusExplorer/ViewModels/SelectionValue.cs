namespace ModbusExplorer.ViewModels;

public record SelectionValue(int Value, string Name)
{
    public override string ToString() => $"{Value}: {Name}";
}