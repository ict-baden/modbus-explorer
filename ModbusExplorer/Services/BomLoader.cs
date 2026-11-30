using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace ModbusExplorer.Services;

public static class BomLoader
{
    public static ComponentInfo[] LoadFromCycloneDxXml(string bom)
    {
        using var rdr = new StringReader(bom);
        var doc = XDocument.Load(rdr);
        XNamespace ns = doc.Root!.Name.Namespace;

        var result = new List<ComponentInfo>();

        var components = doc.Descendants(ns + "component");

        foreach (var component in components)
        {
            var author = component.Element(ns + "author")?.Value ?? string.Empty;
            var description = component.Element(ns + "description")?.Value ?? string.Empty;
            var purl = component.Element(ns + "purl")?.Value ?? string.Empty;

            ExtractNugetInfo(purl, out var name, out var version);

            var websiteLink = component
                                  .Element(ns + "externalReferences")?
                                  .Elements(ns + "reference")
                                  .FirstOrDefault(r =>
                                      string.Equals(
                                          r.Attribute("type")?.Value,
                                          "website",
                                          StringComparison.OrdinalIgnoreCase))
                                  ?.Element(ns + "url")
                                  ?.Value
                              ?? string.Empty;

            var licenseElements = component
                .Element(ns + "licenses")?
                .Elements(ns + "license");

            if (licenseElements == null)
                continue;

            foreach (var license in licenseElements)
            {
                result.Add(new ComponentInfo
                {
                    Name = name,
                    Description = description,
                    Version = version,
                    Authors = author,
                    Link = websiteLink,
                    LicenseType =
                        license.Element(ns + "id")?.Value
                        ?? license.Element(ns + "name")?.Value
                        ?? string.Empty,
                    LicenseLink = license.Element(ns + "url")?.Value ?? string.Empty
                });
            }
        }

        return result.ToArray();
    }
    
    private static void ExtractNugetInfo(string purl, out string name, out string version)
    {
        name = string.Empty;
        version = string.Empty;

        if (string.IsNullOrWhiteSpace(purl))
            return;

        // pkg:nuget/Package.Name@1.2.3
        var cleaned = purl.Replace("pkg:nuget/", "", StringComparison.OrdinalIgnoreCase);

        var parts = cleaned.Split('@', StringSplitOptions.RemoveEmptyEntries);

        name = parts.ElementAtOrDefault(0) ?? string.Empty;
        version = parts.ElementAtOrDefault(1) ?? string.Empty;
    }
    
}