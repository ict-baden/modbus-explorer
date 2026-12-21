using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using IctBaden.Framework.Tron;

namespace ModbusDetectorSma;

public sealed class SmaDevice : IDisposable
{
    private readonly HttpClient _client;
    private readonly HttpClientHandler _handler;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public SmaDevice()
    {
        _handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };
        _client = new HttpClient(_handler);
    }

    public void Dispose()
    {
        _client.Dispose();
        _handler.Dispose();
    }
    
    public async Task<string> Detect(IPAddress ipAddress)
    {
        if (!await IsListeningOn(ipAddress, 80))
        {
            Trace.TraceInformation("DetectorSma: Not listening on HTTP port");
            return string.Empty;
        }

        var device = await GetModelFromDeviceWebsite(ipAddress);
        if (string.IsNullOrEmpty(device))
        {
            Trace.TraceInformation("DetectorSma: No device name found on device website");
            return string.Empty;
        }

        return device;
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

    private async Task<string> GetModelFromDeviceWebsite(IPAddress ipAddress)
    {
        try
        {
            using var resources = await _client.GetAsync($"http://{ipAddress}/data/l10n/de-DE.json");
            if (resources.StatusCode != HttpStatusCode.OK) return string.Empty;

            var resourceData = await resources.Content.ReadAsStringAsync();
            if (!resourceData.Contains("SMA")) return string.Empty;

            string? tag;
            using var emptyJson = new StringContent("{}");
            using var session = await _client.PostAsync($"http://{ipAddress}/dyn/sessionCheck.json", emptyJson);
            var sessionData = await session.Content.ReadAsStringAsync();
            using (var json = JsonSerializer.Deserialize<JsonDocument>(sessionData))
            {
                if (json == null) return string.Empty;

                var typ = json.RootElement.GetProperty("typ");
                tag = typ.GetProperty("tag").GetString();
                if (tag == null) return string.Empty;
            }

            using (var json = JsonSerializer.Deserialize<JsonDocument>(resourceData, JsonOptions))
            {
                if (json == null) return string.Empty;

                var device = json.RootElement.GetProperty(tag).ToString();
                return string.IsNullOrEmpty(device) ? string.Empty : device.ToUpperInvariant();
            }
        }
        catch (Exception ex)
        {
            TronTrace.TraceError(ex.Message);
        }

        return string.Empty;
    }
}