using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using IctBaden.Framework.Types;

namespace ModbusExplorer;

/// <summary>
/// Reads values either as array of single entry objects <c>[ { "Name": 0 }, ... ]</c>
/// or as object <c>{ "Name": 0, ... }</c>.
/// </summary>
public class ValuesArrayConverter : JsonConverter<Dictionary<string, long>>
{
    public override bool CanConvert(Type objectType)
    {
        return objectType == typeof(Dictionary<string, long>);
    }

    public override Dictionary<string, long> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var dict = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        switch (reader.TokenType)
        {
            case JsonTokenType.StartArray:
                while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
                {
                    if (reader.TokenType == JsonTokenType.StartObject)
                    {
                        ReadEntries(ref reader, dict);
                    }
                    else
                    {
                        reader.Skip();
                    }
                }
                break;
            case JsonTokenType.StartObject:
                ReadEntries(ref reader, dict);
                break;
            default:
                reader.Skip();
                break;
        }
        return dict;
    }

    private static void ReadEntries(ref Utf8JsonReader reader, Dictionary<string, long> dict)
    {
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            var propertyName = reader.GetString() ?? string.Empty;
            reader.Read();
            var propertyValue = reader.TokenType switch
            {
                JsonTokenType.Number => reader.TryGetInt64(out var longValue) ? longValue : (long)reader.GetDouble(),
                JsonTokenType.String => UniversalConverter.ConvertTo<long>(reader.GetString() ?? string.Empty),
                _ => 0L
            };
            reader.Skip();

            if (string.IsNullOrEmpty(propertyName)) continue;
            if (!dict.TryAdd(propertyName, propertyValue))
            {
                Debug.WriteLine($"Duplicate value {propertyName}, {propertyValue}");
            }
        }
    }

    public override void Write(Utf8JsonWriter writer, Dictionary<string, long> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var keyValuePair in value)
        {
            writer.WriteStartObject();
            writer.WritePropertyName(keyValuePair.Key);
            writer.WriteRawValue(keyValuePair.Value.ToString(System.Globalization.CultureInfo.CurrentUICulture));
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
    }
}
