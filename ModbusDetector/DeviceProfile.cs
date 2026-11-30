namespace ModbusDetector;

public class DeviceProfile
{
    /// <summary>
    /// Modbus address of the register(s)
    /// </summary>
    public ulong Address { get; set; }
        
    // to be changed...
        
    public ModbusDataType DataType { get; set; }
    /// <summary>
    /// Due some vendors represent floating point values
    /// using scaled integer values, this can be specified here.
    /// (0.0 if not used) 
    /// </summary>
    public float ScalingFactor { get; set; }
        
    public string Unit { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
        
}