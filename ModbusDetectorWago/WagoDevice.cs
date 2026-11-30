using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using IctBaden.Framework.Tron;

namespace ModbusDetectorWago;

public sealed class WagoDevice : IDisposable
{
    HttpClient _client = new HttpClient();

    public async Task<string> Detect(IPAddress ipAddress)
    {
        if (!await IsListeningOn(ipAddress, 2455))
        {
            Trace.TraceInformation("DetectorWago: Not listening on CODESYS port");
            return string.Empty;
        }
        if (!await IsListeningOn(ipAddress, 80))
        {
            Trace.TraceInformation("DetectorWago: Not listening on HTTP port");
            return string.Empty;
        }

        var deviceInfo = WagoService.QueryDeviceInfo(ipAddress.ToString());
        if (deviceInfo != null)
        {
            return $"WAGO {deviceInfo.OrderNumber}";
        }

        var device = GetModelFromDeviceWebsite(ipAddress);
        if (string.IsNullOrEmpty(device))
        {
            Trace.TraceInformation("DetectorWago: No device name found on device website");
            return string.Empty;
        }
            
        return device;
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    private async Task<bool> IsListeningOn(IPAddress ipAddress, int port)
    {
        try
        {
            using var client = new TcpClient(AddressFamily.InterNetwork);
            await Task.WhenAny(new[]
            {
                client.ConnectAsync(ipAddress, port),
                Task.Delay(2000)
            });
            return client.Connected;
        }
        catch (Exception ex)
        {
            TronTrace.TraceError(ex.Message);
        }
        return false;
    }
        
    private string GetModelFromDeviceWebsite(IPAddress ipAddress)
    {
        try
        {
            var index = _client.GetStringAsync($"http://{ipAddress}").Result;
            if (string.IsNullOrEmpty(index)) return string.Empty;

            if (!index.Contains("WAGO")) return string.Empty;

            var state = _client.GetStringAsync($"http://{ipAddress}/webserv/cplcfg/state.ssi").Result;
            if (string.IsNullOrEmpty(state)) return string.Empty;

            state = state.Replace('\r', ' ').Replace('\n', ' ');
            var findOrderNumber = new Regex(@"<td>Order number\s*</td>\s*<td>\s*([0-9\/\-]+)\s*</td>")
                .Match(state);
            if(!findOrderNumber.Success) return string.Empty;
            var orderNumber = findOrderNumber.Groups[1].Value;
            return $"WAGO {orderNumber}";
        }
        catch (Exception ex)
        {
            TronTrace.TraceError(ex.Message);
        }
        return string.Empty;
    }

}