using System.Linq;
using System.Reflection;
using IctBaden.Framework.Resource;
using IctBaden.Stonehenge.Core;
using IctBaden.Stonehenge.ViewModel;
using ModbusExplorer.Services;

// ReSharper disable AutoPropertyCanBeMadeGetOnly.Local
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace ModbusExplorer.ViewModels;

// ReSharper disable once UnusedType.Global
public class OssVm : ActiveViewModel
{
    public ComponentInfo[] Components { get; private set; } = [];

    public OssVm(AppSession session) : base(session)
    {
    }

    public override void OnLoad()
    {
        var assembly = Assembly.GetEntryAssembly();
        if (assembly == null) return;
        
        var bom = ResourceLoader.LoadString(assembly, "ModbusExplorer.bom.xml");
        if (string.IsNullOrWhiteSpace(bom)) return;
        
        Components = BomLoader.LoadFromCycloneDxXml(bom)
            .Where(info => !info.Name.StartsWith("System.", System.StringComparison.OrdinalIgnoreCase))
            .OrderBy(info => info.Name, System.StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
    
}