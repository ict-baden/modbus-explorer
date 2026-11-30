using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using IctBaden.Framework.AppUtils;
using IctBaden.Framework.Tron;
using IctBaden.Modbus;

// ReSharper disable MemberCanBePrivate.Global

namespace ModbusExplorer;

public sealed class DeviceScanner : IDisposable
{
    private Task? _scanner;
    private CancellationTokenSource? _cancel;

    private readonly List<int> _scanPorts;
    private int _addressesToScan;
    private int _addressesScanned;

    // ReSharper disable once CollectionNeverQueried.Global
#pragma warning disable MA0016
    public List<ModbusDeviceModel> FoundDevices = [];
#pragma warning restore MA0016
    private int ScanProgress => _addressesScanned * 100 / _addressesToScan;
    public NetworkInterface[] NetworkInterfaces = [];
    public readonly IPAddress[] IpAddresses = [];

#pragma warning disable MA0046
    public event Action<ModbusDeviceModel>? Found;
    public event Action<int>? Progress;
    public event Action? Done;
#pragma warning restore MA0046

    public DeviceScanner()
        : this(502)
    {
        NetworkInterfaces = NetworkInterface
            .GetAllNetworkInterfaces()
            .Where(i => i.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                        i.OperationalStatus == OperationalStatus.Up)
            .ToArray();

        List<IPAddress> ipAddresses = [];
        foreach (var networkInterface in NetworkInterfaces)
        {
            var ipProperties = networkInterface.GetIPProperties();
            var addresses = ipProperties.DnsAddresses
                .Where(a => a.AddressFamily == AddressFamily.InterNetwork);
            if (SystemInfo.Platform != Platform.MacOSX)
            {
#pragma warning disable CA1416
                addresses = addresses.Concat(ipProperties.DhcpServerAddresses
                    .Where(a => a.AddressFamily == AddressFamily.InterNetwork));
#pragma warning restore CA1416
            }

            addresses = addresses.Concat(ipProperties.UnicastAddresses
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => a.Address));
            ipAddresses.AddRange(addresses);
        }

        IpAddresses = ipAddresses.ToArray();
    }

    public DeviceScanner(int port)
    {
        _scanPorts = [port];
    }

    public void StartScanNetworkInterfaces()
    {
        if (IsActive) return;

        FoundDevices = [];
        _addressesToScan = 10000;   // many...
        _addressesScanned = 0;

        _cancel?.Dispose();
        _cancel = new CancellationTokenSource();
        _scanner = new Task(ScannerNetworkInterfaces, _cancel.Token);
        _scanner.Start();
    }

    public void Terminate()
    {
        try
        {
            _cancel?.Cancel();
            _scanner?.Wait();
        }
        catch
        {
            // ignore
        }

        Cleanup();
    }

    public bool IsActive => _scanner != null;

    private void ScannerNetworkInterfaces()
    {
        TronTrace.PrintLine("Scanner NetworkInterfaces started");
        NetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
        var ifScanners = NetworkInterfaces
            .Select(i => Task.Run(() => ScanNetworkInterface(i)))
            .ToArray();
        Task.WaitAll(ifScanners, _cancel?.Token ?? CancellationToken.None);
        Done?.Invoke();
        _scanner = null;
        TronTrace.PrintLine("Scanner NetworkInterfaces done");
    }

    private void Cleanup()
    {
        try
        {
            _scanner?.Dispose();
            _cancel?.Dispose();
        }
        catch (Exception ex)
        {
            TronTrace.PrintLine(ex.Message);
        }
        finally
        {
            _scanner = null;
            _cancel = null;
        }
    }

    [SuppressMessage("Interoperability", "CA1416:Plattformkompatibilität überprüfen")]
    private void ScanNetworkInterface(NetworkInterface networkInterface)
    {
        TronTrace.PrintLine($"ScanNetworkInterface {networkInterface.Name} start");

        var ipProperties = networkInterface.GetIPProperties();

        var addresses = ipProperties.DnsAddresses
            .Where(a => a.AddressFamily == AddressFamily.InterNetwork);
        addresses = addresses.Concat(ipProperties.DhcpServerAddresses
            .Where(a => a.AddressFamily == AddressFamily.InterNetwork));
        addresses = addresses.Concat(ipProperties.UnicastAddresses
            .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
            .Select(a => a.Address));

        var addressScanners = addresses
            .SelectMany(GetNetRangeAddresses)
            .Distinct()
            .Select(a => Task.Run(() => ScanNetworkAddress(a)))
            .ToArray();

        Task.WaitAll(addressScanners, _cancel?.Token ?? CancellationToken.None);

        TronTrace.PrintLine($"ScanNetworkInterface {networkInterface.Name} done");
    }

    public void StartScanAddresses(IPAddress[] addresses)
    {
        TronTrace.PrintLine($"ScanAddresses {addresses} start");

        FoundDevices = [];
        _addressesToScan = addresses.Length * 254;
        _addressesScanned = 0;

        _cancel?.Dispose();
        _cancel = new CancellationTokenSource();
        _scanner = Task.Run(() =>
            {
                var addressScanners = addresses
                    .SelectMany(GetNetRangeAddresses)
                    .Distinct()
                    .Select(a => Task.Run(() => ScanNetworkAddress(a)))
                    .ToArray();

                Task.WaitAll(addressScanners, _cancel?.Token ?? CancellationToken.None);
                
            }, _cancel.Token)
            .ContinueWith(_ =>
            {
                _scanner = null;
                Done?.Invoke();
            });

        TronTrace.PrintLine($"ScanAddresses {addresses} done");
    }

    private static IEnumerable<IPAddress> GetNetRangeAddresses(IPAddress ipAddress)
    {
        var addressBytes = ipAddress.GetAddressBytes();
        return Enumerable.Range(1, 254)
            .Where(i => i != addressBytes[3])
            .Select(i => new IPAddress(new[] { addressBytes[0], addressBytes[1], addressBytes[2], (byte)i }))
            .ToArray();
    }

    public async Task ScanNetworkAddress(IPAddress address)
    {
        TronTrace.PrintLine($"ScanNetworkAddress {address}");

        foreach (var port in _scanPorts)
        {
            try
            {
                using var client = new TcpClient(AddressFamily.InterNetwork);
                await Task.WhenAny([
                    client.ConnectAsync(address, port),
                    Task.Delay(2000)
                ]).ConfigureAwait(true);
                if (client.Connected && !FoundDevices
                        .Any(d => Equals(d.Parameters.IPAddress.ToString(), address.ToString()) &&
                                  d.Parameters.IPPort == port))
                {
                    var found = new ModbusDeviceModel
                    {
                        Parameters = new ModbusConnectionParameters(address, (ushort)port, ModbusType.Tcp)
                    };
                    FoundDevices.Add(found);
                    Found?.Invoke(found);
                }

                client.Close();
            }
            catch (Exception ex)
            {
                TronTrace.PrintLine(ex.Message);
            }

            _addressesScanned++;
            Progress?.Invoke(ScanProgress);
        }
    }

    public void Dispose() => Terminate();
    
    
}