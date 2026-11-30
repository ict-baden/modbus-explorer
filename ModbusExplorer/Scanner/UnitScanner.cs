using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Threading.Tasks;
using IctBaden.Modbus;
using Microsoft.Extensions.Logging;
// ReSharper disable CollectionNeverQueried.Global
// ReSharper disable MemberCanBePrivate.Global

namespace ModbusExplorer;

[SuppressMessage("Design", "MA0016:Prefer using collection abstraction instead of implementation")]
public class UnitScanner
{
    private readonly ILogger _logger;
    public readonly List<int> FoundUnits = [];
    public bool IsActive { get; private set; }
    
    public UnitScanner(ILogger logger)
    {
        _logger = logger;
    }

    public async Task ScanUnits(IPAddress address, int port)
    {
        IsActive = true;
        
        var parameters = new ModbusConnectionParameters(address, (ushort)port, ModbusType.Tcp);
        var options = new ModbusClientOptions { CheckConnection = false, Retries = 1 };
        using var client = new ModbusTcpClient(_logger, options, "UnitScanner");

        for (var unit = 1; unit < 255; unit++)
        {
            using var device = await client.Connect(parameters, (byte)unit).ConfigureAwait(false);
            var result = await device.ReadHoldingRegisters(0, 1).ConfigureAwait(false);
            if (result.Success || result.ModbusExceptionCode == ModbusExceptionCode.IllegalDataAddress)
            {
                FoundUnits.Add(unit);
            }
        }

        IsActive = false;
    }
    
}