namespace ModbusExplorer.ViewModels;

public class ModbusDevice : ModbusItem
{
    public ModbusDevice(ModbusDeviceModel deviceModel)
    {
        DeviceModel = deviceModel;
        Icon = deviceModel.IsServer ? "fa-solid fa-server" : "fab fa-elementor";
        var name = string.IsNullOrEmpty(deviceModel.Name)
            ? deviceModel.Parameters.ToString()
            : $"{deviceModel.Name} - {deviceModel.Parameters}";
        Name = deviceModel.IsServer 
            ? $"Server: {name}" 
            : $"Client: {name}";
    }
}