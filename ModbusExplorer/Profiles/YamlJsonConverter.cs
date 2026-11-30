using System;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using YamlDotNet.RepresentationModel;

namespace ModbusExplorer;

/// <summary>
/// Converts a YAML document into a JSON node tree,
/// so profiles can be deserialized using the same System.Text.Json converters as JSON profiles.
/// All scalars are passed as strings, numeric properties rely on JsonNumberHandling.AllowReadingFromString.
/// </summary>
public static class YamlJsonConverter
{
    public static JsonNode? ToJsonNode(string yaml)
    {
        var stream = new YamlStream();
        using var reader = new StringReader(yaml);
        stream.Load(reader);
        return stream.Documents.Count == 0
            ? null
            : Convert(stream.Documents[0].RootNode);
    }

    private static JsonNode? Convert(YamlNode node) => node switch
    {
        YamlMappingNode mapping => ConvertMapping(mapping),
        YamlSequenceNode sequence => new JsonArray(sequence.Children.Select(Convert).ToArray()),
        YamlScalarNode scalar => IsNull(scalar) ? null : JsonValue.Create(scalar.Value),
        _ => throw new NotSupportedException($"YAML node type {node.NodeType} not supported")
    };

    private static JsonObject ConvertMapping(YamlMappingNode mapping)
    {
        var obj = new JsonObject();
        foreach (var (key, value) in mapping.Children)
        {
            var name = ((YamlScalarNode)key).Value ?? string.Empty;
            var converted = Convert(value);
            if (converted != null)
            {
                obj[name] = converted;
            }
        }
        return obj;
    }

    private static bool IsNull(YamlScalarNode scalar) =>
        scalar.Style == YamlDotNet.Core.ScalarStyle.Plain &&
        (string.IsNullOrEmpty(scalar.Value) ||
         string.Equals(scalar.Value, "~", StringComparison.Ordinal) ||
         string.Equals(scalar.Value, "null", StringComparison.OrdinalIgnoreCase));
}
