using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using IctBaden.Framework.AppUtils;
using IctBaden.Framework.IniFile;
using IctBaden.Framework.Logging;
using IctBaden.Stonehenge.App;
using IctBaden.Stonehenge.Extension;
using IctBaden.Stonehenge.Forms;
using IctBaden.Stonehenge.Hosting;
using Microsoft.Extensions.Logging;
using ModbusExplorer.RestApi;
using ModbusExplorer.ViewModels;

[assembly: AssemblyCopyright("2021-2026 ICT Baden GmbH")]
[assembly: NeutralResourcesLanguage("en-US")]

namespace ModbusExplorer;

// Edit items
// Support multiple bit values
//       Bit 0..3 Factor 1
//       Bit 4..7 Factor 2
// 
// Support multiple bit enum flags
//       Bit 1:2 OPERATION_INIT：Pre-set value of power on operation command
//               0b00＝Power OFF, pre-set 0x00(OFF)
//               0b01＝Power ON, pre-set 0x01(ON)
//               0b10＝Pre-set is previous set value
//               0b11＝Reserved, currently not in use
    
internal static class Program
{
    private static readonly string StateFileName = Path.Combine(Path.GetDirectoryName(Environment.ProcessPath)!, "ModbusExplorer.sts");
    public static readonly Profile AppState = new(StateFileName);
    internal static ExplorerVm? Explorer;
    internal static string Profile = string.Empty;
    
#pragma warning disable MA0051
    private static void Main(string[] args)
#pragma warning restore MA0051
    {
        Console.WriteLine(Explorer_I18n.ProgramName);
        PostMortemDebugging.Enable(PostMortemDebugging.HandlerMode.ExitApplication);

        var cfgFileName = Path.Combine(Path.GetDirectoryName(Environment.ProcessPath)!, "ModbusExplorer.cfg");
        var configuration = new Profile(cfgFileName);
        var settings = configuration["Settings"];

        var level = Logger.GetLevelFromFirstChar(settings.Get("LogLevel", "W") ?? "W");
        var logConfiguration = Logger.GetLogConfiguration(level);
#pragma warning disable IDISP004
        var logger = Logger.CreateConsoleAndTronFactory(logConfiguration)
#pragma warning restore IDISP004
            .CreateLogger(Explorer_I18n.ProgramName);

        Profile = args.FirstOrDefault() ?? string.Empty;

        var userSettings = new Profile(Path.Combine(ApplicationInfo.ApplicationDirectory, "ModbusExplorer.usr"));

        using var rest = new RestApiServer(logger, 10502, true);
        rest.Start();

        var options = new StonehengeHostOptions
        {
            Title = "Modbus Explorer",
            ServerPushMode = ServerPushModes.LongPolling,
            PollIntervalSec = 5,
            HandleWindowResized = true,
            StartPage = "explorer",
            DefaultLocale = "en-US",
            UseClientLocale = false
        };
        using var ui = new StonehengeUi(logger, options);
        ui.AddResourceAssembly(typeof(TreeView).Assembly);
        ui.AddResourceAssembly(typeof(AppDialog).Assembly);
        ui.AddResourceAssembly(typeof(FormControls).Assembly);

        ui.Services.AddService(typeof(ILogger), logger);
        ui.Services.AddService(typeof(ProfileSection), settings);
        ui.Services.AddService(typeof(Profile), userSettings);

#if DEBUG
        const int port = 5080;
#else
        const int port = 0;
#endif
        if (!ui.Start(port, false))
        {
            ui.Logger.LogCritical("Failed to start application");
            Environment.Exit(1);
        }

        var width = AppState["WindowSize"].Get("Width", 1400);
        var height = AppState["WindowSize"].Get("Height", 800);
        using var wnd = new HostWindow(logger, ui.Server!.BaseUrl, "Modbus Explorer", new Point(width, height));
        if(!wnd.Open())
        {
            ui.Logger.LogCritical("Failed to open application window");
            Environment.Exit(1);
        }
            
        Environment.Exit(0);
    }
}