using System.Net;
using IctBaden.Modbus;
using Microsoft.Extensions.Logging.Abstractions;
using ModbusExplorer.Server;
using ModbusExplorer.ViewModels;

namespace ModbusExplorer.Test;

public class ProfileModbusServerTests
{
    [Fact]
    public async Task ProfileServerServesHoldingRegisters()
    {
        var profile = new DeviceProfile { Name = "TestServer" };
        profile.Units.Add(new ModbusUnitModel(
        [
            new ModbusItemModel
            {
                Name = "Voltage",
                Address = 100,
                Function = (byte)ModbusFunctionCode.ReadHoldingRegisters,
                DataType = ModbusDataType.U16,
                DataFormat = ModbusDataFormat.RAW,
                Access = ModbusDataAccess.RW,
                CurrentValue = "4660"
            },
            new ModbusItemModel
            {
                Name = "Input",
                Address = 200,
                Function = (byte)ModbusFunctionCode.ReadInputRegisters,
                DataType = ModbusDataType.U16,
                DataFormat = ModbusDataFormat.RAW,
                Access = ModbusDataAccess.RO,
                CurrentValue = "7"
            }
        ])
        {
            Id = 1,
            Name = "Unit"
        });

        ProfileModbusServer? server = null;
        ModbusConnectionParameters? parameters = null;
        var error = string.Empty;
        for (var port = 25000; port < 25030 && server == null; port++)
        {
            parameters = new ModbusConnectionParameters(IPAddress.Loopback, (ushort)port, ModbusType.Tcp);
            ProfileModbusServer.TryStart(
                NullLogger.Instance,
                "test",
                parameters,
                profile,
                0,
                out server,
                out error);
        }

        Assert.NotNull(server);
        Assert.NotNull(parameters);
        using (server)
        {
            var options = new ModbusClientOptions { Retries = 1, ResponseTimeout = 1000 };
            using var client = new ModbusTcpClient(NullLogger.Instance, options, "test");
            using var connected = await client.Connect(parameters, 1);
            Assert.True(connected.WaitConnected(TimeSpan.FromSeconds(3)), string.IsNullOrEmpty(error) ? client.LastError : error);

            var read = await connected.ReadHoldingRegisters(100, 1);
            Assert.True(read.Success, read.Errors);
            Assert.Equal((ushort)4660, read.Registers[0]);

            var written = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void OnWrote(object? sender, EventArgs e) => written.TrySetResult();
            profile.Units[0].ClientWrote += OnWrote;
            var write = await connected.WriteRegisters(100, [0x1234]);
            Assert.True(write.Success, write.Errors);
            await written.Task.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
            profile.Units[0].ClientWrote -= OnWrote;

            var local = profile.Units[0].LocalAccess;
            Assert.NotNull(local);
            var served = await local.ReadHoldingRegisters(100, 1);
            Assert.True(served.Success, served.Errors);
            Assert.Equal((ushort)0x1234, served.Registers[0]);

            var input = await connected.ReadInputRegisters(200, 1);
            Assert.True(input.Success, input.Errors);
            Assert.Equal((ushort)7, input.Registers[0]);

            var memory = profile.Units[0].LocalMemory;
            Assert.NotNull(memory);
            Assert.True(memory.SetInputRegisters(200, [9]));
            input = await connected.ReadInputRegisters(200, 1);
            Assert.True(input.Success, input.Errors);
            Assert.Equal((ushort)9, input.Registers[0]);

            var device = new ModbusDeviceModel { Server = server, Parameters = parameters };
            var unit = profile.Units[0];
            var clientWritable = new ModbusItemVm(device, unit, unit.Items[0], "", ModbusExceptionCode.None, [1], 1);
            var clientReadOnly = new ModbusItemVm(device, unit, unit.Items[1], "", ModbusExceptionCode.None, [9], 9);
            Assert.False(clientWritable.CanWrite);
            Assert.Equal(nameof(ModbusDataAccess.RO), clientWritable.Access);
            Assert.True(clientReadOnly.CanWrite);
            Assert.Equal(nameof(ModbusDataAccess.RW), clientReadOnly.Access);
        }
    }
}
