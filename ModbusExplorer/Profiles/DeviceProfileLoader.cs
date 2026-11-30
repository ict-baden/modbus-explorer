using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using IctBaden.Framework.AppUtils;
using IctBaden.Framework.Types;
using IctBaden.Modbus;
using IctBaden.Modbus.SunSpec;

namespace ModbusExplorer;

public static class DeviceProfileLoader
{
#pragma warning disable MA0069
    public static string LastError = string.Empty;
#pragma warning restore MA0069
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string ProfilesPath => Path.Combine(ApplicationInfo.ApplicationDirectory, "ModbusProfiles");
    
    public static string[] GetAvailableProfileNames() => Path.Exists(ProfilesPath) 
        ? Directory.EnumerateFiles(ProfilesPath, "*.modbus")
            .Select(Path.GetFileNameWithoutExtension)
            .Cast<string>()
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray()
        : [];

    public static DeviceProfile Load(string name)
    {
        LastError = string.Empty;
        var fileName = Path.Combine(ProfilesPath, $"{name}.modbus");
        if (!File.Exists(fileName))
        {
            LastError = $"Profile {fileName} not found";
            return new DeviceProfile();
        }

        try
        {
            return Parse(File.ReadAllText(fileName));
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
        }

        return new DeviceProfile();
    }

    /// <summary>
    /// Parses a profile given either in JSON or YAML format.
    /// </summary>
    public static DeviceProfile Parse(string content)
    {
        var profile = IsJson(content)
            ? JsonSerializer.Deserialize<DeviceProfile>(content, JsonOptions)
            : YamlJsonConverter.ToJsonNode(content)?.Deserialize<DeviceProfile>(JsonOptions);
        return profile ?? new DeviceProfile();
    }

    private static bool IsJson(string content) =>
        content.AsSpan().TrimStart('\uFEFF').TrimStart().StartsWith("{", StringComparison.Ordinal);

    private static string GetUnitName(DeviceProfile profile, ModbusUnitModel unit) =>
        $"{profile.Name} : {unit.Name}";
        
    public static string[] GetAvailableUnitNames()
    {
        var profiles = GetAvailableProfileNames()
            .Select(Load)
            .ToArray();

        var unitsNames = profiles
            .SelectMany(p => p.Units.Select(u => (p,u)))
            .Select(pu => GetUnitName(pu.p, pu.u))
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return unitsNames;
    }


    public static ModbusUnitModel GetUnitModelByName(string unitProfileName)
    {
        foreach (var profile in GetAvailableProfileNames().Select(Load))
        {
            var unit = profile.Units.FirstOrDefault(u => string.Equals(GetUnitName(profile, u), unitProfileName, StringComparison.OrdinalIgnoreCase));
            if (unit != null) return unit;
        }
        return new ModbusUnitModel([]);
    }

    public static ModbusUnitModel GetUnitModelFromSunSpecModel(ushort offset, SunSpecModel model)
    {
        var items = new List<ModbusItemModel>();
        foreach (var specPoint in model.Group.Points)
        {
            var typeEnum = new ValidatedEnum<ModbusDataType>(specPoint.Type);
            if (!typeEnum.IsValid)
            {
                Debugger.Break();
            }
            var type = typeEnum.Enumeration;
            var format = ModbusDataFormat.RAW;
            var values = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            if (type == ModbusDataType.sunssf)
            {
                format = ModbusDataFormat.SUNSSF;
            }
            else if (type == ModbusDataType.pad)
            {
                format = ModbusDataFormat.PAD;
            }
            else if (specPoint.Symbols.Length > 0)
            {
                format = ModbusDataFormat.ENUM;
                try
                {
                    values = specPoint.Symbols
                        .Select(sym => new KeyValuePair<string, long>(sym.Label, sym.Value))
                        .ToDictionary(kvp => string.IsNullOrEmpty(kvp.Key) ? kvp.Value.ToString(System.Globalization.CultureInfo.CurrentUICulture) : kvp.Key, kvp => kvp.Value, StringComparer.OrdinalIgnoreCase);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex.Message);
                }
            }
            
            var item = new ModbusItemModel
            {
                Name = specPoint.Label,
                Id = specPoint.Name,
                Description = specPoint.Description,
                Function = 3,
                Access = specPoint.Access.Equals("RW", StringComparison.InvariantCultureIgnoreCase) 
                    ? ModbusDataAccess.RW : ModbusDataAccess.RO,
                Address = offset,
                DataType = type,
                DataFormat = format,
                Unit = specPoint.Units,
                Size = specPoint.Size,
                Values = values
            };
            items.Add(item);
            
            offset += specPoint.Size;
        }        

        return new ModbusUnitModel
        {
            Name = $"[{model.Id}] {model.Group.Label}",
            Items = items
        };
    }
}