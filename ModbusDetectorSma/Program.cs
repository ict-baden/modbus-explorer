using System;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using IctBaden.Framework.Tron;

namespace ModbusDetectorSma;

internal static class Program
{
    private static async Task Main(string[] args)
    {
        TronTrace.OnPrint += Console.Write;
            
        if (!args.Any())
        {
            TronTrace.TraceError("ModbusDetectorSma: Missing command line parameter <IP-address>");
            Environment.Exit(1);
        }

        var ipAddress = IPAddress.Any;
        try
        {
            ipAddress = IPAddress.Parse(args[0]);
        }
        catch (Exception ex)
        {
            TronTrace.TraceError($"ModbusDetectorSma: Invalid IP-address: {ex.Message}");
            Environment.Exit(2);
        }

        TronTrace.TraceInformation($"ModbusDetectorSma: Starting SMA device detection at {ipAddress}");
        using var detector = new SmaDevice();
        var found = await detector.Detect(ipAddress);
        if (string.IsNullOrEmpty(found))
        {
            TronTrace.TraceInformation($"ModbusDetectorSma: No SMA device");
            Environment.Exit(3);
        }
            
        TronTrace.TraceInformation($"ModbusDetectorSma: SMA device = {found}");
        Environment.Exit(0);
    }
}