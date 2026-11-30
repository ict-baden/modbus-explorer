namespace ModbusDetector;

public class DetectedDevice
{
    /// <summary>
    /// Result of the detection process
    /// </summary>
    public bool Detected { get; set; }

    /// <summary>
    /// Additional information about the detection process
    /// </summary>
    public string Message { get; set; } = string.Empty;

    // If the device detection was successful,
    // the following fields should be filled as known.
        
    /// <summary>
    /// Manufacturer of the found device
    /// </summary>
    public string Manufacturer { get; set; } = string.Empty;
    /// <summary>
    /// Model or order number of the device
    /// </summary>
    public string ModelNumber { get; set; } = string.Empty;
    /// <summary>
    /// If possible, the device's serial number
    /// </summary>
    public string SerialNumber { get; set; } = string.Empty;
    /// <summary>
    /// URL to the manufacturer's documentation
    /// </summary>
    public string DocumentationUrl { get; set; } = string.Empty;

    // To let the modbus client read or write the
    // registers in a useful way a device profile
    // can be given (file name)
        
    /// <summary>
    /// File name of a device profile (JSON)
    /// specifying the use and datatype of the registers 
    /// </summary>
    public string DeviceProfileFileName { get; set; } = string.Empty;
        
}