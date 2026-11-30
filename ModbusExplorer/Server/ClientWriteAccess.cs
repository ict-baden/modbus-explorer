using System;
using System.Threading.Tasks;
using IctBaden.Modbus;

namespace ModbusExplorer.Server;

/// <summary>
/// Forwards server data access and reports successful client writes.
/// </summary>
internal sealed class ClientWriteAccess : IDataAccess
{
    private readonly InMemoryDataModel _inner;
    private readonly Action _wrote;

    public ClientWriteAccess(InMemoryDataModel inner, Action wrote)
    {
        _inner = inner;
        _wrote = wrote;
    }

    public bool IsConnected => _inner.IsConnected;

    public Task Connect() => _inner.Connect();

    public Task<ModbusResult> ReadCoils(ushort offset, ushort count) =>
        _inner.ReadCoils(offset, count);

    public Task<ModbusResult> ReadInputDiscretes(ushort offset, ushort count) =>
        _inner.ReadInputDiscretes(offset, count);

    public Task<ModbusResult> ReadHoldingRegisters(ushort offset, ushort count) =>
        _inner.ReadHoldingRegisters(offset, count);

    public Task<ModbusResult> ReadInputRegisters(ushort offset, ushort count) =>
        _inner.ReadInputRegisters(offset, count);

    public Task<ModbusResult> ReportServerId() => _inner.ReportServerId();

    public Task<ModbusResult> ReadDeviceIdentification(ModbusReadDeviceIdCode readDeviceIdCode, byte objectId) =>
        _inner.ReadDeviceIdentification(readDeviceIdCode, objectId);

    public Task<ModbusResult> ReadFileRecord(ushort fileNumber, ushort startOffset, ushort length) =>
        _inner.ReadFileRecord(fileNumber, startOffset, length);

    public async Task<ModbusResult> WriteCoils(ushort offset, bool[] values)
    {
        var result = await _inner.WriteCoils(offset, values).ConfigureAwait(false);
        if (result.Success) Notify();
        return result;
    }

    public async Task<ModbusResult> WriteRegisters(ushort offset, ushort[] values)
    {
        var result = await _inner.WriteRegisters(offset, values).ConfigureAwait(false);
        if (result.Success) Notify();
        return result;
    }

    public async Task<ModbusResult> ReadWriteRegisters(ushort readOffset, ushort readCount, ushort writeOffset, ushort[] writeValues)
    {
        var result = await _inner.ReadWriteRegisters(readOffset, readCount, writeOffset, writeValues).ConfigureAwait(false);
        if (result.Success) Notify();
        return result;
    }

    public async Task<ModbusResult> WriteFileRecord(ushort fileNumber, ushort startOffset, ushort length, ushort[] data)
    {
        var result = await _inner.WriteFileRecord(fileNumber, startOffset, length, data).ConfigureAwait(false);
        if (result.Success) Notify();
        return result;
    }

    private void Notify()
    {
        try
        {
            _wrote();
        }
        catch (Exception)
        {
            // A listener must not break the Modbus response.
        }
    }
}
