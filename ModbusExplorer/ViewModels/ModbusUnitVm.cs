namespace ModbusExplorer.ViewModels;

public class ModbusUnitVm : ModbusItem
{
    public ModbusUnitVm(ModbusDeviceModel deviceModel, ModbusUnitModel unitModel)
    {
        DeviceModel = deviceModel;
        UnitModel = unitModel;
        Icon = "fa-solid fa-square-poll-horizontal";
        Name = $"#{UnitModel.Id}";
        if (!string.IsNullOrEmpty(unitModel.Name))
        {
            Name += $": {unitModel.Name}";
        }
    }
}