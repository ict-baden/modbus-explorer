using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using IctBaden.Framework.Tron;

namespace ModbusDetectorWago;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        TronTrace.OnPrint += Console.Write;
            
        if (!args.Any())
        {
            TronTrace.TraceError("ModbusDetectorWago: Missing command line parameter <IP-address>");
            Environment.Exit(1);
        }

        var ipAddress = IPAddress.Any;
        try
        {
            ipAddress = IPAddress.Parse(args[0]);
        }
        catch (Exception ex)
        {
            TronTrace.TraceError($"ModbusDetectorWago: Invalid IP-address: {ex.Message}");
            Environment.Exit(2);
        }

        TronTrace.TraceInformation($"ModbusDetectorWago: Starting WAGO device detection at {ipAddress}");
        using var detector = new WagoDevice();
        var found = await detector.Detect(ipAddress);
        if (string.IsNullOrEmpty(found))
        {
            TronTrace.TraceInformation("ModbusDetectorWago: No WAGO device");
            Environment.Exit(3);
        }
            
        TronTrace.TraceInformation($"ModbusDetectorWago: WAGO device = {found}");
        Environment.Exit(0);
    }
}