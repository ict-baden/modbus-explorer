namespace ModbusDetector;

/// <summary>
/// Known used modbus data types
/// stored in one ore more 16bit registers 
/// </summary>
public enum ModbusDataType
{
    UInt16,
    UInt32,
    UInt64,
    Int16,
    Int32,
    Int64
}