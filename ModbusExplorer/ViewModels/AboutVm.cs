using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using IctBaden.Framework.AppUtils;
using IctBaden.Modbus;
using IctBaden.Stonehenge.Core;
using IctBaden.Stonehenge.Hosting;
using IctBaden.Stonehenge.ViewModel;

// ReSharper disable UnusedMember.Global
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Local
// ReSharper disable MemberCanBePrivate.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace ModbusExplorer.ViewModels;

// ReSharper disable once UnusedType.Global
public class AboutVm : ActiveViewModel
{
    // ReSharper disable once MemberCanBePrivate.Global
    // ReSharper disable once MemberCanBeMadeStatic.Global
    public string AppVersion { get; private set; } = string.Empty;
    public string AppReleaseDate { get; private set; } = string.Empty;
    public string Copyright { get; private set; } = string.Empty;

    public string RuntimeDirectory { get; private set; } = string.Empty;
    public string ClrVersion { get; private set; } = string.Empty;

    public string StonehengeVersion { get; private set; } = string.Empty;

    public string Language => Session.SessionCulture.Name;

       
    // ReSharper disable once SuggestBaseTypeForParameter
    public AboutVm(AppSession session) 
        : base(session)
    {
    }

    public override void OnLoad()
    {
        RuntimeDirectory = RuntimeEnvironment.GetRuntimeDirectory();
        ClrVersion = RuntimeEnvironment.GetSystemVersion();
        AppVersion = new AssemblyInfo(typeof(ConnectedUnit).Assembly).Version;
        AppReleaseDate = File.GetCreationTime(Environment.ProcessPath!).Date.ToString("d", CultureInfo.CurrentUICulture);
        Copyright = AssemblyInfo.Default.Copyright;
        StonehengeVersion = Assembly
            .GetAssembly(typeof(StonehengeHostOptions))?
            .GetName()
            .Version?
            .ToString() ?? string.Empty;
    }

    [ActionMethod]
    public void SetLanguage(string language)
    {
        var culture = new CultureInfo(language);
        Session.SetSessionCulture(culture);
    }
    
}