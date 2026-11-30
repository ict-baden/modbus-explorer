using System.Net;

namespace ModbusExplorer.ViewModels;

public class ScanAddress
{
    public readonly IPAddress Address;
    
    public bool IsSelected { get; set; }
    public string IpAddress { get; private set; }

    public ScanAddress(IPAddress address)
    {
        Address = address;
        IpAddress = address.ToString();
    }
}