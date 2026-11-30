// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable UnusedMember.Global

using System;
using System.Collections.Generic;
using System.Linq;
using IctBaden.Framework.Types;
using IctBaden.Modbus;
// ReSharper disable MemberCanBePrivate.Global

// ReSharper disable AutoPropertyCanBeMadeGetOnly.Local
// ReSharper disable PropertyCanBeMadeInitOnly.Global

namespace ModbusExplorer.ViewModels;

public sealed class ModbusItemVm
{
    public readonly string DeviceId;
    public readonly ModbusItemModel ItemModel;

    public string Id { get; private set; } = Guid.NewGuid().ToString("N");
    public bool IsSelected { get; internal set; }
    public string CssClass => IsSelected ? "item-selected" : string.Empty;
    
    public string Group { get; private set; }
    public string Name { get; internal set; }
    public string Symbol { get; internal set; }
    public string Description { get; private set; }
    public uint FunctionCode { get; private set; }
    public string FunctionName { get; private set; }
    public uint Offset { get; private set; }
    public uint ModelOffset { get; private set; }
    public uint Address { get; private set; }
    public string AddressHex => $"{Address:X4}";
    public string Access { get; internal set; }
    public string DataType { get; private set; }
    public string Format { get; private set; }
    public readonly ushort[] RegisterValues;
    public string RawValue { get; internal set; }
    public ModbusExceptionCode ExceptionCode { get; private set; }

    public string ExceptionText => NamingConverter
        .KebabToPascalCase(NamingConverter.PascalToKebabCase(ExceptionCode.ToString()).Replace('-', ' '));

    public bool BitValue { get; private set; }
    public string Value { get; internal set; }

    public string ValueDescription
    {
        get
        {
            if (string.IsNullOrWhiteSpace(RawValue)) return string.Empty;

            var rawValue = UniversalConverter.ConvertTo<ulong>(RawValue);
            var size = ItemModel.Size > 0
                ? ItemModel.Size
                : ModbusValue.GetSize(ItemModel.DataType);
            if (size is > 0 and <= 4)
            {
                var hex = rawValue.ToString($"X{4 * size}")
                    .Chunk(4)
                    .Select(c => new string(c));
                return $"Raw value = {rawValue} (dec), {string.Join("_", hex)} (hex)";
            }

            var registerHex = RegisterValues
                .Select(registerValue => registerValue.ToString("X4"));
            return $"Raw value = {string.Join("_", registerHex)}";
        }
    }

    public string Unit { get; set; }
    public bool CanRead { get; set; }
    public bool CanWrite { get; set; }
    public bool IsEnum { get; set; }
    public bool IsFlags { get; set; }
    public bool IsBit { get; set; }
    public string[] EnumValues { get; set; }
    public FlagBitVm[] FlagValues { get; set; }

    public string ValueClass { get; set; }
    public bool IsException => ExceptionCode != ModbusExceptionCode.None;

    public ModbusItemVm(string deviceId)
        : this(new ModbusDeviceModel(), new ModbusUnitModel(), new ModbusItemModel(), "",
            ModbusExceptionCode.None, [], 0)
    {
        DeviceId = deviceId;
    }

#pragma warning disable MA0051
    public ModbusItemVm(ModbusDeviceModel device, ModbusUnitModel unitModel, ModbusItemModel item, string group,
        ModbusExceptionCode exceptionCode, ushort[] registers, ulong rawValue)
    {
        DeviceId = device.Id;
        ItemModel = item;

        var isNaN = ModbusValue.IsNaN(registers, item.DataType, item.DataFormat);
        var isServer = device.IsServer;
        var isWriteOnly = item.Access == ModbusDataAccess.WO && !isServer;

        var flagValues = new List<FlagBitVm>();
        if (item.DataFormat == ModbusDataFormat.FLAGS)
        {
            foreach (var flag in item.Values)
            {
                var bit = (int)flag.Value;
                var mask = (ulong)1 << bit;
                flagValues.Add(new FlagBitVm
                {
                    Name = flag.Key,
                    Bit = bit,
                    Value = (rawValue & mask) != 0
                });
            }
        }

        Name = item.Name;
        Symbol = item.Id;
        Group = group;
        Description = item.Description;
        FunctionCode = item.Function;
        var fnCode = new ValidatedEnum<ModbusFunctionCode>(item.Function).Enumeration;
        FunctionName = NamingConverter
            .KebabToPascalCase(NamingConverter.PascalToKebabCase(fnCode.ToString()).Replace('-', ' '));
        Offset = unitModel.Offset;
        ModelOffset = item.Address;
        Address = (ushort)(item.Address + unitModel.Offset);
        Access = isServer
            ? item.Access == ModbusDataAccess.RO ? nameof(ModbusDataAccess.RW) : nameof(ModbusDataAccess.RO)
            : item.Access.ToString();
        Format = item.DataFormat.ToString();
        DataType = item.DataType.ToString();
        if (item.DataType == ModbusDataType.@string)
        {
            DataType += $"[{item.Size}]";
        }

        Unit = isNaN && !isWriteOnly ? string.Empty : item.Unit;
        ValueClass = isNaN || isWriteOnly ? "value_nan" : string.Empty;
        CanRead = !isWriteOnly;
        CanWrite = isServer
            ? item.Access == ModbusDataAccess.RO
            : item.Access != ModbusDataAccess.RO;
        IsEnum = item.DataFormat == ModbusDataFormat.ENUM;
        IsFlags = item.DataFormat == ModbusDataFormat.FLAGS;
        IsBit = item.DataType == ModbusDataType.bit;
        EnumValues = item.Values.Select(e => e.Key).ToArray();
        FlagValues = flagValues.ToArray();

        ExceptionCode = exceptionCode;
        RegisterValues = registers;
        RawValue = registers.Length == 0
            ? isWriteOnly ? string.Empty : "FAILED"
            : isWriteOnly
                ? item.CurrentValue
                : rawValue.ToString();
        BitValue = rawValue != 0;
        Value = registers.Length == 0
            ? isWriteOnly ? string.Empty : "FAILED"
            : isWriteOnly
                ? item.CurrentValue
                : FormatDisplayValue(item, registers);
    }
#pragma warning restore MA0051

    private static string FormatDisplayValue(ModbusItemModel item, ushort[] registers)
    {
        var text = ModbusValue.Format(registers, item.DataType, item.DataFormat, item.Values);
        if (item.DataFormat == ModbusDataFormat.FLAGS)
        {
            text = text.Replace("1", "<b class='hi-lite'>1</b>");
        }
        return text;
    }
}